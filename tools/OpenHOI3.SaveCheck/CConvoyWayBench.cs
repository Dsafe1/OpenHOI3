using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Lua;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

/// <summary>
/// The search for a convoy's way timed by itself: a save loaded, then every convoy's way of every country looked for again,
/// a country at a time and several rounds of it, nothing in the game changed - what the day a mark changes or a war begins
/// would take (<c>docs/mechanics/ownconvoys.md</c>, section 4; <c>docs/savecheck.md</c>, <c>convoyways</c>). Then the same
/// with the choice <c>convoy_sea_marks</c> on: no mark made, which has to give the same ways; and each country avoiding the
/// seas most of its ways go through.
///   OpenHOI3.SaveCheck convoyways &lt;install folder&gt; save=FILE [rounds=N]
/// </summary>
public static class CConvoyWayBench
{
	private const int Shown = 8;

	/// <summary>How many of its most used seas a country avoids in the run with marks.</summary>
	private const int Marked = 40;

	public static int Run(string[] args)
	{
		string? save = args.FirstOrDefault(a => a.StartsWith("save=", StringComparison.Ordinal))?["save=".Length..];
		if (save is null)
		{
			Console.Error.WriteLine("usage: convoyways <install folder> save=FILE [rounds=N]");
			return 2;
		}
		int rounds = args.FirstOrDefault(a => a.StartsWith("rounds=", StringComparison.Ordinal)) is { } r
			? int.Parse(r["rounds=".Length..], CultureInfo.InvariantCulture) : 10;
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		using var scripts = new CAiScripts(directories);
		(CGameState state, _) = OpenHOI3.Content.Saves.CSaveLoader.Load(directories, map, localisation, countries, save, null,
			scripts, warnings.Add);

		List<CCountry> owners = state.Countries.Where(country => country.Convoys.Count > 0).ToList();
		int convoys = owners.Sum(country => country.Convoys.Count);
		Console.WriteLine($"loaded {state.Date}; {convoys} convoys of {owners.Count} countries, "
			+ $"{state.Provinces.Count(p => p.IsSea)} sea provinces");

		Console.WriteLine($"digest of every way the original's search gives: {Digest(state, owners, (game, from, to, owner) => CConvoyRoute.Find(game, from, to, owner)):X16}");
		Time(owners, rounds, "every way looked for", (country, convoy) =>
			CConvoyRoute.Find(state, convoy.Start, convoy.End, country.Tag)?.Count ?? 0);

		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), new[] { EChoice.ConvoySeaMarks }));
		Console.WriteLine($"digest with the choice on and no mark:           {Digest(state, owners, CConvoyWays.Find):X16}");
		foreach (CCountry country in owners)
		{
			foreach (int sea in country.Convoys.SelectMany(convoy => convoy.Path).Where(id => CSeaMarks.CanMark(state.Province(id)))
				.GroupBy(id => id).OrderByDescending(used => used.Count()).ThenBy(used => used.Key).Take(Marked).Select(used => used.Key))
			{
				country.SeaMarks[sea] = ESeaMark.Avoid;
			}
		}
		Time(owners, rounds, $"the same, each avoiding its {Marked} most used seas", (country, convoy) =>
			CConvoyWays.Find(state, convoy.Start, convoy.End, country.Tag)?.Count ?? 0);
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		Time(owners, rounds, "its home harbour looked for, every supply and resource convoy's", (country, convoy) =>
			convoy.IsTrade || convoy.IsLendLease ? 1 : CConvoyWays.HomePort(state, country, network.AreaOf(country.ActingCapital),
				convoy.IsSupply ? convoy.End : convoy.Start, homeward: !convoy.IsSupply) > 0 ? 1 : 0);

		CProvinceIntel.Rebuild(state);
		for (int day = 0; day < 3; day++)
		{
			long start = Stopwatch.GetTimestamp();
			CConvoyDanger.RunDaily(state);
			double daily = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
			start = Stopwatch.GetTimestamp();
			List<int> known = state.Countries.Select(country => CConvoyDanger.Known(state, country).Count).ToList();
			Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
				$"the danger's day {daily:0.00} ms, {state.Countries.Sum(country => country.ConvoyDanger.Count)} figures kept; all a country knows, every country's {Stopwatch.GetElapsedTime(start).TotalMilliseconds:0.00} ms, the most seas {known.Max()}"));
		}
		return 0;
	}

	/// <summary>Runs one search for every convoy, so many rounds, and says the first round's time, the middle one's and the worst countries'.</summary>
	private static void Time(List<CCountry> owners, int rounds, string what, Func<CCountry, CConvoy, int> search)
	{
		var all = new List<double>();
		var each = owners.ToDictionary(country => country, _ => new List<double>());
		int provinces = 0;
		int none = 0;
		for (int round = 0; round < rounds; round++)
		{
			provinces = 0;
			none = 0;
			double sum = 0;
			foreach (CCountry country in owners)
			{
				long start = Stopwatch.GetTimestamp();
				foreach (CConvoy convoy in country.Convoys)
				{
					int length = search(country, convoy);
					provinces += length;
					none += length == 0 ? 1 : 0;
				}
				double took = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
				each[country].Add(took);
				sum += took;
			}
			all.Add(sum);
		}
		Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
			$"{what}: all countries {all[0]:0.0} ms the first time, {Middle(all):0.0} ms the middle of {rounds}; {provinces} provinces of way, {none} with none"));
		foreach ((CCountry country, List<double> times) in each.OrderByDescending(pair => Middle(pair.Value)).Take(Shown))
		{
			Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
				$"   {country.Tag.Value} {country.Convoys.Count,4} convoys {Middle(times),8:0.00} ms, the slowest round {times.Max():0.00} ms, {Middle(times) / country.Convoys.Count:0.000} ms a convoy"));
		}
	}

	/// <summary>Every convoy's way, province for province, as one number: the same of two builds whose search is the same.</summary>
	private static ulong Digest(CGameState state, List<CCountry> owners, Func<CGameState, int, int, CCountryTag, List<int>?> find)
	{
		ulong digest = 14695981039346656037UL;
		void Mix(int value) => digest = (digest ^ (uint)value) * 1099511628211UL;
		foreach (CCountry country in owners)
		{
			foreach (CConvoy convoy in country.Convoys)
			{
				Mix(convoy.Id);
				foreach (int province in find(state, convoy.Start, convoy.End, country.Tag) ?? new List<int>())
				{
					Mix(province);
				}
			}
		}
		return digest;
	}

	private static double Middle(List<double> times) => times.OrderBy(ms => ms).ElementAt(times.Count / 2);
}
