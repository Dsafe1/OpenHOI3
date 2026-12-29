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
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

/// <summary>
/// How close together the order of battle stands: the divisions of a corps, the corps of an army and the armies of an
/// army group, in one saved game or several, as loaded and with no hour run.
///
///   OpenHOI3.SaveCheck cohesion &lt;install folder&gt; &lt;savegame&gt; [savegame ...] [tags=GER,SOV] [countries=N] [corps=TEXT] [table=FILE] [mod=NAME]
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
			&& !a.StartsWith("countries=", StringComparison.Ordinal) && !a.StartsWith("corps=", StringComparison.Ordinal)
			&& !a.StartsWith("table=", StringComparison.Ordinal)).ToArray();
		string? table = args.FirstOrDefault(a => a.StartsWith("table=", StringComparison.Ordinal))?["table=".Length..];
		string? listed = args.FirstOrDefault(a => a.StartsWith("corps=", StringComparison.Ordinal))?["corps=".Length..];
		if (args.Length < 3 || saves.Length == 0)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck cohesion <install folder> <savegame> [savegame ...] [tags=GER,SOV] [countries=N] [corps=TEXT] [table=FILE]");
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
		var held = new Dictionary<(CCountryTag, int), HashSet<int>>();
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
				PrintSectors(state, country);
				PrintBorder(state, country, held);
				if (listed is not null)
				{
					ListCorps(state, country, listed);
				}
				if (table is not null)
				{
					WriteTable(state, country, table);
				}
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

	/// <summary>
	/// With sectors in the save (docs/mechanics/sectors.md): how many divisions stand in or near their corps', and how many
	/// provinces away from its command's a headquarters is - nothing where the save has none.
	/// </summary>
	private static void PrintSectors(CGameState state, CCountry country)
	{
		var away = new List<long>();
		foreach (CUnit unit in Divisions(state, country).Where(u => u.Parent!.Sector is { Provinces.Count: > 0 }))
		{
			away.Add(unit.Parent!.Sector!.Provinces.Min(place => CMapDistance.Between(state.Province(place), state.Province(unit.Location), state.MapWidth)));
		}
		if (away.Count == 0)
		{
			return;
		}
		var steps = new List<string>();
		foreach (EUnitKind kind in new[] { EUnitKind.Corps, EUnitKind.Army, EUnitKind.ArmyGroup })
		{
			int[] counts = new int[8];
			foreach (CUnit unit in country.AllUnits().Where(u => u.Kind == kind && !u.IsRemoved && u.Location > 0))
			{
				var home = unit.WithAllBelow().SelectMany(u => u.Sector?.Provinces ?? new List<int>()).ToHashSet();
				if (home.Count > 0)
				{
					counts[Steps(state, unit.Location, home, counts.Length - 1)]++;
				}
			}
			steps.Add($"{kind} {string.Join("/", counts)}");
		}
		Console.WriteLine($"    of {away.Count} divisions whose corps has a sector {away.Count(d => d == 0)} stand in it, {away.Count(d => d is > 0 and <= 100)} to 100 km off, "
			+ $"{away.Count(d => d is > 100 and <= 300)} to 300, {away.Count(d => d > 300)} further; headquarters by provinces from theirs, 0 to 6 and more: {string.Join(", ", steps)}");
	}

	/// <summary>
	/// The country's provinces beside land an enemy holds: how many have a division of its side at rest, and which that had one in
	/// the save before have none now, with where those that stood there went.
	/// </summary>
	private static void PrintBorder(CGameState state, CCountry country, Dictionary<(CCountryTag, int), HashSet<int>> held)
	{
		int border = 0, empty = 0, shared = 0;
		var bare = new List<string>();
		var now = new Dictionary<int, HashSet<int>>();
		foreach (CProvince province in state.Provinces.Where(p => !p.IsSea && p.Id > 0 && p.Controller == country.Tag && p.Edges.Any(e =>
			e.Kind != EProvinceEdgeKind.Impassable && !state.Province(e.To).IsSea && state.Province(e.To).Controller is { } holder && CCountryLists.IsEnemy(state, country, holder))))
		{
			border++;
			var standing = state.Positions.Of(province.Id).Where(u => u.Kind == EUnitKind.Division && !u.IsRetreating && CAgentUnits.Destination(u) <= 0
				&& CCountryLists.IsFriend(state, country, u.Owner, withAccess: false)).Select(u => u.Id).ToHashSet();
			if (standing.Count > 0)
			{
				now[province.Id] = standing;
				continue;
			}
			empty++;
			if (held.TryGetValue((country.Tag, province.Id), out HashSet<int>? had))
			{
				bare.Add($"{province.Name} " + string.Join("+", country.AllUnits().Where(u => had.Contains(u.Id)).Select(u =>
					$"{u.Name}->{state.Province(CAgentUnits.DestinationOrPlace(u)).Name}{(u.IsFighting ? " fighting" : "")}{(u.IsRetreating ? " retreating" : "")}")));
			}
		}
		foreach (CUnit[] corps in country.AllUnits().Where(u => !u.IsRemoved && u.Sector is { Provinces.Count: > 0 }).SelectMany(u => u.Sector!.Provinces.Select(p => (p, u)))
			.GroupBy(pair => pair.p).Select(g => g.Select(pair => pair.u).ToArray()))
		{
			shared += corps.Length > 1 ? 1 : 0;
		}
		foreach ((CCountryTag, int) key in held.Keys.Where(key => key.Item1 == country.Tag).ToArray())
		{
			held.Remove(key);
		}
		foreach ((int province, HashSet<int> standing) in now)
		{
			held[(country.Tag, province)] = standing;
		}
		if (border > 0 || shared > 0)
		{
			Console.WriteLine($"    {country.Tag} provinces beside an enemy's land {border}, {empty} with no division at rest, {bare.Count} of them left since the save before; "
				+ $"places of more than one corps {shared}" + string.Concat(bare.Select(line => "\n        left: " + line)));
		}
	}

	/// <summary>Each corps whose name holds a text, with its sector and where its divisions and its headquarters stand.</summary>
	/// <summary>
	/// Every sector's place and every land unit of the country's, a line each, for a drawing: the theatre, army group, army and
	/// corps by number, the province and where it is on the map, whether it borders foreign land, and of a unit where it is bound.
	/// </summary>
	private static void WriteTable(CGameState state, CCountry country, string path)
	{
		var lines = new List<string>();
		string Line(string kind, CUnit unit, int province, int bound)
		{
			CUnit[] above = Above(unit).Prepend(unit).ToArray();
			int Of(EUnitKind level) => above.FirstOrDefault(u => u.Kind == level)?.Id ?? 0;
			CProvince at = state.Province(province);
			return string.Join('\t', state.Date, kind, unit.Id, unit.Name, Of(EUnitKind.Theatre), Of(EUnitKind.ArmyGroup), Of(EUnitKind.Army), Of(EUnitKind.Corps),
				province, at.CentreX, at.CentreY, CAreaFronts.BordersForeignLand(state, at) ? 1 : 0, bound, state.Province(bound).CentreX, state.Province(bound).CentreY);
		}
		foreach (CUnit unit in country.AllUnits().Where(u => !u.IsRemoved && u.Kind is not (EUnitKind.Navy or EUnitKind.Air)))
		{
			lines.AddRange((unit.Sector?.Provinces ?? new List<int>()).Select(place => Line("sector", unit, place, place)));
			if (unit.Location > 0)
			{
				lines.Add(Line(unit.Kind.ToString(), unit, unit.Location, CAgentUnits.DestinationOrPlace(unit)));
			}
		}
		System.IO.File.AppendAllLines(path, lines);
	}

	private static void ListCorps(CGameState state, CCountry country, string text)
	{
		foreach (CUnit corps in country.AllUnits().Where(u => u.Kind == EUnitKind.Corps && !u.IsRemoved && u.Name.Contains(text, StringComparison.OrdinalIgnoreCase)))
		{
			List<int> sector = corps.Sector?.Provinces ?? new List<int>();
			string Away(CUnit unit) => sector.Count == 0 || unit.Location <= 0 ? ""
				: $" ({sector.Min(place => CMapDistance.Between(state.Province(place), state.Province(unit.Location), state.MapWidth))} km)";
			Console.WriteLine($"      {corps.Name} of {Above(corps).LastOrDefault()?.Name}, at {Place(state, corps.Location)}{Away(corps)}: "
				+ (sector.Count == 0 ? "no sector" : string.Join(", ", sector.Select(place => Place(state, place)))) + " - "
				+ string.Join("; ", corps.Children.Where(u => !u.IsRemoved).Select(u => $"{u.Name}{Duty(state, u)} {Place(state, u.Location)}{Away(u)}")));
			foreach (int place in sector)
			{
				CUnit[] there = country.AllUnits().Where(u => !u.IsRemoved && u.Kind == EUnitKind.Division && CAgentUnits.DestinationOrPlace(u) == place).ToArray();
				Console.WriteLine($"        {Place(state, place)}: " + string.Join("; ", there.Select(u => $"{u.Name}{Duty(state, u)} of {u.Parent?.Name}"
					+ (u.Location == place ? "" : $", from {Place(state, u.Location)}"))));
			}
		}
	}

	/// <summary>A division's mark, whether it is mobile, and its strength and organisation in hundredths.</summary>
	private static string Duty(CGameState state, CUnit unit)
	{
		CUnitShares.Of(state, unit, out long strength, out long organisation);
		return $" [{(unit.IsGarrison ? "garrison " : "")}{(unit.IsHeldBack ? "held back " : "")}{(CTheatreBalance.HasMobile(unit) ? "mobile " : "")}{strength / 10}/{organisation / 10}]";
	}

	private static string Place(CGameState state, int province) => province > 0 ? $"{state.Province(province).Name} {province}" : "nowhere";

	private static int Steps(CGameState state, int from, HashSet<int> to, int most)
	{
		var seen = new HashSet<int> { from };
		for (int steps = 0; steps < most; steps++)
		{
			if (seen.Overlaps(to))
			{
				return steps;
			}
			foreach (int id in seen.ToArray())
			{
				seen.UnionWith(state.Province(id).Edges.Where(edge => edge.Kind != EProvinceEdgeKind.Impassable && !state.Province(edge.To).IsSea).Select(edge => edge.To));
			}
		}
		return most;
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
