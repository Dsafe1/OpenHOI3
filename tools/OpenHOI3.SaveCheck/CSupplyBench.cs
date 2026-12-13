using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Lua;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;

/// <summary>
/// The supply network's making timed as a peace's midnight asks for it: a save loaded, then occupied provinces handed back
/// to their owners one at a time, the network made again after each (with the AI's areas carried over, as the game does),
/// each making timed, its parts told and the whole of what it gave digested (<see cref="CSupplyDigest"/>) - so two builds
/// that make the network differently are set beside each other making for making, the digests on one line
/// (<c>docs/savecheck.md</c>, <c>supplybench</c>; <c>docs/performance.md</c>, section 30).
///   OpenHOI3.SaveCheck supplybench &lt;install folder&gt; save=FILE [count=N] [checkkept]
/// <c>checkkept</c> makes the network from nothing beside each making and throws where they differ.
/// </summary>
public static class CSupplyBench
{
	public static int Run(string[] args)
	{
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		using var scripts = new CAiScripts(directories);
		string? save = args.FirstOrDefault(a => a.StartsWith("save=", StringComparison.Ordinal))?["save=".Length..];
		if (save is null)
		{
			Console.Error.WriteLine("usage: supplybench <install folder> save=FILE [count=N] [checkkept]");
			return 2;
		}
		int count = args.FirstOrDefault(a => a.StartsWith("count=", StringComparison.Ordinal)) is { } c
			? int.Parse(c["count=".Length..], System.Globalization.CultureInfo.InvariantCulture) : 300;
		(CGameState state, _) = OpenHOI3.Content.Saves.CSaveLoader.Load(directories, map, localisation, countries, save, null,
			scripts, warnings.Add);
		state.CheckKept = args.Contains("checkkept");
		Console.WriteLine($"loaded {state.Date}; {state.Provinces.Count} provinces{(state.CheckKept ? "; every making set beside one from nothing" : "")}");
		CSupplyNetwork first = CSupplyNetworks.Refresh(state, force: true);
		Console.WriteLine($"the first making: {first.Areas.Count} areas, {first.Groups.Count} groups, {first.Depots.Count} depots, digest {CSupplyDigest.Of(first):X16}");
		state.Profile = new CTickProfile();
		List<CProvince> held = state.Provinces.Where(p => p.Owner is { } owner && p.Controller is { } holder && owner != holder)
			.Take(count).ToList();
		Console.WriteLine($"{held.Count} occupied provinces handed back one by one");
		var each = new List<double>(held.Count);
		ulong digest = 14695981039346656037UL;
		foreach (CProvince province in held)
		{
			// The hand-over makes the network itself where it asks for it, so the two are timed together.
			long start = Stopwatch.GetTimestamp();
			CProvinceHands.SetController(state, province, province.Owner!.Value);
			CSupplyNetwork network = CSupplyNetworks.Refresh(state);
			each.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
			digest = (digest ^ CSupplyDigest.Of(network)) * 1099511628211UL;
		}
		if (each.Count == 0)
		{
			return 0;
		}
		List<double> sorted = each.OrderBy(ms => ms).ToList();
		Console.WriteLine($"hand-backs, each with its making and the AI's areas carried over: {each.Count} in {each.Sum():0} ms, mean {each.Average():0.000} ms, median {sorted[sorted.Count / 2]:0.000}, most {sorted[^1]:0.000}");
		foreach ((string name, (long ticks, int calls)) in state.Profile.Steps.OrderByDescending(s => s.Value.Ticks))
		{
			Console.WriteLine($"   {name.Trim(),-75} {ticks * 1000.0 / Stopwatch.Frequency / calls,8:0.000} ms a run, {calls,5} runs");
		}
		Console.WriteLine($"digest of every making: {digest:X16}");
		return 0;
	}
}
