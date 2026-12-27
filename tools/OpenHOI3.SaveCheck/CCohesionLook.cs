using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Units;

/// <summary>
/// How close together the order of battle stands: the divisions of a corps, the corps of an army and the armies of an
/// army group, in one saved game or several, as loaded and with no hour run.
///
///   OpenHOI3.SaveCheck cohesion &lt;install folder&gt; &lt;savegame&gt; [savegame ...] [tags=GER,SOV] [countries=N] [mod=NAME]
///
/// Every figure is given three ways on the same places: as the game has it, with the units dealt to their commands at
/// random within their theatre, and sorted by exchanges within it. Garrison brigades and units at sea are left out.
/// </summary>
internal static class CCohesionLook
{
	private const int Deals = 20;

	/// <summary>Fewer than this say nothing.</summary>
	private const int Fewest = 6;

	/// <summary>The game's kilometres are quarters of a map pixel.</summary>
	private const double Kilometres = 4;

	public static int Run(string[] args)
	{
		string[] saves = args.Skip(2).Where(a => !a.StartsWith("tags=", StringComparison.Ordinal)
			&& !a.StartsWith("countries=", StringComparison.Ordinal)).ToArray();
		if (args.Length < 3 || saves.Length == 0)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck cohesion <install folder> <savegame> [savegame ...] [tags=GER,SOV] [countries=N]");
			return 2;
		}
		string[]? tags = args.FirstOrDefault(a => a.StartsWith("tags=", StringComparison.Ordinal))?["tags=".Length..].Split(',');
		int most = int.TryParse(args.FirstOrDefault(a => a.StartsWith("countries=", StringComparison.Ordinal))?["countries=".Length..], out int n) ? n : 6;

		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: _ => { });
		CMap map = CMap.Load(directories, _ => { });
		Console.WriteLine("km to sisters: the middle one, and the one nine in ten do better than; %: of its nearest, how many are its sisters");
		Console.WriteLine($"{"",-47}{"as it is",-18}{"at random",-18}{"sorted",-18}");
		// Each division's corps and theatre in the save before, by number.
		var before = new Dictionary<int, (int Corps, int Theatre)>();
		foreach (string save in saves)
		{
			// Each game its own countries, which it changes.
			CCountries countries = CCountries.Load(directories, localisation, _ => { });
			(CGameState state, _) = CSaveLoader.Load(directories, map, localisation, countries, save, null, null, _ => { });
			Console.WriteLine($"{state.Date} {System.IO.Path.GetFileName(save)}");
			IEnumerable<CCountry> chosen = tags is null
				? state.Countries.OrderByDescending(c => Divisions(state, c).Count).Take(most)
				: tags.Select(t => state.Country(new CCountryTag(t))).OfType<CCountry>();
			foreach (CCountry country in chosen.ToArray())
			{
				Print(state, country);
				PrintKept(state, country, before);
			}
			before = state.Countries.SelectMany(c => Divisions(state, c)).ToDictionary(u => u.Id, u => (u.Parent!.Id, Above(u).Last().Id));
		}
		return 0;
	}

	/// <summary>The country's divisions under a corps that stand on land, its garrison brigades' left out.</summary>
	private static List<CUnit> Divisions(CGameState state, CCountry country)
	{
		return country.AllUnits().Where(u => u.Kind == EUnitKind.Division && !u.IsRemoved && u.Parent?.Kind == EUnitKind.Corps
			&& !CAgentUnits.IsGarrison(u) && u.Location > 0 && !state.Province(u.Location).IsSea).ToList();
	}

	private static void Print(CGameState state, CCountry country)
	{
		List<CUnit> divisions = Divisions(state, country);
		if (divisions.Count < Fewest)
		{
			return;
		}
		var front = divisions.Where(u => IsOnFront(state, country, u.Location)).ToList();
		Row(state, $"{country.Tag} divisions of a corps, all", divisions, Standing(state));
		Row(state, $"{country.Tag} divisions of a corps, front", front, Standing(state));

		// A command stands at the middle of its divisions, wherever its headquarters is.
		var middles = new Dictionary<CUnit, (double X, double Y)>();
		foreach (CUnit command in divisions.SelectMany(u => Above(u)).Distinct())
		{
			var under = divisions.Where(u => Above(u).Contains(command)).Select(Standing(state)).ToList();
			double width = state.MapWidth * Kilometres, from = under[0].X;
			middles[command] = (under.Average(p => p.X - from > width / 2 ? p.X - width : from - p.X > width / 2 ? p.X + width : p.X),
				under.Average(p => p.Y));
		}
		Row(state, $"{country.Tag} corps of an army", middles.Keys.Where(c => c.Kind == EUnitKind.Corps && c.Parent?.Kind == EUnitKind.Army), c => middles[c]);
		Row(state, $"{country.Tag} armies of an army group", middles.Keys.Where(c => c.Kind == EUnitKind.Army && c.Parent?.Kind == EUnitKind.ArmyGroup), c => middles[c]);

		CUnit[][] corps = divisions.GroupBy(u => u.Parent!).Select(g => g.ToArray()).Where(g => g.Length > 1).ToArray();
		if (corps.Length == 0)
		{
			return;
		}
		int whole = corps.Count(c => Pieces(state, c) == 1);
		CUnit[][] stacks = divisions.GroupBy(u => u.Location).Select(g => g.ToArray()).Where(g => g.Length > 1).ToArray();
		int beyond = divisions.Count(u => CCommandReach.From(state, u, u.Parent) < CCommandReach.Full);
		Console.WriteLine($"    corps in one piece {whole} of {corps.Length}, {corps.Average(c => Pieces(state, c)):0.0} pieces a corps of {corps.Average(c => c.Length):0.0}; "
			+ (stacks.Length == 0 ? "" : $"a province of {stacks.Average(s => s.Length):0.0} divisions holds {stacks.Average(s => s.Select(u => u.Parent).Distinct().Count()):0.0} corps; ")
			+ $"out of their corps' radio {beyond} of {divisions.Count}");
	}

	/// <summary>Of the divisions the save before had under a corps too, how many are under another now, and why they may be.</summary>
	private static void PrintKept(CGameState state, CCountry country, Dictionary<int, (int Corps, int Theatre)> before)
	{
		CUnit[] both = Divisions(state, country).Where(u => before.ContainsKey(u.Id)).ToArray();
		if (both.Length == 0)
		{
			return;
		}
		var standing = country.AllUnits().Where(u => u.Kind == EUnitKind.Corps).Select(u => u.Id).ToHashSet();
		CUnit[] moved = both.Where(u => before[u.Id].Corps != u.Parent!.Id).ToArray();
		int theatre = moved.Count(u => before[u.Id].Theatre != Above(u).Last().Id);
		int gone = moved.Count(u => before[u.Id].Theatre == Above(u).Last().Id && !standing.Contains(before[u.Id].Corps));
		Console.WriteLine($"    since the save before: {moved.Length} of {both.Length} divisions under another corps - {theatre} with another theatre, "
			+ $"{gone} whose corps is gone, {moved.Length - theatre - gone} within the theatre");
	}

	private static void Row(CGameState state, string name, IEnumerable<CUnit> chosen, Func<CUnit, (double X, double Y)> at)
	{
		CUnit[] units = chosen.ToArray();
		if (units.Length < Fewest || units.GroupBy(u => u.Parent).All(g => g.Count() < 2))
		{
			return;
		}
		var grouping = new CCohesionGrouping(units.Select(at).ToArray(), units.Select(u => u.Parent!.Id).ToArray(),
			units.Select(u => Above(u).Last().Id).ToArray(), state.MapWidth * Kilometres);
		Console.WriteLine($"  {name,-37}{units.Length,5}   {grouping.AsItIs()}  {grouping.AtRandom(Deals)}  {grouping.Sorted()}");
	}

	private static Func<CUnit, (double X, double Y)> Standing(CGameState state)
	{
		return u => (state.Province(u.Location).CentreX * Kilometres, state.Province(u.Location).CentreY * Kilometres);
	}

	private static IEnumerable<CUnit> Above(CUnit unit)
	{
		for (CUnit? at = unit.Parent; at is not null; at = at.Parent)
		{
			yield return at;
		}
	}

	/// <summary>Whether land an enemy or the rebels hold lies beside the province.</summary>
	private static bool IsOnFront(CGameState state, CCountry country, int province)
	{
		return state.Province(province).Edges.Any(e => e.Kind != EProvinceEdgeKind.Impassable && !state.Province(e.To).IsSea
			&& state.Province(e.To).Controller is { } holder
			&& (holder.Value == CRebelFactions.Rebels || CCountryLists.IsEnemy(state, country, holder)));
	}

	/// <summary>How many groups the units stand in, those in one province or in two that touch counting as together.</summary>
	private static int Pieces(CGameState state, CUnit[] units)
	{
		var left = units.Select(u => u.Location).ToHashSet();
		int pieces = 0;
		while (left.Count > 0)
		{
			pieces++;
			var open = new Stack<int>(new[] { left.First() });
			while (open.Count > 0)
			{
				int here = open.Pop();
				left.Remove(here);
				foreach (CProvinceEdge edge in state.Province(here).Edges.Where(e => e.Kind != EProvinceEdgeKind.Impassable && left.Contains(e.To)))
				{
					open.Push(edge.To);
				}
			}
		}
		return pieces;
	}
}
