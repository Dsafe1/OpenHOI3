using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The playthrough record as the Wiki reads it (<c>docs/mechanics/wiki.md</c>, section 2): its tables, the game's
/// names for what they hold, and battles as an encyclopedia counts them - the game's engagements of one kind at one
/// place, each begun within a week of the last ending (a month at a city), one battle, its sides two camps, those who
/// attacked first and those attacked, whoever attacks in an engagement. A battle is named by its kind and place, and
/// where the record says more, a Liberation, a Fall, a Siege, a Defence, a Landing, a Capture or an Action; a place that
/// has seen more than one of a name tells them apart by year, numbering them only within one (<see cref="CWikiBattleTitles"/>).
/// Made for one look at a game and kept while the record does not grow.
/// </summary>
public sealed class CWikiRecord
{
	/// <summary>An engagement: a battle of the game's, as the record tells its start and end.</summary>
	public sealed record CEngagement(int Number, ECombatKind Kind, int Province, long Start, long End, int Winner, int War,
		int AttackerLeader, int DefenderLeader, long AttackerStrength, long DefenderStrength)
	{
		/// <summary>Whether it was still being fought when the record was read: its <c>End</c> is then the hour now.</summary>
		public bool Ongoing { get; init; }

		public int Weather { get; init; }
		public int Temperature { get; init; }
		public int Frozen { get; init; }
		public int Mud { get; init; }
		public int Night { get; init; }
		public int Season { get; init; }
		public int AttackerTheatre { get; init; }
		public int DefenderTheatre { get; init; }
		public int EndWeather { get; init; }
	}

	/// <summary>An engagement begun within this many hours of the last one at its place ending is the same battle.</summary>
	public const long SameBattleHours = 7 * 24;

	/// <summary>At a city a battle has lulls: an engagement within this many hours is still the same battle.</summary>
	/// <summary>How long a city's battle may last before its lull is a week's again, as anywhere else.</summary>
	public const long LongBattleHours = 90 * 24;

	public const long SameCityBattleHours = 30 * 24;

	public CWikiRecord(CGameState state, CWikiWords words)
	{
		State = state;
		Words = words;
		Record = state.Playthrough;
		Rows = Record.Rows;
	}

	public CGameState State { get; }
	public CWikiWords Words { get; }
	public CPlaythrough Record { get; }

	/// <summary>The record's rows when this was made: made again once the record has grown.</summary>
	public long Rows { get; }

	public CPlaythroughTable T(string name) => name.StartsWith("pocket_", StringComparison.Ordinal) ? PocketTable(name) : Whole(name);

	public static int C(CPlaythroughTable table, string column) => table.ColumnOf(column);

	public string Text(int number) => Record.Texts.Text(number);

	public string Country(string tag) => string.IsNullOrEmpty(tag) ? "" : Words.Game(tag);

	/// <summary>A country's adjective, the game's <c>_ADJ</c> ("French"), its name where it has none.</summary>
	public string Adjective(string tag) => string.IsNullOrEmpty(tag) ? "" : Words.Has(tag + "_ADJ") ? Words.Game(tag + "_ADJ").Trim() : Country(tag);

	public string Province(int id) => id > 0 && id < State.Provinces.Count ? State.Province(id).Name : $"#{id}";

	public string Leader(int id) => State.Leaders.TryGetValue(id, out var leader) ? Tidy(leader.Name) : $"#{id}";

	/// <summary>A name with its runs of spaces made one, as some of the game's files write "Cunningham  J.H.D.".</summary>
	public static string Tidy(string name) => System.Text.RegularExpressions.Regex.Replace(name, @"\s+", " ").Trim();

	/// <summary>
	/// A country's name as running English writes it: "the United Kingdom", "the Soviet Union", "the People's Republic of
	/// China", "the USA" - a name with a word that makes it a state's title (a union, a kingdom, a republic, an empire) or
	/// a plural takes "the"; "Germany" and "Republican Spain" do not.
	/// </summary>
	public bool TakesThe(string tag)
	{
		string name = Country(tag);
		return name is "USA" or "Netherlands" or "Philippines" or "Dutch East Indies" or "Baltic States"
			|| System.Text.RegularExpressions.Regex.IsMatch(name,
				@"\b(Republic|Kingdom|Union|Commonwealth|Federation|Confederation|Empire|Emirates|States|Islands|Free State|Reich|Raj)\b");
	}

	private Dictionary<int, EUnitKind>? _unitKinds;

	/// <summary>The rows of <c>unit_created</c> <see cref="_unitKinds"/> was read from: a record read later adds those after.</summary>
	private int _unitKindsRows;

	/// <summary>What a unit is, as the record told it made; a division where the record never saw it.</summary>
	public EUnitKind UnitKind(int unit)
	{
		if (_unitKinds is null)
		{
			// Filled, then kept: a read that throws half way leaves no half-made cache behind.
			var kinds = new Dictionary<int, EUnitKind>();
			_unitKindsRows = AddUnitKinds(kinds, 0);
			_unitKinds = kinds;
		}
		return _unitKinds.TryGetValue(unit, out var kind) ? kind : EUnitKind.Division;
	}

	/// <summary>The units made from a row of <c>unit_created</c> on, each the kind it was first told made; the rows read.</summary>
	private int AddUnitKinds(Dictionary<int, EUnitKind> kinds, int from)
	{
		CPlaythroughTable created = T("unit_created");
		int unitColumn = C(created, "unit"), kindColumn = C(created, "kind");
		for (int row = from; row < created.Count; row++)
		{
			kinds.TryAdd(created[row, unitColumn], (EUnitKind)created[row, kindColumn]);
		}
		return created.Count;
	}

	/// <summary>
	/// Whether a leader commands in a battle of a kind: a general on land, an admiral at sea, an airman in the air. The game
	/// names the highest-ranked leader of a side, who may be a general under an air attack - not his battle.
	/// </summary>
	public bool LeaderFits(int leader, ECombatKind kind) => !State.Leaders.TryGetValue(leader, out var l) || l.Type switch
	{
		OpenHOI3.Sim.Leaders.ELeaderType.Land => kind == ECombatKind.Land,
		OpenHOI3.Sim.Leaders.ELeaderType.Sea => kind == ECombatKind.Naval,
		_ => kind is ECombatKind.Air or ECombatKind.GroundBombing or ECombatKind.LandBombing or ECombatKind.NavalBombing,
	};

	/// <summary>Where a place lies, by its ground: "in the mountains", "on open plains", "in a city"; empty at sea.</summary>
	public string TerrainPhrase(int province)
	{
		var terrain = province > 0 && province < State.Provinces.Count ? State.Province(province).Terrain : null;
		return terrain?.Name switch
		{
			null or "ocean" => "",
			"urban" => Words.Text("WIKI_TERRAIN_URBAN", "in a city"),
			"mountain" => Words.Text("WIKI_TERRAIN_MOUNTAIN", "in the mountains"),
			"hills" => Words.Text("WIKI_TERRAIN_HILLS", "in hilly country"),
			"forest" => Words.Text("WIKI_TERRAIN_FOREST", "in forest"),
			"woods" => Words.Text("WIKI_TERRAIN_WOODS", "in woodland"),
			"marsh" => Words.Text("WIKI_TERRAIN_MARSH", "in marshland"),
			"jungle" => Words.Text("WIKI_TERRAIN_JUNGLE", "in jungle"),
			"desert" => Words.Text("WIKI_TERRAIN_DESERT", "in desert"),
			"arctic" => Words.Text("WIKI_TERRAIN_ARCTIC", "in arctic country"),
			"plains" => Words.Text("WIKI_TERRAIN_PLAINS", "on open plains"),
			{ } other => Words.Text("WIKI_TERRAIN_OTHER", "in $TERRAIN$ country", ("TERRAIN", Words.Game(other).ToLowerInvariant())),
		};
	}

	private Dictionary<int, IReadOnlyList<(int Unit, string Owner, int Side, long Lost)>>? _openLosses;

	/// <summary>
	/// What the units of an engagement still being fought have lost so far, by unit: its owner, its side, the strength - held
	/// by the record until the engagement ends and its rows are written.
	/// </summary>
	public IReadOnlyList<(int Unit, string Owner, int Side, long Lost)> OpenLosses(int engagement)
	{
		_openLosses ??= Past ? new() : Record.OpenBattleLosses().ToDictionary(b => b.Battle, b => b.Units);
		return _openLosses.TryGetValue(engagement, out var units) ? units : Array.Empty<(int, string, int, long)>();
	}

	/// <summary>Strength lost in thousandths as men, a strength point a hundred, the game's own rule.</summary>
	public static long Men(long strength) => strength / 10;

	public bool IsCity(int province) => province > 0 && province < State.Provinces.Count
		&& (State.Province(province).Points >= 1 || State.Province(province).Terrain?.Name == "urban");

	private Dictionary<int, string>? _unitNames;

	/// <summary>The rows of <c>unit_created</c> and <c>unit_renamed</c> <see cref="_unitNames"/> was read from.</summary>
	private int _unitNamesCreated, _unitNamesRenamed;

	public string UnitName(int id)
	{
		if (_unitNames is null)
		{
			var names = new Dictionary<int, string>();
			(_unitNamesCreated, _unitNamesRenamed) = AddUnitNames(names, 0, 0);
			_unitNames = names;
		}
		// A mod's names may carry the game's colour codes ("§Y2. Infanterie-Division§W"): a page names it without them.
		return _unitNames.TryGetValue(id, out string? name) && name.Length > 0 ? (name.Contains('§') ? Clean(name) : name) : $"#{id}";
	}

	/// <summary>
	/// The units' names from rows of <c>unit_created</c> and <c>unit_renamed</c> on: each the name it was first told made
	/// with, then each it was renamed to, the last kept. A unit's name is its last renaming's, else its first making's, so
	/// rows added later are added the same way. The rows read.
	/// </summary>
	private (int Created, int Renamed) AddUnitNames(Dictionary<int, string> names, int createdFrom, int renamedFrom)
	{
		CPlaythroughTable created = T("unit_created"), renamed = T("unit_renamed");
		int unitColumn = C(created, "unit"), nameColumn = C(created, "name");
		for (int row = createdFrom; row < created.Count; row++)
		{
			names.TryAdd(created[row, unitColumn], Text(created[row, nameColumn]));
		}
		int renamedUnit = C(renamed, "unit"), renamedName = C(renamed, "name");
		for (int row = renamedFrom; row < renamed.Count; row++)
		{
			names[renamed[row, renamedUnit]] = Text(renamed[row, renamedName]);
		}
		return (created.Count, renamed.Count);
	}

	/// <summary>The hour the record began: its earliest row in any table, or now for an empty one.</summary>
	public long Began => Record.Tables.Where(t => t.Count > 0).Select(t => (long)t.Hours[0]).DefaultIfEmpty(State.TotalHours).Min();

	/// <summary>
	/// That the record began at a load, the game before it unrecorded (<c>CPlaythrough.BeganAtLoad</c>): its first day is
	/// the chronicle's start, not the game's, and the pages say so where they would name the game's start.
	/// </summary>
	public bool BeganLate => Record.BeganAtLoad;

	/// <summary>A date from an hour of the game.</summary>
	public static CDate DateOf(long hour) => CDate.FromDayNumber((int)(hour / CGameState.HoursPerDay));

	private Dictionary<int, long> _landStrength = new();

	/// <summary>
	/// Whether a battle's losses are not known as of the past day read: an engagement of it was still being fought, and the
	/// record writes what an engagement cost as it ends (<c>wiki.md</c>, section 9). Never as the record stands.
	/// </summary>
	public bool LossesOpen(int battle) => Past && EngagementsOf(battle).Any(n => Eng(n).Ongoing);

	/// <summary>The men a battle cost both sides on land: its units' strength lost, a point a hundred men, rounded once.</summary>
	public long LandMenLost(int battle) => Men(LandStrengthLost(battle));

	/// <summary>
	/// The strength a battle cost both sides' units on land, in thousandths: what <see cref="LandMenLost"/> rounds, for a sum
	/// over battles to round once.
	/// </summary>
	public long LandStrengthLost(int battle)
	{
		if (!_landStrength.TryGetValue(battle, out long strength))
		{
			CPlaythroughTable units = T("battle_unit");
			strength = Eng(battle).Kind != ECombatKind.Land ? 0
				: EngagementsOf(battle).Sum(n => units.Where(C(units, "battle"), n).Sum(row => (long)units[row, C(units, "strength_lost")])
					+ OpenLosses(n).Sum(u => u.Lost));
			_landStrength[battle] = strength;
		}
		return strength;
	}

	/// <summary>
	/// Where a unit was last: where it was lost, else where the record last saw it move to, else where it was made; 0
	/// where the record knows none of these.
	/// </summary>
	public int LastPlace(int unit)
	{
		CPlaythroughTable removed = T("unit_removed"), moved = T("unit_moved"), created = T("unit_created");
		int gone = removed.Where(C(removed, "unit"), unit).LastOrDefault(-1);
		if (gone >= 0 && removed[gone, C(removed, "province")] > 0)
		{
			return removed[gone, C(removed, "province")];
		}
		int last = moved.Where(C(moved, "unit"), unit).LastOrDefault(-1);
		if (last >= 0)
		{
			return moved[last, C(moved, "province")];
		}
		int made = created.Where(C(created, "unit"), unit).FirstOrDefault(-1);
		return made >= 0 ? created[made, C(created, "province")] : 0;
	}

	/// <summary>
	/// Every brigade or ship that served in a unit, in the order it came: those made in it, and those moved into it after
	/// (<c>brigade_moved</c>) - a fleet's ships are mostly moved in, its first ships made in another fleet at the start.
	/// </summary>
	public List<int> BrigadesOf(int unit)
	{
		CPlaythroughTable created = T("brigade_created"), moved = T("brigade_moved");
		var rows = created.Where(C(created, "unit"), unit).Select(row => (Hour: (long)created.Hours[row], Brigade: created[row, C(created, "brigade")]))
			.Concat(moved.Where(C(moved, "to"), unit).Select(row => (Hour: (long)moved.Hours[row], Brigade: moved[row, C(moved, "brigade")])));
		return rows.OrderBy(x => x.Hour).Select(x => x.Brigade).Distinct().ToList();
	}

	/// <summary>Whether a unit was in the game as it began: made in the record's first day, as the AI's first hours shape its forces.</summary>
	public bool AtStart(long madeHour) => madeHour < Began + CGameState.HoursPerDay;

	private HashSet<int>? _divisions;

	/// <summary>The rows of <c>unit_created</c> <see cref="_divisions"/> was read from.</summary>
	private int _divisionsRows;

	/// <summary>Whether a unit is a division: what men under arms count - not a fleet, a wing, or a headquarters' own.</summary>
	public bool IsDivision(int unit)
	{
		if (_divisions is null)
		{
			var divisions = new HashSet<int>();
			_divisionsRows = AddDivisions(divisions, 0);
			_divisions = divisions;
		}
		return _divisions.Contains(unit);
	}

	/// <summary>The divisions made from a row of <c>unit_created</c> on; the rows read.</summary>
	private int AddDivisions(HashSet<int> divisions, int from)
	{
		CPlaythroughTable created = T("unit_created");
		int unitColumn = C(created, "unit"), kindColumn = C(created, "kind");
		for (int row = from; row < created.Count; row++)
		{
			if ((EUnitKind)created[row, kindColumn] == EUnitKind.Division)
			{
				divisions.Add(created[row, unitColumn]);
			}
		}
		return created.Count;
	}

	private Dictionary<int, (string Name, string Type)>? _brigades;

	/// <summary>The rows of <c>brigade_created</c> and <c>ship_sunk</c> <see cref="_brigades"/> was read from.</summary>
	private int _brigadesCreated, _brigadesSunk;

	/// <summary>
	/// A brigade's or ship's name and type key as the record told it made, or at the start - the name without the spaces
	/// around it a save may store (<c>name=" Kinu"</c>).
	/// </summary>
	public (string Name, string Type) Brigade(int id)
	{
		if (_brigades is null)
		{
			var brigades = new Dictionary<int, (string Name, string Type)>();
			CPlaythroughTable created = T("brigade_created");
			int brigadeColumn = C(created, "brigade"), nameColumn = C(created, "name"), typeColumn = C(created, "type");
			for (int row = 0; row < created.Count; row++)
			{
				brigades.TryAdd(created[row, brigadeColumn], (Text(created[row, nameColumn]).Trim(), Text(created[row, typeColumn])));
			}
			CPlaythroughTable sunk = T("ship_sunk");
			AddSunkBrigades(brigades, sunk, 0);
			(_brigadesCreated, _brigadesSunk) = (created.Count, sunk.Count);
			_brigades = brigades;
		}
		return _brigades.TryGetValue(id, out var b) ? b : ("", "");
	}

	/// <summary>The ships sunk from a row of <c>ship_sunk</c> on that were never told made, by their type alone.</summary>
	private void AddSunkBrigades(Dictionary<int, (string Name, string Type)> brigades, CPlaythroughTable sunk, int from)
	{
		int brigadeColumn = C(sunk, "brigade"), typeColumn = C(sunk, "type");
		for (int row = from; row < sunk.Count; row++)
		{
			brigades.TryAdd(sunk[row, brigadeColumn], ("", Text(sunk[row, typeColumn])));
		}
	}

	/// <summary>
	/// The brigades and ships taken over and grown: those made since added, then those sunk since never told made - unless
	/// one made since was already known, by an earlier making or a sinking, which read whole would be named otherwise.
	/// </summary>
	private void GrowBrigades(CWikiRecord was)
	{
		Dictionary<int, (string Name, string Type)>? brigades = was._brigades;
		was._brigades = null;
		CPlaythroughTable created = T("brigade_created"), sunk = T("ship_sunk");
		if (brigades is null)
		{
			return;
		}
		if (created.Count < was._brigadesCreated || sunk.Count < was._brigadesSunk)
		{
			RemadeIndexes.Add("brigades");
			return;
		}
		int brigadeColumn = C(created, "brigade"), nameColumn = C(created, "name"), typeColumn = C(created, "type");
		for (int row = was._brigadesCreated; row < created.Count; row++)
		{
			if (!brigades.TryAdd(created[row, brigadeColumn], (Text(created[row, nameColumn]).Trim(), Text(created[row, typeColumn]))))
			{
				// Read whole, a brigade made twice keeps its first making's name; one sunk before it was made, its making's.
				if (created.Where(brigadeColumn, created[row, brigadeColumn]).FirstOrDefault(row) == row)
				{
					RemadeIndexes.Add("brigades");
					return;
				}
			}
		}
		AddSunkBrigades(brigades, sunk, was._brigadesSunk);
		(_brigades, _brigadesCreated, _brigadesSunk) = (brigades, created.Count, sunk.Count);
		GrownIndexes.Add("brigades");
	}

	/// <summary>
	/// Whether a type is a ship's, and whether its unit file marks it a capital ship (<c>capital = yes</c>); null for a type
	/// that is no ship's or that the game does not know.
	/// </summary>
	public bool? CapitalShip(string type) =>
		State.SubUnitTypes.TryGetValue(type, out CSubUnitType? t) && t.Branch == EUnitBranch.Naval ? t.Flag("capital") : null;

	/// <summary>A ship's name, or its type's where the record has no name.</summary>
	public string ShipName(int id)
	{
		(string name, string type) = Brigade(id);
		return name.Length > 0 ? name : type.Length > 0 ? Words.Game(type) : $"#{id}";
	}

	/// <summary>The type a unit's counter shows, its first brigade's, ship's or wing's, as the map's (<c>CCounterText.TypeKey</c>), from the record: its first brigade told.</summary>
	public string CounterType(int unit)
	{
		CPlaythroughTable created = T("brigade_created");
		int row = created.Where(C(created, "unit"), unit).FirstOrDefault(-1);
		return row < 0 ? "" : Text(created[row, C(created, "type")]);
	}

	private Dictionary<int, OpenHOI3.Sim.Script.CEvent>? _eventsById;

	/// <summary>A game text without its colour codes, its written line breaks made real.</summary>
	public static string Clean(string text) => System.Text.RegularExpressions.Regex.Replace(text, "§.", "").Replace("\\n", "\n").Trim();

	// ---- Battles as an encyclopedia counts them -----------------------------------------------------------------------

	private Dictionary<int, CEngagement>? _engagements;
	private Dictionary<int, int> _battleOf = new();
	private Dictionary<int, List<int>> _battles = new();
	private Dictionary<(int Engagement, int Side), int> _camp = new();
	private Dictionary<int, List<(string Country, int Side)>> _countries = new();

	public CEngagement Eng(int number)
	{
		Build();
		return _engagements![number];
	}

	public bool IsEngagement(int number)
	{
		Build();
		return _engagements!.ContainsKey(number);
	}

	public int BattleOf(int engagement)
	{
		Build();
		return _battleOf.GetValueOrDefault(engagement, engagement);
	}

	public IReadOnlyList<int> EngagementsOf(int battle)
	{
		Build();
		return _battles.TryGetValue(battle, out var list) ? list : new List<int> { battle };
	}

	public IEnumerable<int> AllBattles()
	{
		Build();
		return _battles.Keys;
	}

	/// <summary>The camp a side of an engagement fought for: 1 those who attacked first in its battle, 2 the others.</summary>
	public int Camp(int engagement, int side)
	{
		Build();
		return _camp.GetValueOrDefault((engagement, side), side);
	}

	/// <summary>
	/// The side a <c>battle_unit</c> row's unit fought on: its owner's, where the engagement's countries put the owner on
	/// one side alone, else the row's own. Every unit's owner is one of its side's countries; an older record
	/// gave a unit whose fire was settled after it had left the battle a second row on the defending side,
	/// whichever side it fought on.
	/// </summary>
	public int UnitSide(CPlaythroughTable units, int row)
	{
		Tuple<CPlaythroughTable, int[], int[]> kept = RowSides(units);
		return row < kept.Item2.Length ? kept.Item2[row] : SideOf(units, row);
	}

	/// <summary>The camp a <c>battle_unit</c> row's unit fought for in its battle: its engagement's camp of <see cref="UnitSide"/>.</summary>
	public int UnitCamp(CPlaythroughTable units, int row)
	{
		Tuple<CPlaythroughTable, int[], int[]> kept = RowSides(units);
		return row < kept.Item3.Length ? kept.Item3[row] : Camp(units[row, Columns(units).Item3], SideOf(units, row));
	}

	/// <summary><see cref="UnitSide"/> worked out for one row.</summary>
	private int SideOf(CPlaythroughTable units, int row)
	{
		Tuple<CPlaythroughTable, int, int, int> columns = Columns(units);
		int side = units[row, columns.Item2];
		Build();
		if (_countries.GetValueOrDefault(units[row, columns.Item3]) is not { } sides)
		{
			return side;
		}
		int found = OwnerSide(sides, Text(units[row, columns.Item4]));
		return found != 0 ? found : side;
	}

	/// <summary>The one side an engagement's countries put an owner on, or 0 where they put it on none or on both.</summary>
	private static int OwnerSide(List<(string Country, int Side)> sides, string owner)
	{
		int found = 0;
		foreach ((string country, int on) in CollectionsMarshal.AsSpan(sides))
		{
			if (country == owner && on is 1 or 2)
			{
				if (found != 0 && found != on)
				{
					return 0;
				}
				found = on;
			}
		}
		return found;
	}

	/// <summary>
	/// The table <see cref="UnitSide"/> was last asked of, with each of its rows' side and camp: the commanders' battles, the
	/// record book and a battle's pages ask them of every row, and worked out a row at a time they cost a large record's
	/// warm-up about 150 ms. Worked out here in one pass the first time, where an engagement's rows follow one
	/// another: its countries looked up once, each owner's side once, the owner known by the number of its text, which the
	/// record keeps one to a text. Made whole, then kept, as the record's other caches are; a row added after is worked out
	/// alone.
	/// </summary>
	private Tuple<CPlaythroughTable, int[], int[]>? _rowSides;

	private Tuple<CPlaythroughTable, int[], int[]> RowSides(CPlaythroughTable units)
	{
		Tuple<CPlaythroughTable, int[], int[]>? kept = _rowSides;
		if (kept is not null && ReferenceEquals(kept.Item1, units))
		{
			return kept;
		}
		Build();
		int sideColumn = C(units, "side"), battleColumn = C(units, "battle"), ownerColumn = C(units, "owner");
		int count = units.Count;
		var rowSides = new int[count];
		var rowCamps = new int[count];
		// The engagement of the row before, its countries, the owners met in it with their sides, and the camp of a side.
		int engagement = 0, campSide = 0, camp = 0;
		bool any = false, campKnown = false;
		List<(string Country, int Side)>? sides = null;
		var owners = new List<(int Owner, int Found)>();
		for (int row = 0; row < count; row++)
		{
			int rowEngagement = units[row, battleColumn];
			if (!any || rowEngagement != engagement)
			{
				(engagement, any, campKnown) = (rowEngagement, true, false);
				sides = _countries.GetValueOrDefault(engagement);
				owners.Clear();
			}
			int side = units[row, sideColumn];
			if (sides is not null)
			{
				int owner = units[row, ownerColumn], found = -1;
				foreach ((int known, int on) in CollectionsMarshal.AsSpan(owners))
				{
					if (known == owner)
					{
						found = on;
						break;
					}
				}
				if (found < 0)
				{
					found = OwnerSide(sides, Text(owner));
					owners.Add((owner, found));
				}
				if (found != 0)
				{
					side = found;
				}
			}
			rowSides[row] = side;
			if (!campKnown || side != campSide)
			{
				(campSide, camp, campKnown) = (side, Camp(engagement, side), true);
			}
			rowCamps[row] = camp;
		}
		_rowSides = kept = Tuple.Create(units, rowSides, rowCamps);
		return kept;
	}

	/// <summary>The table <see cref="UnitSide"/> last read and its side, battle and owner columns: a page asks it of many rows.</summary>
	private Tuple<CPlaythroughTable, int, int, int>? _sideColumns;

	private Tuple<CPlaythroughTable, int, int, int> Columns(CPlaythroughTable units)
	{
		Tuple<CPlaythroughTable, int, int, int>? kept = _sideColumns;
		if (kept is null || !ReferenceEquals(kept.Item1, units))
		{
			_sideColumns = kept = Tuple.Create(units, C(units, "side"), C(units, "battle"), C(units, "owner"));
		}
		return kept;
	}

	/// <summary>Each battle's camps' countries, kept by <see cref="CampCountries"/>: a war's pages ask for them once an engagement.</summary>
	private Dictionary<long, string[]> _campCountries = new();

	/// <summary>The countries of a battle's camp, in the order they first fought in it: a list of the caller's own.</summary>
	public List<string> CampCountries(int battle, int camp)
	{
		Build();
		if (camp is not (1 or 2))
		{
			return CampCountriesOf(battle, camp);
		}
		long key = (long)battle << 2 | (long)camp;
		if (!_campCountries.TryGetValue(key, out string[]? kept))
		{
			_campCountries[key] = kept = CampCountriesOf(battle, camp).ToArray();
		}
		// Copied a country at a time: a list made from an array goes through a slow cast of the array to a collection.
		var copy = new List<string>(kept.Length);
		foreach (string country in kept)
		{
			copy.Add(country);
		}
		return copy;
	}

	private List<string> CampCountriesOf(int battle, int camp)
	{
		var list = new List<string>();
		foreach (int engagement in EngagementsOf(battle))
		{
			AddCountries(list, engagement, camp);
		}
		return list;
	}

	/// <summary>The countries of one engagement that fought for a camp of its battle, in the record's order: a list of the caller's own.</summary>
	public List<string> EngagementCountries(int engagement, int camp)
	{
		Build();
		var list = new List<string>();
		AddCountries(list, engagement, camp);
		return list;
	}

	private void AddCountries(List<string> list, int engagement, int camp)
	{
		if (_countries.GetValueOrDefault(engagement) is not { } sides)
		{
			return;
		}
		foreach ((string country, int side) in sides)
		{
			if (Camp(engagement, side) == camp && !list.Contains(country))
			{
				list.Add(country);
			}
		}
	}

	public string BattleName(int engagementOrBattle)
	{
		Build();
		return _titles?.Of(BattleOf(engagementOrBattle))?.Title ?? $"#{engagementOrBattle}";
	}

	/// <summary>A battle's title without the year, date or number that tells it from others at its place: "Battle of Kharkov".</summary>
	public string BattleBareName(int engagementOrBattle)
	{
		Build();
		return _titles?.Of(BattleOf(engagementOrBattle))?.Bare ?? BattleName(engagementOrBattle);
	}

	/// <summary>What a battle's title says it was (<see cref="EWikiBattleForm"/>): a Siege, a Fall, a Landing, or its kind and place.</summary>
	public EWikiBattleForm BattleForm(int engagementOrBattle)
	{
		Build();
		return _titles?.Of(BattleOf(engagementOrBattle))?.Form ?? EWikiBattleForm.Plain;
	}

	/// <summary>
	/// The titles a battle had before the one it has, oldest first: its form's while it was fought ("Battle of Kharkov", now
	/// the "Capture of Kharkov"), and each it had before a later battle of its name at its place made it the First, or gave
	/// it its year ("Battle of Sotkamo", now the "Battle of Sotkamo (1940)").
	/// </summary>
	public IReadOnlyList<string> BattleFormerNames(int engagementOrBattle)
	{
		Build();
		return _titles?.Of(BattleOf(engagementOrBattle))?.Former ?? Array.Empty<string>();
	}

	/// <summary>A battle's outcome for its camps: the last engagement's victor's camp, 0 while it goes on or none won.</summary>
	/// <summary>
	/// The camp that won a battle, 1 or 2, or 0 for none. On land, the camp that took the ground - the attackers, if a
	/// country of theirs took the province during it or two days after - or else the one that won more of the engagements
	/// decided; elsewhere, the one that won more. Even, it is the last engagement's victor; not one decided, none.
	/// </summary>
	public int Victor(int battle)
	{
		IReadOnlyList<int> list = EngagementsOf(battle);
		CEngagement first = Eng(list[0]);
		long end = BattleEnd(battle);
		if (first.Kind == ECombatKind.Land)
		{
			var attackers = new HashSet<string>(CampCountries(battle, 1));
			if (ControlOf(first.Province).Any(c => c.Hour >= first.Start && c.Hour <= end + 48 && attackers.Contains(c.To)))
			{
				return 1;
			}
		}
		// Still being fought, and the ground not taken: nobody has won it yet.
		if (!BattleOver(battle))
		{
			return 0;
		}
		int won1 = 0, won2 = 0;
		foreach (int n in list)
		{
			CEngagement e = Eng(n);
			if (e.Winner != 0)
			{
				if (Camp(n, e.Winner) == 1)
				{
					won1++;
				}
				else
				{
					won2++;
				}
			}
		}
		if (won1 != won2)
		{
			return won1 > won2 ? 1 : 2;
		}
		CEngagement last = Eng(list.OrderBy(n => Eng(n).End).Last());
		return last.Winner == 0 ? 0 : Camp(last.Number, last.Winner);
	}

	/// <summary>The hour a battle's last engagement ended, or now for one still being fought.</summary>
	public long BattleEnd(int battle) => EngagementsOf(battle).Max(n => Eng(n).End);

	/// <summary>
	/// A battle's dates as a table's cell gives them - every use is a cell: "2–17 Sep 1939", or "1 Jan 1936 – present" for
	/// one still fought.
	/// </summary>
	public string BattleDates(int battle) => BattleOver(battle) ? Words.ShortSpan(Eng(battle).Start, BattleEnd(battle)) : Words.OpenSpan(Eng(battle).Start, cell: true);

	/// <summary>
	/// A campaign's dates, open while any of its battles is still being fought: as prose and an infobox give them, or with
	/// <paramref name="cell"/> as a table's cell.
	/// </summary>
	public string CampaignDates(CWikiCampaign c, bool cell = false) => c.Battles.All(BattleOver)
		? (cell ? Words.ShortSpan(c.Engagements[0].Start, c.Engagements.Max(e => e.End)) : Words.Span(c.Engagements[0].Start, c.Engagements.Max(e => e.End)))
		: Words.OpenSpan(c.Engagements[0].Start, cell);

	/// <summary>
	/// Whether a battle is over: none of its engagements still being fought, and none begun now could join it any more as
	/// the battles are grouped - its lull since the last one ended is past (<see cref="SameBattleHours"/>, a city's
	/// <see cref="SameCityBattleHours"/> in its first <see cref="LongBattleHours"/>), or, on land, its ground has changed
	/// hands since. Until then it is in a lull, still being fought: its result, its grade and its end are not yet told.
	/// </summary>
	public bool BattleOver(int battle) => BattleOverAt(battle) <= Now;

	private Dictionary<int, long> _overAt = new();

	/// <summary>
	/// The hour a battle became over (<see cref="BattleOver"/>): the first hour at which its lull since its last engagement
	/// ended is past, or, on land, its ground changed hands since - <see cref="long.MaxValue"/> while an engagement of it is
	/// still being fought. It hangs on the record's rows alone, not on the hour the record is read at, so it is kept with
	/// the record and holds at any hour: a battle whose lull passes in hours that write no row is over all the same once
	/// <see cref="Now"/> reaches it; and what was over at an hour stays so, as no engagement may join a battle that is over.
	/// </summary>
	public long BattleOverAt(int battle)
	{
		if (_overAt.TryGetValue(battle, out long at))
		{
			return at;
		}
		var engagements = EngagementsOf(battle);
		if (engagements.Any(n => Eng(n).Ongoing))
		{
			at = long.MaxValue;
		}
		else
		{
			CEngagement first = Eng(engagements[0]);
			long end = engagements.Max(n => Eng(n).End);
			long lull = first.Kind == ECombatKind.Land && IsCity(first.Province) ? SameCityBattleHours : SameBattleHours;
			// Its lull is the longer only while the hour is within the battle's first LongBattleHours, so the first hour past
			// it is the earlier of the end of that lull, where it falls within them, and of the ordinary lull after them.
			long late = Math.Max(end + SameBattleHours, first.Start + LongBattleHours + 1);
			at = end + lull - first.Start <= LongBattleHours ? Math.Min(end + lull, late) : late;
			if (first.Kind == ECombatKind.Land)
			{
				foreach (var c in ControlOf(first.Province))
				{
					if (c.Hour >= end)
					{
						at = Math.Min(at, c.Hour);
						break;
					}
				}
			}
		}
		_overAt[battle] = at;
		return at;
	}

	private Dictionary<int, List<(long Hour, string From, string To)>>? _control;

	/// <summary>The rows of <c>province_controller</c> <see cref="_control"/> was read from: a record read later adds those after.</summary>
	private int _controlRows;

	public List<(long Hour, string From, string To)> ControlOf(int province)
	{
		if (_control is null)
		{
			var control = new Dictionary<int, List<(long, string, string)>>();
			CPlaythroughTable t = T("province_controller");
			AddControl(control, t, 0);
			_controlRows = t.Count;
			_control = control;
		}
		return _control.GetValueOrDefault(province) ?? new();
	}

	/// <summary>The changes of hands from a row of <c>province_controller</c> on added to each province's, in order.</summary>
	private void AddControl(Dictionary<int, List<(long, string, string)>> control, CPlaythroughTable t, int from)
	{
		int province = C(t, "province"), was = C(t, "from"), to = C(t, "to");
		for (int row = from; row < t.Count; row++)
		{
			int p = t[row, province];
			if (!control.TryGetValue(p, out var list))
			{
				control[p] = list = new List<(long, string, string)>();
			}
			list.Add((t.Hours[row], Text(t[row, was]), Text(t[row, to])));
		}
	}

	private void Build()
	{
		if (_engagements is not null)
		{
			return;
		}
		// The names are worked out from the engagements as they are filled in (Name), so the cache is set first; a read that
		// throws half way empties it all again rather than leave half a cache to be read as whole.
		try
		{
			Fill();
		}
		catch
		{
			ForgetBattles();
			throw;
		}
	}

	/// <summary>The battles and all worked out from them let go, to be read whole again as they are next asked for.</summary>
	private void ForgetBattles()
	{
		_engagements = null;
		_battleGrowth = null;
		_battleOf = new();
		_battles = new();
		_camp = new();
		_titles = null;
		_overAt = new();
		_countries = new();
		_campCountries = new();
		_landStrength = new();
		_rowSides = null;
	}

	/// <summary>What the battles were worked out from, for a record read later to grow them (<see cref="GrowBattles"/>); null as of a past day.</summary>
	private CWikiBattleGrowth? _battleGrowth;

	private void Fill()
	{
		_engagements = new Dictionary<int, CEngagement>();
		CPlaythroughTable started = T("battle_started"), ended = T("battle_ended"), countries = T("battle_country");
		var growth = new CWikiBattleGrowth
		{
			Hour = Now, Started = started.Count, Ended = ended.Count, Countries = countries.Count, Control = T("province_controller").Count,
			Units = T("battle_unit").Count, Created = T("unit_created").Count, Sides = T("war_side").Count, Raids = T("convoy_raid").Count,
			Cities = CitiesFigure(),
		};
		var ends = new Dictionary<int, int>();
		int endedBattle = C(ended, "battle");
		for (int row = 0; row < ended.Count; row++)
		{
			ends[ended[row, endedBattle]] = row;
		}
		int countriesBattle = C(countries, "battle"), countriesCountry = C(countries, "country"), countriesSide = C(countries, "side");
		for (int row = 0; row < countries.Count; row++)
		{
			int engagement = countries[row, countriesBattle];
			if (!_countries.TryGetValue(engagement, out var list))
			{
				_countries[engagement] = list = new List<(string, int)>();
			}
			list.Add((Text(countries[row, countriesCountry]), countries[row, countriesSide]));
		}
		// An engagement still being fought has no rows of its end yet: its countries, war and leaders are the game's now.
		var open = Past ? new() : Record.OpenBattles(State).ToDictionary(b => b.Battle);
		foreach (var battle in open.Values)
		{
			if (!_countries.ContainsKey(battle.Battle))
			{
				_countries[battle.Battle] = battle.Countries.ToList();
				growth.CountriesFromGame.Add(battle.Battle);
			}
		}
		// As of a past day, an engagement then still being fought has its countries and its war from the rows its end wrote
		// later: who fought it and in which war were so from its first hour. Its winner, end and losses are not read.
		var openWars = new Dictionary<int, int>();
		if (Past)
		{
			CPlaythroughTable fullEnded = Full("battle_ended"), fullCountries = Full("battle_country");
			for (int row = 0; row < started.Count; row++)
			{
				int number = started[row, C(started, "battle")];
				if (!ends.ContainsKey(number) && fullEnded.Where(C(fullEnded, "battle"), number).FirstOrDefault(-1) is int e and >= 0)
				{
					openWars[number] = fullEnded[e, C(fullEnded, "war")];
					_countries[number] = fullCountries.Where(C(fullCountries, "battle"), number)
						.Select(c => (Text(fullCountries[c, C(fullCountries, "country")]), fullCountries[c, C(fullCountries, "side")])).ToList();
				}
			}
		}
		// A place is a kind of fighting at a province: the kind in the high half of the key, the province in the low.
		var lastOfPlace = new Dictionary<long, (int Battle, long End)>();
		var columns = new CWikiEngagementColumns(started, ended);
		for (int row = 0; row < started.Count; row++)
		{
			int number = started[row, columns.Battle];
			bool over = ends.TryGetValue(number, out int e);
			if (!over && !growth.Opened)
			{
				MarkOpen(growth, row, lastOfPlace);
			}
			Place(row, started, ended, over ? e : -1, columns, open, openWars, lastOfPlace, growth);
		}
		if (!growth.Opened)
		{
			MarkOpen(growth, started.Count, lastOfPlace);
		}

		// The camps: those on the first engagement's attacking side and the others; a later engagement's attackers are
		// whichever camp any of them already fought in.
		var camps = new[] { new HashSet<string>(), new HashSet<string>(), new HashSet<string>() };
		foreach ((int _, List<int> engagements) in _battles)
		{
			MakeCamps(engagements, camps);
		}

		// Titles: by kind and place, and where the record says more, what kind of fight it was, judged as it stood once over;
		// then the battles of one name at one place told apart (CWikiBattleTitles).
		_titles = new CWikiBattleTitles(this, growth.BattlesOfPlace.Values);
		if (!Past)
		{
			_battleGrowth = growth;
		}
	}

	/// <summary>
	/// The first engagement still being fought reached, at its row of <c>battle_started</c>: the places as they stand before
	/// it are what a record read later places the engagements from it on again from (<see cref="GrowBattles"/>).
	/// </summary>
	private static void MarkOpen(CWikiBattleGrowth growth, int row, Dictionary<long, (int Battle, long End)> lastOfPlace)
	{
		growth.Opened = true;
		growth.OpenFrom = row;
		growth.PlacesAtOpen = new Dictionary<long, (int Battle, long End)>(lastOfPlace);
		growth.PlaceBattlesAtOpen = new Dictionary<long, int>(growth.BattlesOfPlace.Count);
		foreach ((long place, List<int> battles) in growth.BattlesOfPlace)
		{
			growth.PlaceBattlesAtOpen[place] = battles.Count;
		}
	}

	/// <summary>
	/// An engagement read from its row of <c>battle_started</c> - and of <c>battle_ended</c>, -1 for one still being fought,
	/// whose war and leaders are the game's now and its end the hour now - and placed in its battle: the last at its place,
	/// where it began within its lull and its ground did not change hands between, else one of its own.
	/// </summary>
	private void Place(int row, CPlaythroughTable started, CPlaythroughTable ended, int e, CWikiEngagementColumns c,
		Dictionary<int, CPlaythroughOpenBattle> open, Dictionary<int, int> openWars, Dictionary<long, (int Battle, long End)> lastOfPlace,
		CWikiBattleGrowth growth)
	{
		int number = started[row, c.Battle];
		var kind = (ECombatKind)started[row, c.Kind];
		int province = started[row, c.Province];
		bool over = e >= 0;
		var live = over ? null : open.GetValueOrDefault(number);
		var engagement = new CEngagement(number, kind, province, started.Hours[row], over ? ended.Hours[e] : Now,
			over ? ended[e, c.Winner] : 0, over ? ended[e, c.War] : live?.War ?? openWars.GetValueOrDefault(number),
			over ? ended[e, c.AttackerLeader] : live?.AttackerLeader ?? 0, over ? ended[e, c.DefenderLeader] : live?.DefenderLeader ?? 0,
			started[row, c.AttackerStrength], started[row, c.DefenderStrength])
		{
			Weather = started[row, c.Weather], Temperature = started[row, c.Temperature],
			Frozen = started[row, c.Frozen], Mud = started[row, c.Mud], Night = started[row, c.Night],
			Season = started[row, c.Season], AttackerTheatre = started[row, c.AttackerTheatre],
			DefenderTheatre = started[row, c.DefenderTheatre], EndWeather = over ? ended[e, c.EndWeather] : 0,
			Ongoing = !over,
		};
		// A number told twice: what is placed again later could not be told from the first, so the record grows no more.
		growth.Twice |= !_engagements!.TryAdd(number, engagement);
		_engagements[number] = engagement;
		if (!growth.Opened)
		{
			growth.SettledUntil = Math.Max(growth.SettledUntil, engagement.Start);
		}

		long place = (long)kind << 32 | (uint)province;
		long lull = kind == ECombatKind.Land && IsCity(province) ? SameCityBattleHours : SameBattleHours;
		int battle;
		// A city's month-long lull holds for a battle's first ninety days only, so a front that stands still at a city is
		// not one battle of years; and a land battle ends where its ground changed hands between two engagements.
		if (lastOfPlace.TryGetValue(place, out var last)
			&& engagement.Start <= last.End + (engagement.Start - _engagements[last.Battle].Start <= LongBattleHours ? lull : SameBattleHours)
			&& !(kind == ECombatKind.Land && ControlOf(province).Any(x => x.Hour >= last.End && x.Hour <= engagement.Start)))
		{
			battle = last.Battle;
			_battles[battle].Add(number);
			lastOfPlace[place] = (battle, Math.Max(last.End, engagement.End));
		}
		else
		{
			battle = number;
			_battles[battle] = new List<int> { number };
			lastOfPlace[place] = (battle, engagement.End);
			if (!growth.BattlesOfPlace.TryGetValue(place, out var list))
			{
				growth.BattlesOfPlace[place] = list = new List<int>();
			}
			list.Add(battle);
		}
		_battleOf[number] = battle;
	}

	/// <summary>
	/// A battle's camps, its engagements taken in order: those on the first engagement's attacking side and the others; a
	/// later engagement's attackers are whichever camp any of them already fought in.
	/// </summary>
	private void MakeCamps(List<int> engagements, HashSet<string>[] camps)
	{
		camps[1].Clear();
		camps[2].Clear();
		foreach (int engagement in engagements)
		{
			List<(string Country, int Side)>? sides = _countries.GetValueOrDefault(engagement);
			// Whether any attacker already fought in the first camp or the second, and any defender in the first.
			bool attackerIn1 = false, attackerIn2 = false, defenderIn1 = false;
			if (sides is not null)
			{
				foreach ((string country, int side) in sides)
				{
					if (side == 1)
					{
						attackerIn1 |= camps[1].Contains(country);
						attackerIn2 |= camps[2].Contains(country);
					}
					else if (side == 2)
					{
						defenderIn1 |= camps[1].Contains(country);
					}
				}
			}
			bool swapped = !attackerIn1 && (attackerIn2 || defenderIn1);
			int attackingCamp = swapped ? 2 : 1;
			_camp[(engagement, 1)] = attackingCamp;
			_camp[(engagement, 2)] = 3 - attackingCamp;
			if (sides is not null)
			{
				foreach ((string country, int side) in sides)
				{
					if (side is 1 or 2)
					{
						camps[side == 1 ? attackingCamp : 3 - attackingCamp].Add(country);
					}
				}
			}
		}
	}

	/// <summary>A figure of which provinces are cities (<see cref="IsCity"/>), whose lull is a month: a change to it reads the battles again.</summary>
	private long CitiesFigure()
	{
		long figure = State.Provinces.Count;
		for (int p = 1; p < State.Provinces.Count; p++)
		{
			figure = figure * 31 + (IsCity(p) ? p : 0);
		}
		return figure;
	}

	/// <summary>The battles' titles, made with them (<see cref="CWikiBattleTitles"/>).</summary>
	private CWikiBattleTitles? _titles;

	// ---- Campaigns -------------------------------------------------------------------------------------------------

	private Dictionary<int, List<CWikiCampaign>> _campaigns = new();

	/// <summary>
	/// Each war's listed campaigns by each of their battles, and by their ids, for <see cref="CampaignOf"/> and
	/// <see cref="Campaign"/>; and the ids of its campaigns too small to list, on land and at sea, each with the last hour
	/// it may take a battle, for <see cref="MayYetBeListed"/>.
	/// </summary>
	private Dictionary<int, (Dictionary<int, CWikiCampaign> ByBattle, Dictionary<int, CWikiCampaign> ById, Dictionary<int, long> Smaller)> _campaignIndex = new();

	/// <summary>
	/// A war's campaigns on land of ten battles or a quarter of its land battles, in the order they opened: its land battles
	/// grouped by place and time (<see cref="CWikiCampaignGrouping"/>), named after the land fought on
	/// (<see cref="CWikiCampaignName"/>), each side led by its country in most of the campaign's battles, worked out when
	/// first asked; each with the battles at sea that joined it (<see cref="CWikiCampaign.SeaBattles"/>). Its campaigns at
	/// sea are <see cref="CampaignsAtSea"/>. <paramref name="smaller"/> is how many sideshows of fewer were left out.
	/// </summary>
	public List<CWikiCampaign> Campaigns(int war, out int smaller)
	{
		MakeCampaigns(war);
		smaller = _smallerCampaigns[war];
		return _campaigns[war];
	}

	/// <summary>
	/// A war's campaigns at sea (<see cref="CWikiSeaCampaignGrouping"/>), in the order they opened: its battles at sea that
	/// joined no campaign on land, chained by place and time, those of ten battles or of a quarter of them and three at
	/// least listed, named after their sea, coast or zone (<see cref="CWikiSeaCampaignName"/>), each with the convoy raids
	/// counted in it. <paramref name="smaller"/> is how many groups of fewer were left out.
	/// </summary>
	public List<CWikiCampaign> CampaignsAtSea(int war, out int smaller)
	{
		MakeCampaigns(war);
		smaller = _smallerCampaignsAtSea[war];
		return _campaignsAtSea[war];
	}

	/// <summary>A war's listed campaigns on land, then at sea.</summary>
	public IEnumerable<CWikiCampaign> AllCampaigns(int war) => Campaigns(war, out _).Concat(CampaignsAtSea(war, out _));

	private Dictionary<int, List<CWikiCampaign>> _campaignsAtSea = new();
	private Dictionary<int, int> _smallerCampaignsAtSea = new();

	private int[]? _landPieces;

	/// <summary>The size of the piece of land each province is on, by its id (<see cref="CWikiSeaCampaignGrouping.LandPieces"/>): worked out once a record.</summary>
	public int[] LandPieces => _landPieces ??= CWikiSeaCampaignGrouping.LandPieces(State);

	/// <summary>A war's campaigns on land and at sea, made once a war for a reading of the record: a commander's page asks for each of his battles.</summary>
	private void MakeCampaigns(int war)
	{
		if (_campaigns.ContainsKey(war))
		{
			return;
		}
		if (_campaigns.Count == 0)
		{
			(_campaignsCapitals, _campaignsProvinces) = (CapitalsFigure(), CWikiBattleTitles.ProvincesFigure(this));
		}
		var engagements = EngagementsOfWar(war).Select(Eng).ToList();
		var land = engagements.Where(e => e.Kind == ECombatKind.Land).ToList();
		List<CWikiCampaignGrouping.CGroup> groups = CWikiCampaignGrouping.Of(this, war, land);
		// A campaign: ten battles, or a quarter of the war's land battles - so a big war's sideshows are counted and not
		// listed, and a small war's fighting is a campaign too.
		int all = groups.Sum(g => g.Battles.Count);
		var kept = groups.Where(g => g.Battles.Count >= 10 || g.Battles.Count * 4 >= all).ToList();
		int smaller = groups.Count - kept.Count;
		var names = CWikiCampaignName.Of(this, war, kept);
		// Its battles at sea: those that joined a campaign on land - one of ten battles by then, so listed - and the rest in
		// campaigns at sea.
		CWikiSeaCampaignGrouping.CGrouped atSea = CWikiSeaCampaignGrouping.Of(this, war, groups,
			engagements.Where(e => CWikiSeaCampaignGrouping.IsAtSea(e.Kind)).ToList());
		var list = new List<CWikiCampaign>();
		var byBattle = new Dictionary<int, CWikiCampaign>();
		var byId = new Dictionary<int, CWikiCampaign>();
		// The campaigns too small to list, each with the last hour it may take a battle: a year after it opened, else the hour
		// its land's country surrendered, else the war's end.
		var unlisted = new Dictionary<int, long>();
		long warEnd = WarEndHour(war) is long end and >= 0 ? end : long.MaxValue;
		foreach (CWikiCampaignGrouping.CGroup g in groups.Except(kept))
		{
			unlisted[CampaignId(war, g.Id)] = Math.Min(Math.Min(g.Opened + CWikiCampaignGrouping.YearHours, g.Closed), warEnd);
		}
		for (int i = 0; i < kept.Count; i++)
		{
			CWikiCampaignGrouping.CGroup g = kept[i];
			var c = new CWikiCampaign
			{
				Id = CampaignId(war, g.Id), War = war, Leaders = () => SideLeaders(war, g.Battles), Engagements = g.Engagements, Name = names[i].Name, Display = names[i].Display,
				Battles = g.Battles, Land = g.Land, Continent = g.Continent, Invaded = names[i].Invaded, Surrendered = names[i].Surrendered,
				SeaBattles = atSea.Joined.TryGetValue(g.Id, out var joined) ? joined : new List<int>(),
			};
			list.Add(c);
			byId[c.Id] = c;
			foreach (int battle in c.AllBattles)
			{
				byBattle[battle] = c;
			}
		}
		var keptAtSea = atSea.AtSea.Where(g => CWikiSeaCampaignGrouping.Listed(g.Battles.Count, atSea.Unjoined)).ToList();
		foreach (CWikiSeaCampaignGrouping.CSeaGroup g in atSea.AtSea.Except(keptAtSea))
		{
			unlisted[CampaignId(war, g.Id)] = Math.Min(g.Opened + CWikiCampaignGrouping.YearHours, warEnd);
		}
		CWikiSeaCampaignGrouping.CountRaids(this, war, keptAtSea);
		var seaNames = CWikiSeaCampaignName.Of(this, war, keptAtSea);
		var listAtSea = new List<CWikiCampaign>();
		for (int i = 0; i < keptAtSea.Count; i++)
		{
			CWikiSeaCampaignGrouping.CSeaGroup g = keptAtSea[i];
			var c = new CWikiCampaign
			{
				Id = CampaignId(war, g.Id), War = war, Leaders = () => SideLeaders(war, g.Battles), Engagements = g.Engagements, Name = seaNames[i].Name, Display = seaNames[i].Display,
				Battles = g.Battles, AtSea = true, Raids = g.Raids, Sea = seaNames[i].Sea,
			};
			listAtSea.Add(c);
			byId[c.Id] = c;
			foreach (int battle in c.Battles)
			{
				byBattle[battle] = c;
			}
		}
		_campaigns[war] = list;
		_campaignsAtSea[war] = listAtSea;
		_campaignIndex[war] = (byBattle, byId, unlisted);
		_smallerCampaigns[war] = smaller;
		_smallerCampaignsAtSea[war] = atSea.AtSea.Count - keptAtSea.Count;
	}

	/// <summary>
	/// A campaign's id, from the battle that opened it in a war's grouping: that battle's number where its first engagement
	/// is of the war - every campaign's id at first - else the number of the battle's first engagement of the
	/// war. A battle can hold engagements of two wars and open a campaign in each, and its number opens the first
	/// engagement's war's: the other's is told by its own engagement, a number no battle has and no other campaign takes.
	/// </summary>
	private int CampaignId(int war, int battle)
	{
		if (Eng(battle).War == war)
		{
			return battle;
		}
		int id = int.MaxValue;
		foreach (int n in EngagementsOf(battle))
		{
			if (Eng(n).War == war && n < id)
			{
				id = n;
			}
		}
		return id == int.MaxValue ? battle : id;
	}

	/// <summary>
	/// Each side's leader in some battles of a war: of the countries of their camps, each on the war's side it was on as the
	/// battle began, the one in most of them, the first by tag of two as many; the first battle's camps' first where a side
	/// has none.
	/// </summary>
	private (string First, string Second) SideLeaders(int war, List<int> battles)
	{
		var counts = new Dictionary<(string Tag, int Side), int>();
		// A country on one side all the war is on it at any hour, asked once.
		var spans = SideSpans(war);
		var always = new Dictionary<string, int>();
		int Side(string tag, long hour)
		{
			if (!always.TryGetValue(tag, out int side))
			{
				always[tag] = side = !spans.TryGetValue(tag, out var list) || list.Count == 0 ? 0 : list.All(s => s.Side == list[0].Side) ? list[0].Side : -1;
			}
			return side >= 0 ? side : SideAt(war, tag, hour);
		}
		foreach (int battle in battles)
		{
			long began = Eng(battle).Start;
			for (int camp = 1; camp <= 2; camp++)
			{
				// A camp's countries are each named once.
				foreach (string tag in CampCountries(battle, camp))
				{
					if (Side(tag, began) is > 0 and int side)
					{
						counts[(tag, side)] = counts.GetValueOrDefault((tag, side)) + 1;
					}
				}
			}
		}
		string Leader(int side, int camp) => counts.Where(p => p.Key.Side == side).OrderByDescending(p => p.Value).ThenBy(p => p.Key.Tag, StringComparer.Ordinal)
			.Select(p => p.Key.Tag).FirstOrDefault() ?? CampCountries(battles[0], camp).FirstOrDefault() ?? "";
		return (Leader(1, 1), Leader(2, 2));
	}

	/// <summary>
	/// Each country's first side in a war - 1 the attackers', 2 the defenders' - as the record told them joining, and the
	/// game's own sides for one under way as the record began: who was in it, for a list. A side at an hour - what a
	/// figure, a map or a battle is credited by - is <see cref="SideAt"/> or <see cref="SideIn"/>, a country that changed
	/// sides being on each in its turn.
	/// </summary>
	public Dictionary<string, int> WarSides(int war)
	{
		var sides = new Dictionary<string, int>();
		CPlaythroughTable t = T("war_side");
		foreach (int row in t.Where(C(t, "war"), war))
		{
			sides.TryAdd(Text(t[row, C(t, "country")]), t[row, C(t, "attacking")] == 1 ? 1 : 2);
		}
		if (war >= 1 && war <= State.Wars.Count)
		{
			foreach (var tag in WarSide(war, 1))
			{
				sides.TryAdd(tag.Value, 1);
			}
			foreach (var tag in WarSide(war, 2))
			{
				sides.TryAdd(tag.Value, 2);
			}
		}
		return sides;
	}

	private readonly Dictionary<int, Dictionary<string, CWikiLosses>> _warLosses = new();

	/// <summary>
	/// What each country lost in a war: men in its land engagements, air strength in its engagements, warships sunk in them,
	/// convoy ships lost to its raids. The men are those its list of battles gives as lost on land: an army's men lost to an
	/// air attack are the air attack's, on its own page, and not here.
	/// </summary>
	public Dictionary<string, CWikiLosses> WarLosses(int war)
	{
		if (_warLosses.TryGetValue(war, out var known))
		{
			return known;
		}
		var losses = new Dictionary<string, CWikiLosses>();
		foreach (var group in WarLossesBySide(war).GroupBy(p => p.Key.Tag))
		{
			losses[group.Key] = CWikiLosses.Sum(group.Select(p => p.Value));
		}
		_warLosses[war] = losses;
		return losses;
	}

	private readonly Dictionary<int, Dictionary<(string Tag, int Side), CWikiLosses>> _warLossesBySide = new();

	/// <summary>
	/// <see cref="WarLosses"/> parted by the side of the war each country was on as each loss was suffered
	/// (<see cref="SideAt"/>): an engagement's by the hour it began, a ship sunk by its engagement's, a convoy's by the raid's
	/// hour - so that a country that changed sides counts for each with what it lost on it. A country of none of the war's
	/// sides is under side 0.
	/// </summary>
	public Dictionary<(string Tag, int Side), CWikiLosses> WarLossesBySide(int war)
	{
		if (_warLossesBySide.TryGetValue(war, out var known))
		{
			return known;
		}
		// The months' exact figures summed: the same losses, a side's total its months' to the thousandth.
		var losses = new Dictionary<(string Tag, int Side), CWikiLosses>();
		foreach (var group in WarLossesByMonth(war).GroupBy(p => (p.Key.Tag, p.Key.Side)))
		{
			losses[group.Key] = CWikiLosses.Sum(group.Select(p => p.Value));
		}
		_warLossesBySide[war] = losses;
		return losses;
	}

	private readonly Dictionary<int, Dictionary<(string Tag, int Side, int Month), CWikiLosses>> _warLossesByMonth = new();

	/// <summary>
	/// <see cref="WarLossesBySide"/> parted by month as well: each loss in the month of the hour that gives its side - an
	/// engagement's the month it began, a ship sunk its engagement's, a convoy's the raid's - <c>Month</c> the day number of
	/// that month's first day. Exact figures, so that a side's months add up to its total to the thousandth.
	/// </summary>
	public Dictionary<(string Tag, int Side, int Month), CWikiLosses> WarLossesByMonth(int war)
	{
		if (_warLossesByMonth.TryGetValue(war, out var known))
		{
			return known;
		}
		CPlaythroughTable units = T("battle_unit"), sunk = T("ship_sunk"), raids = T("convoy_raid");
		var losses = new Dictionary<(string Tag, int Side, int Month), CWikiLosses>();
		CWikiLosses Of(string tag, long hour)
		{
			CDate d = DateOf(hour);
			var key = (tag, SideAt(war, tag, hour), new CDate(d.Year, d.Month, 1).DayNumber);
			return losses.TryGetValue(key, out var l) ? l : losses[key] = new CWikiLosses();
		}
		var inWar = new HashSet<int>();
		foreach (int number in EngagementsOfWar(war))
		{
			inWar.Add(number);
			// By what lost it: an army's units lose men, in a land engagement, a wing air strength, whatever the engagement, and
			// a fleet's damage is told by the ships it lost, counted below. An engagement still being fought, what it cost so far;
			// as of a past day, none of it - the record writes what an engagement cost as it ends, so that what it holds of one
			// still being fought that day is not the whole (section 9).
			if (Past && Eng(number).Ongoing)
			{
				continue;
			}
			bool onLand = Eng(number).Kind == ECombatKind.Land;
			var lossRows = units.Where(C(units, "battle"), number)
				.Select(u => (Owner: Text(units[u, C(units, "owner")]), Unit: units[u, C(units, "unit")], Lost: (long)units[u, C(units, "strength_lost")]))
				.Concat(OpenLosses(number).Select(o => (o.Owner, o.Unit, o.Lost)));
			long began = Eng(number).Start;
			foreach ((string owner, int unitId, long lost) in lossRows)
			{
				CWikiLosses l = Of(owner, began);
				switch (UnitKind(unitId))
				{
					case EUnitKind.Air:
						l.Air += lost;
						break;
					case EUnitKind.Navy:
						break;
					default:
						if (onLand)
						{
							l.LandStrength += lost;
						}
						break;
				}
			}
		}
		for (int row = 0; row < sunk.Count; row++)
		{
			if (inWar.Contains(sunk[row, C(sunk, "battle")]))
			{
				Of(Text(sunk[row, C(sunk, "owner")]), Eng(sunk[row, C(sunk, "battle")]).Start).Ships++;
			}
		}
		foreach (int row in raids.Where(C(raids, "war"), war))
		{
			Of(Text(raids[row, C(raids, "convoy")]), raids.Hours[row]).Convoy += raids[row, C(raids, "escorts_before")] - raids[row, C(raids, "escorts_after")]
				+ raids[row, C(raids, "transports_before")] - raids[row, C(raids, "transports_after")];
		}
		_warLossesByMonth[war] = losses;
		return losses;
	}

	/// <summary>
	/// What a country lost in engagements and raids that went to wars it was never in (<see cref="CountryWars"/>), by war -
	/// 0 for those of no war, as against rebels - each as <see cref="WarLosses"/> counts it, and only those with a loss.
	/// A battle goes to the first war its two leading countries are opposed in (<c>playthrough.md</c>, section 2), so a
	/// country fighting beside another may lose men in the other's war: with these its wars' losses are all it lost.
	/// </summary>
	public SortedDictionary<int, CWikiLosses> LossesInOtherWars(string tag)
	{
		Build();
		var its = CountryWars(tag).Select(x => x.War).ToHashSet();
		CPlaythroughTable raids = T("convoy_raid");
		var wars = _engagements!.Values.Select(e => e.War)
			.Concat(Enumerable.Range(0, raids.Count).Select(row => raids[row, C(raids, "war")]))
			.Where(war => !its.Contains(war)).ToHashSet();
		var found = new SortedDictionary<int, CWikiLosses>();
		foreach (int war in wars)
		{
			if (WarLosses(war).TryGetValue(tag, out var lost) && lost.LandStrength + lost.Air + lost.Ships + lost.Convoy != 0)
			{
				found[war] = lost;
			}
		}
		return found;
	}

	/// <summary>
	/// The wars a country fought, in the order they began: each its war, its side (1 the attackers', 2 the defenders'),
	/// when it joined and when it left - -1 where the record does not say, as for one at war as the record began, or
	/// still at war.
	/// </summary>
	public List<(int War, int Side, long Joined, long Left)> CountryWars(string tag)
	{
		CPlaythroughTable sides = T("war_side");
		int code = Record.Texts.Find(tag);
		var wars = new Dictionary<int, (int Side, long Joined, long Left)>();
		if (code != 0)
		{
			foreach (int row in sides.Where(C(sides, "country"), code))
			{
				int war = sides[row, C(sides, "war")];
				int side = sides[row, C(sides, "attacking")] == 1 ? 1 : 2;
				bool joined = sides[row, C(sides, "joined")] == 1;
				(int Side, long Joined, long Left) was = wars.GetValueOrDefault(war, (side, -1L, -1L));
				wars[war] = joined ? (side, was.Joined < 0 ? sides.Hours[row] : was.Joined, -1) : (was.Side, was.Joined, sides.Hours[row]);
			}
		}
		for (int war = 1; war <= State.Wars.Count; war++)
		{
			if (WarSide(war, 1).Any(t => t.Value == tag))
			{
				wars.TryAdd(war, (1, -1, -1));
			}
			else if (WarSide(war, 2).Any(t => t.Value == tag))
			{
				wars.TryAdd(war, (2, -1, -1));
			}
		}
		return wars.Select(p => (p.Key, p.Value.Side, p.Value.Joined, p.Value.Left)).OrderBy(p => p.Key).ToList();
	}

	/// <summary>
	/// Strength lost by cause - in battle, to attrition, to air attack, in transports, when shattered - by the units a filter
	/// keeps, of the countries given, in the months from one hour to another. Each row is written at a month's turn and is
	/// that month's: a row counts where the month it closes has any hour between the hours - it ends at or after the first,
	/// and begins at or before the last.
	/// </summary>
	public Dictionary<ELossCause, long> LossesByCause(IEnumerable<string> owners, long from, long to, Func<int, bool> keep) =>
		LossesByCause(owners, new[] { (from, to) }, keep);

	/// <summary>
	/// <see cref="LossesByCause(IEnumerable{string}, long, long, Func{int, bool})"/> over several spans of hours, each
	/// from its first to its last: a month's row counts, once, where the month has any hour in any of them - whole, the
	/// record keeping a month's losses as one figure.
	/// </summary>
	public Dictionary<ELossCause, long> LossesByCause(IEnumerable<string> owners, IReadOnlyList<(long From, long To)> spans, Func<int, bool> keep)
	{
		CPlaythroughTable losses = T("losses");
		var byCause = new Dictionary<ELossCause, long>();
		foreach (string owner in owners)
		{
			int code = Record.Texts.Find(owner);
			if (code == 0)
			{
				continue;
			}
			foreach (int row in losses.Where(C(losses, "owner"), code))
			{
				long closes = losses.Hours[row] - 1;
				CDate month = DateOf(closes);
				long opens = HourOf(new CDate(month.Year, month.Month, 1));
				if (spans.Any(s => closes >= s.From && opens <= s.To) && keep(losses[row, C(losses, "unit")]))
				{
					var cause = (ELossCause)losses[row, C(losses, "cause")];
					byCause[cause] = byCause.GetValueOrDefault(cause) + losses[row, C(losses, "strength")];
				}
			}
		}
		return byCause;
	}

	/// <summary>
	/// The distance between two provinces' centres in the game's kilometres: four to a pixel, the shorter way round the map
	/// - its east edge beside its west - as the original measures how far apart two provinces are (<c>CMapDistance</c>: its
	/// "km from" a province, an air unit's range), and as a unit's speed in kilometres an hour covers them. A state given
	/// no map's width (a test's) does not wrap. At first the map's width was taken as the earth's girth, some
	/// 7.1 km a pixel, which the map's rows - stretched north and south away from the equator - make 1.5 times too far in
	/// Europe and the North Atlantic, and 1.8 times the game's own figure everywhere.
	/// </summary>
	public double Km(int from, int to)
	{
		if (from <= 0 || to <= 0 || from >= State.Provinces.Count || to >= State.Provinces.Count)
		{
			return 0;
		}
		return Math.Sqrt(OpenHOI3.Sim.Provinces.CMapDistance.Squared(State.Province(from), State.Province(to), State.MapWidth));
	}

	/// <summary>
	/// A unit's road as the record saw it: where it was made, then each province it moved to, in order, with the hour; the
	/// provinces crossed between two hours are not in it (<c>playthrough.md</c>, section 7).
	/// </summary>
	public List<(long Hour, int Province)> Road(int unit)
	{
		CPlaythroughTable moved = T("unit_moved"), created = T("unit_created");
		var road = new List<(long Hour, int Province)>();
		int made = created.Where(C(created, "unit"), unit).FirstOrDefault(-1);
		if (made >= 0)
		{
			road.Add((created.Hours[made], created[made, C(created, "province")]));
		}
		foreach (int row in moved.Where(C(moved, "unit"), unit))
		{
			road.Add((moved.Hours[row], moved[row, C(moved, "province")]));
		}
		return road;
	}

	/// <summary>How far a road went, in kilometres, its steps added.</summary>
	public double RoadKm(List<(long Hour, int Province)> road)
	{
		double km = 0;
		for (int i = 1; i < road.Count; i++)
		{
			km += Km(road[i - 1].Province, road[i].Province);
		}
		return km;
	}

	private Dictionary<int, double>? _divisionKm;

	/// <summary>Where each division stood last as <see cref="_divisionKm"/> was read, and the rows of <c>unit_created</c> and <c>unit_moved</c> read.</summary>
	private Dictionary<int, int>? _divisionLast;
	private int _divisionCreated, _divisionMoved;

	/// <summary>Every division's road in kilometres, read once: for the division that marched the furthest.</summary>
	public Dictionary<int, double> DivisionKm()
	{
		if (_divisionKm is null)
		{
			var km = new Dictionary<int, double>();
			CPlaythroughTable moved = T("unit_moved"), created = T("unit_created");
			var last = new Dictionary<int, int>();
			for (int row = 0; row < created.Count; row++)
			{
				if ((EUnitKind)created[row, C(created, "kind")] == EUnitKind.Division)
				{
					last[created[row, C(created, "unit")]] = created[row, C(created, "province")];
				}
			}
			AddMarches(km, last, moved, 0);
			(_divisionKm, _divisionLast, _divisionCreated, _divisionMoved) = (km, last, created.Count, moved.Count);
		}
		return _divisionKm;
	}

	/// <summary>
	/// Every division's road in kilometres as the record held it at an hour of the division's own, <paramref name="upto"/>:
	/// its making and its moves recorded by then, as the record cut at that hour reads them (<see cref="DivisionKm()"/>) -
	/// what the main page under the Wiki's fog of war ranks the marches by, each as its unit's page is seen. Not kept.
	/// </summary>
	public Dictionary<int, double> DivisionKm(Func<int, long> upto)
	{
		var km = new Dictionary<int, double>();
		CPlaythroughTable moved = T("unit_moved"), created = T("unit_created");
		var last = new Dictionary<int, int>();
		var cut = new Dictionary<int, long>();
		int unitColumn = C(created, "unit"), kindColumn = C(created, "kind"), provinceColumn = C(created, "province");
		for (int row = 0; row < created.Count; row++)
		{
			if ((EUnitKind)created[row, kindColumn] != EUnitKind.Division)
			{
				continue;
			}
			int unit = created[row, unitColumn];
			if (!cut.TryGetValue(unit, out long hour))
			{
				cut[unit] = hour = upto(unit);
			}
			if (created.Hours[row] <= hour)
			{
				last[unit] = created[row, provinceColumn];
			}
		}
		int movedUnit = C(moved, "unit"), movedProvince = C(moved, "province");
		for (int row = 0; row < moved.Count; row++)
		{
			int unit = moved[row, movedUnit];
			if (last.TryGetValue(unit, out int was) && moved.Hours[row] <= cut[unit])
			{
				int to = moved[row, movedProvince];
				km[unit] = km.GetValueOrDefault(unit) + Km(was, to);
				last[unit] = to;
			}
		}
		return km;
	}

	/// <summary>The divisions' moves from a row of <c>unit_moved</c> on added to their roads, in order.</summary>
	private void AddMarches(Dictionary<int, double> km, Dictionary<int, int> last, CPlaythroughTable moved, int from)
	{
		int unitColumn = C(moved, "unit"), provinceColumn = C(moved, "province");
		for (int row = from; row < moved.Count; row++)
		{
			int unit = moved[row, unitColumn];
			if (last.TryGetValue(unit, out int was))
			{
				int to = moved[row, provinceColumn];
				km[unit] = km.GetValueOrDefault(unit) + Km(was, to);
				last[unit] = to;
			}
		}
	}

	/// <summary>
	/// The divisions' roads taken over and grown: those made since start where they were made, then every move since is
	/// added, as read whole - unless a division made since was told made before, or had moved before it was told made,
	/// which read whole would start its road elsewhere.
	/// </summary>
	private void GrowDivisionKm(CWikiRecord was)
	{
		(Dictionary<int, double>? km, Dictionary<int, int>? last) = (was._divisionKm, was._divisionLast);
		(was._divisionKm, was._divisionLast) = (null, null);
		if (km is null || last is null)
		{
			return;
		}
		CPlaythroughTable moved = T("unit_moved"), created = T("unit_created");
		if (created.Count < was._divisionCreated || moved.Count < was._divisionMoved)
		{
			RemadeIndexes.Add("roads");
			return;
		}
		int unitColumn = C(created, "unit"), kindColumn = C(created, "kind"), provinceColumn = C(created, "province"), movedUnit = C(moved, "unit");
		for (int row = was._divisionCreated; row < created.Count; row++)
		{
			if ((EUnitKind)created[row, kindColumn] != EUnitKind.Division)
			{
				continue;
			}
			int unit = created[row, unitColumn];
			if (last.ContainsKey(unit) || moved.Where(movedUnit, unit).FirstOrDefault(int.MaxValue) < was._divisionMoved)
			{
				RemadeIndexes.Add("roads");
				return;
			}
			last[unit] = created[row, provinceColumn];
		}
		AddMarches(km, last, moved, was._divisionMoved);
		(_divisionKm, _divisionLast, _divisionCreated, _divisionMoved) = (km, last, created.Count, moved.Count);
		GrownIndexes.Add("roads");
	}

	/// <summary>A cause of loss in words, as a phrase after "lost": "in battle", "to attrition".</summary>
	public string CausePhrase(ELossCause cause) => cause switch
	{
		ELossCause.Combat => Words.Text("WIKI_CAUSE_COMBAT", "in battle"),
		ELossCause.Bombing => Words.Text("WIKI_CAUSE_BOMBING", "to air attack"),
		ELossCause.Nuke => Words.Text("WIKI_CAUSE_NUKE", "to nuclear attack"),
		ELossCause.Transport => Words.Text("WIKI_CAUSE_TRANSPORT", "at sea, aboard transports"),
		ELossCause.Attrition => Words.Text("WIKI_CAUSE_ATTRITION", "to attrition"),
		ELossCause.Rotation => Words.Text("WIKI_CAUSE_ROTATION", "to rotation home"),
		ELossCause.Shattered => Words.Text("WIKI_CAUSE_SHATTERED", "when shattered"),
		ELossCause.Script => Words.Text("WIKI_CAUSE_SCRIPT", "to an event"),
		_ => Words.Text("WIKI_CAUSE_OTHER", "otherwise"),
	};

	/// <summary>The technology levels a country was the first in the world to research, in the order it did (<see cref="CWikiFirsts"/>).</summary>
	public List<(string Technology, int Level)> FirstsOf(string tag) => CWikiFirsts.Of(this, tag);

	/// <summary>A war's engagements, those still being fought among them, in the order they began.</summary>
	public List<int> EngagementsOfWar(int war)
	{
		Build();
		if (_warEngagements is null)
		{
			// Every war's at once, in one pass: the record's engagements in the order they were filled in, then each war's in
			// the order they began - a sort that keeps equals in that order.
			var wars = new Dictionary<int, List<CEngagement>>();
			foreach (CEngagement e in _engagements!.Values)
			{
				(wars.TryGetValue(e.War, out var list) ? list : wars[e.War] = new List<CEngagement>()).Add(e);
			}
			_warEngagements = wars.ToDictionary(p => p.Key, p => p.Value.OrderBy(e => e.Start).Select(e => e.Number).ToArray());
		}
		return _warEngagements.TryGetValue(war, out int[]? numbers) ? new List<int>(numbers) : new List<int>();
	}

	/// <summary>Each war's engagements in the order they began, for <see cref="EngagementsOfWar"/>.</summary>
	private Dictionary<int, int[]>? _warEngagements;

	/// <summary>The campaign a battle was fought in, or null for one of no campaign's.</summary>
	public CWikiCampaign? CampaignOf(int battle)
	{
		int war = Eng(battle).War;
		if (war == 0)
		{
			return null;
		}
		Campaigns(war, out _);
		return _campaignIndex[war].ByBattle.GetValueOrDefault(battle);
	}

	/// <summary>
	/// A campaign by its id, in whichever war it was - the war of the engagement of that number, which a campaign's id always
	/// is (<see cref="CampaignId"/>): null where no listed campaign has it.
	/// </summary>
	public CWikiCampaign? Campaign(int id)
	{
		if (!IsEngagement(id))
		{
			return null;
		}
		int war = Eng(id).War;
		if (war == 0)
		{
			return null;
		}
		Campaigns(war, out _);
		return _campaignIndex[war].ById.GetValueOrDefault(id);
	}

	/// <summary>
	/// Whether an id is that of a campaign too small to list now that may yet be listed: one of its war's, on land or at
	/// sea, still able to take a battle as the record stands - opened no more than a year before, its land's country not
	/// surrendered since, the war not over. A campaign that can take no more battles can never be listed again: a
	/// war's battles only grow, and with them the quarter it falls short of.
	/// </summary>
	public bool MayYetBeListed(int id)
	{
		if (!IsEngagement(id) || Eng(id).War is not (> 0 and int war))
		{
			return false;
		}
		Campaigns(war, out _);
		return _campaignIndex[war].Smaller.TryGetValue(id, out long until) && Now <= until;
	}

	/// <summary>
	/// The campaign an address's id names: the campaign of that id, else the one that holds the battle of that number - what
	/// a campaign's id from before campaigns were grouped by place names now, its first battle having gone to another
	/// (<c>docs/mechanics/wiki.md</c>, section 3) - null where neither is.
	/// </summary>
	public CWikiCampaign? CampaignAt(int id) => Campaign(id) ?? (IsEngagement(id) ? CampaignOf(BattleOf(id)) : null);

	/// <summary>The war a number names: its name as the game says it.</summary>
	public string WarName(int war) => war >= 1 && war <= State.Wars.Count ? Screens.CWarText.Name(Words.Game, State.Wars[war - 1]) : $"#{war}";

	/// <summary>Whether a name is words to show: localised, or written out in words in the file rather than a key such as <c>EVTNAME990000</c>.</summary>
	private bool Worded(string name) => Words.Has(name) || name.Any(char.IsWhiteSpace) || !name.Any(c => c == '_' || char.IsDigit(c));

	// ---- What units and commanders inflicted; a commander's record by circumstance; a country's enemies ---------------

	/// <summary>
	/// Strength dealt as <c>battle_unit.strength_dealt</c> keeps it - <see cref="CBattleDamage.Fine"/> times finer than
	/// what is taken - in thousandths of strength, as <see cref="Men"/> takes it.
	/// </summary>
	public static long Dealt(long figure) => figure / CBattleDamage.Fine;

	private readonly Dictionary<int, Dictionary<int, (long Inflicted, long Lost)>> _inflicted = new();

	/// <summary>
	/// What a unit's fire took off the enemy in each land battle it fought, and what it lost in the same battles, in
	/// thousandths of strength, by battle: <c>battle_unit</c>'s dealt - what its targets lost by it (<c>CBattleDamages</c>),
	/// so the two camps of a battle add up - and its strength lost, over the engagements that have ended. The game keeps
	/// what is dealt in land battles alone, so the others are not here.
	/// </summary>
	public Dictionary<int, (long Inflicted, long Lost)> InflictedByBattle(int unit)
	{
		if (_inflicted.TryGetValue(unit, out var known))
		{
			return known;
		}
		CPlaythroughTable units = T("battle_unit");
		var raw = new Dictionary<int, (long Dealt, long Lost)>();
		foreach (int row in units.Where(C(units, "unit"), unit))
		{
			int engagement = units[row, C(units, "battle")];
			if (!IsEngagement(engagement) || Eng(engagement).Kind != ECombatKind.Land)
			{
				continue;
			}
			int battle = BattleOf(engagement);
			(long dealt, long lost) = raw.GetValueOrDefault(battle);
			raw[battle] = (dealt + units[row, C(units, "strength_dealt")], lost + units[row, C(units, "strength_lost")]);
		}
		var byBattle = raw.ToDictionary(p => p.Key, p => (Dealt(p.Value.Dealt), p.Value.Lost));
		_inflicted[unit] = byBattle;
		return byBattle;
	}

	/// <summary>
	/// What a unit inflicted on the enemy over all its land battles and what it lost in them, in thousandths of strength
	/// (<see cref="InflictedByBattle"/>): for an order of merit, and a unit's page.
	/// </summary>
	public (long Inflicted, long Lost) Inflicted(int unit)
	{
		var byBattle = InflictedByBattle(unit);
		return (byBattle.Values.Sum(b => b.Inflicted), byBattle.Values.Sum(b => b.Lost));
	}

	private readonly Dictionary<int, Dictionary<int, (int Camp, HashSet<int> Engagements, List<int> Units)>> _leaderBattles = new();

	/// <summary>The engagements still being fought with a leader named for a side, for <see cref="LeaderBattles"/>.</summary>
	private List<CEngagement>? _ongoing;

	/// <summary>
	/// The battles a commander fought: by battle, the camp he fought for, the engagements he was in - a side led, or a
	/// unit of his fighting - and the units of his that fought. The game names a side's highest-ranked leader alone, so a
	/// general whose division fought under a corps' commander is found by the division's rows (<c>battle_unit.leader</c>);
	/// and it names an army's general under an air attack too, which is not his battle (<see cref="LeaderFits"/>).
	/// </summary>
	public Dictionary<int, (int Camp, HashSet<int> Engagements, List<int> Units)> LeaderBattles(int leader)
	{
		if (_leaderBattles.TryGetValue(leader, out var known))
		{
			return known;
		}
		CPlaythroughTable ended = T("battle_ended"), fought = T("battle_unit");
		var byBattle = new Dictionary<int, (int Camp, HashSet<int> Engagements, List<int> Units)>();
		void Count(int engagement, int camp, int unit)
		{
			int battle = BattleOf(engagement);
			if (!byBattle.TryGetValue(battle, out var was))
			{
				byBattle[battle] = was = (camp, new HashSet<int>(), new List<int>());
			}
			was.Engagements.Add(engagement);
			if (unit != 0 && !was.Units.Contains(unit))
			{
				was.Units.Add(unit);
			}
		}
		int endedBattle = C(ended, "battle");
		foreach ((string column, int side) in new[] { ("attacker_leader", 1), ("defender_leader", 2) })
		{
			foreach (int row in ended.Where(C(ended, column), leader))
			{
				var e = Eng(ended[row, endedBattle]);
				if (LeaderFits(leader, e.Kind))
				{
					Count(e.Number, Camp(e.Number, side), 0);
				}
			}
		}
		int foughtBattle = C(fought, "battle"), foughtUnit = C(fought, "unit");
		// Whether he fits a kind, asked again only where the kind changes from the row before: a commander's rows are many.
		ECombatKind? fitKind = null;
		bool fit = false;
		Build();
		foreach (int row in fought.Where(C(fought, "leader"), leader))
		{
			int engagement = fought[row, foughtBattle];
			if (!_engagements!.TryGetValue(engagement, out CEngagement? found))
			{
				continue;
			}
			if (fitKind != found.Kind)
			{
				(fitKind, fit) = (found.Kind, LeaderFits(leader, found.Kind));
			}
			if (fit)
			{
				Count(engagement, UnitCamp(fought, row), fought[row, foughtUnit]);
			}
		}
		// An engagement still being fought has no rows for the units still in it: the leader the game names for a side now,
		// as a battle's infobox counts him (CWikiBattleCommanders), so that every commander it names has the battle here.
		_ongoing ??= _engagements!.Values.Where(e => e.Ongoing && (e.AttackerLeader != 0 || e.DefenderLeader != 0)).OrderBy(e => e.Number).ToList();
		foreach (CEngagement e in _ongoing)
		{
			foreach ((int named, int side) in new[] { (e.AttackerLeader, 1), (e.DefenderLeader, 2) })
			{
				if (named == leader && LeaderFits(leader, e.Kind))
				{
					Count(e.Number, Camp(e.Number, side), 0);
				}
			}
		}
		_leaderBattles[leader] = byBattle;
		return byBattle;
	}

	/// <summary>
	/// What a commander's side inflicted and lost in the land engagements he fought, in thousandths of strength: every unit
	/// of his camp in each, not his own alone - a commander is judged by the fight he was in.
	/// </summary>
	public (long Inflicted, long Lost) LeaderInflicted(int leader)
	{
		CPlaythroughTable units = T("battle_unit");
		long dealt = 0, lost = 0;
		foreach ((int _, var b) in LeaderBattles(leader))
		{
			foreach (int engagement in b.Engagements)
			{
				if (Eng(engagement).Kind != ECombatKind.Land)
				{
					continue;
				}
				foreach (int row in units.Where(C(units, "battle"), engagement))
				{
					if (UnitCamp(units, row) == b.Camp)
					{
						dealt += units[row, C(units, "strength_dealt")];
						lost += units[row, C(units, "strength_lost")];
					}
				}
			}
		}
		return (Dealt(dealt), lost);
	}

	/// <summary>
	/// A commander's record by circumstance: his battles (<see cref="LeaderBattles"/>) counted by the ground of a land
	/// battle's province, by the sky most of his engagements in it began under - fair, rain or storm, snow or blizzard -
	/// and whether at least half of them began at night, on frozen ground or in mud, and by the season most began in;
	/// each row the battles his side won and lost. Rows with no battle are left out; a group's rows in its own order, the
	/// ground's by battles. From <c>battle_started</c>'s columns.
	/// </summary>
	public List<CWikiCircumstance> LeaderRecordBy(int leader)
	{
		var rows = new Dictionary<(int Group, string Key), CWikiCircumstance>();
		void Add(int group, string key, int order, string label, bool won, bool lost)
		{
			if (!rows.TryGetValue((group, key), out var row))
			{
				rows[(group, key)] = row = new CWikiCircumstance { Group = group, Key = $"{order:D2}{key}", Label = label };
			}
			row.Battles++;
			row.Won += won ? 1 : 0;
			row.Lost += lost ? 1 : 0;
		}
		static int Most(IEnumerable<int> values) => values.GroupBy(v => v).OrderByDescending(g => g.Count()).First().Key;
		foreach ((int battle, var b) in LeaderBattles(leader))
		{
			var engagements = b.Engagements.Select(Eng).OrderBy(e => e.Start).ToList();
			int victor = Victor(battle);
			bool won = victor != 0 && victor == b.Camp, lost = victor != 0 && victor != b.Camp;
			CEngagement first = engagements[0];
			if (first.Kind == ECombatKind.Land && TerrainPhrase(first.Province) is { Length: > 0 } ground)
			{
				Add(CWikiCircumstance.Ground, State.Province(first.Province).Terrain?.Name ?? "", 0, CWikiWords.Capital(ground), won, lost);
			}
			// Ties go to the first engagement's: a group keeps the order it was first met in.
			int sky = Most(engagements.Select(e => e.Weather switch { 4 or 5 => 1, 6 or 7 => 2, _ => 0 }));
			Add(CWikiCircumstance.Weather, "sky" + sky, sky, sky switch
			{
				1 => Words.Text("WIKI_CIRCUMSTANCE_RAIN", "Rain or storm"),
				2 => Words.Text("WIKI_CIRCUMSTANCE_SNOW", "Snow or blizzard"),
				_ => Words.Text("WIKI_CIRCUMSTANCE_FAIR", "Fair skies"),
			}, won, lost);
			bool Mostly(Func<CEngagement, bool> holds) => engagements.Count(holds) * 2 >= engagements.Count;
			if (Mostly(e => e.Night == 1))
			{
				Add(CWikiCircumstance.Weather, "night", 3, Words.Text("WIKI_CIRCUMSTANCE_NIGHT", "At night"), won, lost);
			}
			if (Mostly(e => e.Frozen > 0))
			{
				Add(CWikiCircumstance.Weather, "frozen", 4, Words.Text("WIKI_CIRCUMSTANCE_FROZEN", "On frozen ground"), won, lost);
			}
			else if (Mostly(e => e.Mud > 0))
			{
				Add(CWikiCircumstance.Weather, "mud", 5, Words.Text("WIKI_CIRCUMSTANCE_MUD", "In mud"), won, lost);
			}
			int season = Most(engagements.Select(e => e.Season));
			if (season is >= 1 and <= 5)
			{
				Add(CWikiCircumstance.Season, season.ToString(), season, CWikiWords.Capital(season switch
				{
					1 => Words.Text("WIKI_SEASON_1", "late winter"), 2 => Words.Text("WIKI_SEASON_2", "spring"), 3 => Words.Text("WIKI_SEASON_3", "summer"),
					4 => Words.Text("WIKI_SEASON_4", "autumn"), _ => Words.Text("WIKI_SEASON_5", "winter"),
				}), won, lost);
			}
		}
		return rows.Values.OrderBy(x => x.Group).ThenBy(x => x.Group == CWikiCircumstance.Ground ? -x.Battles : 0)
			.ThenBy(x => x.Key, StringComparer.Ordinal).ToList();
	}

	private Dictionary<int, Dictionary<string, long>>? _strengthByEngagement;

	/// <summary>
	/// The men each country lost in an engagement on land and under air attack - its army's units' strength lost, a point a
	/// hundred men, as <see cref="WarLosses"/> counts them on land - with what one still being fought has cost so far. A sum
	/// over engagements adds <see cref="StrengthLostIn"/> and rounds once.
	/// </summary>
	public long MenLostIn(int engagement, string country) => Men(StrengthLostIn(engagement, country));

	/// <summary>The strength in thousandths <see cref="MenLostIn"/> rounds: its army's units' in the engagement, summed exact.</summary>
	public long StrengthLostIn(int engagement, string country)
	{
		if (_strengthByEngagement is null)
		{
			var menBy = new Dictionary<int, Dictionary<string, long>>();
			CPlaythroughTable units = T("battle_unit");
			AddStrengthLost(menBy, units, 0, units.Count);
			_strengthOpen = AddOpenStrengthLost(menBy);
			(_strengthByEngagement, _strengthRows) = (menBy, units.Count);
		}
		return _strengthByEngagement.TryGetValue(engagement, out var lost) ? lost.GetValueOrDefault(country) : 0;
	}

	/// <summary>The rows of <c>battle_unit</c> <see cref="_strengthByEngagement"/> was summed from, and the engagements it added the game's losses of.</summary>
	private int _strengthRows;
	private HashSet<int>? _strengthOpen;

	/// <summary>An army's unit's strength lost on rows of <c>battle_unit</c> added to its engagement's, by owner.</summary>
	private void AddStrengthLost(Dictionary<int, Dictionary<string, long>> menBy, CPlaythroughTable units, int from, int to)
	{
		int battleColumn = C(units, "battle"), ownerColumn = C(units, "owner"), unitColumn = C(units, "unit"), lostColumn = C(units, "strength_lost");
		for (int row = from; row < to; row++)
		{
			AddStrength(menBy, units[row, battleColumn], Text(units[row, ownerColumn]), units[row, unitColumn], units[row, lostColumn]);
		}
	}

	/// <summary>What the engagements still being fought have cost so far, by the game, added; the engagements added to.</summary>
	private HashSet<int> AddOpenStrengthLost(Dictionary<int, Dictionary<string, long>> menBy)
	{
		var open = new HashSet<int>();
		foreach (var battle in Record.OpenBattleLosses().Where(_ => !Past))
		{
			foreach (var u in battle.Units)
			{
				AddStrength(menBy, battle.Battle, u.Owner, u.Unit, u.Lost);
				open.Add(battle.Battle);
			}
		}
		return open;
	}

	private void AddStrength(Dictionary<int, Dictionary<string, long>> menBy, int number, string owner, int unit, long lost)
	{
		if (UnitKind(unit) is EUnitKind.Air or EUnitKind.Navy)
		{
			return;
		}
		if (!menBy.TryGetValue(number, out var byOwner))
		{
			menBy[number] = byOwner = new();
		}
		byOwner[owner] = byOwner.GetValueOrDefault(owner) + lost;
	}

	/// <summary>
	/// The strength lost by engagement taken over and grown: each engagement the game's losses were added to summed again
	/// from its rows read before, then every row added since summed in - as read whole. Not where a unit's kind, which says
	/// whether its losses are an army's, has changed (<paramref name="kindsChanged"/>).
	/// </summary>
	private void GrowStrengthLost(CWikiRecord was, bool kindsChanged)
	{
		(Dictionary<int, Dictionary<string, long>>? menBy, HashSet<int>? open, int rows) = (was._strengthByEngagement, was._strengthOpen, was._strengthRows);
		(was._strengthByEngagement, was._strengthOpen) = (null, null);
		CPlaythroughTable units = T("battle_unit");
		if (menBy is null || open is null)
		{
			return;
		}
		if (kindsChanged || units.Count < rows)
		{
			RemadeIndexes.Add("strength lost");
			return;
		}
		int battleColumn = C(units, "battle");
		foreach (int n in open)
		{
			menBy.Remove(n);
			foreach (int row in units.Where(battleColumn, n))
			{
				if (row < rows)
				{
					AddStrengthLost(menBy, units, row, row + 1);
				}
			}
		}
		AddStrengthLost(menBy, units, rows, units.Count);
		_strengthOpen = AddOpenStrengthLost(menBy);
		(_strengthByEngagement, _strengthRows) = (menBy, units.Count);
		GrownIndexes.Add("strength lost");
	}

	/// <summary>
	/// The countries a country has fought, the most battles first: each an enemy in a war of theirs (<see cref="CountryWars"/>)
	/// with whom it stood in opposing camps of a battle, passed a province (<c>province_controller</c>) or raided convoys,
	/// and what passed between them (<see cref="CWikiEnemy"/>). A battle of coalitions counts for each enemy in it, the men
	/// lost in it with it.
	/// </summary>
	public List<CWikiEnemy> Enemies(string tag)
	{
		var enemies = new Dictionary<string, CWikiEnemy>();
		var atWar = new HashSet<string>();
		foreach ((int war, int _, long _, long _) in CountryWars(tag))
		{
			foreach (string other in SideSpans(war).Keys)
			{
				// An enemy while both were in it on opposite sides: a country that changed sides has fought both.
				if (other != tag && Opposed(war, tag, other))
				{
					atWar.Add(other);
				}
			}
		}
		CWikiEnemy Of(string other) => enemies.TryGetValue(other, out var e) ? e : enemies[other] = new CWikiEnemy { Country = other };
		foreach (int battle in AllBattles())
		{
			List<string> one = CampCountries(battle, 1), two = CampCountries(battle, 2);
			int camp = one.Contains(tag) ? 1 : two.Contains(tag) ? 2 : 0;
			if (camp == 0 || one.Contains(tag) && two.Contains(tag))
			{
				continue;
			}
			int victor = Victor(battle);
			long mine = EngagementsOf(battle).Sum(n => StrengthLostIn(n, tag));
			// One in both camps is no enemy of the battle, as CWikiRivals.In leaves it out.
			foreach (string other in (camp == 1 ? two : one).Where(o => !(one.Contains(o) && two.Contains(o))))
			{
				CWikiEnemy e = Of(other);
				e.Battles++;
				e.Won += victor != 0 && victor == camp ? 1 : 0;
				e.Lost += victor != 0 && victor != camp ? 1 : 0;
				e.StrengthLost += mine;
				e.EnemyStrengthLost += EngagementsOf(battle).Sum(n => StrengthLostIn(n, other));
			}
		}
		int code = Record.Texts.Find(tag);
		if (code != 0)
		{
			CPlaythroughTable control = T("province_controller"), raids = T("convoy_raid");
			foreach (int row in control.Where(C(control, "from"), code))
			{
				if (Text(control[row, C(control, "to")]) is var to && atWar.Contains(to))
				{
					Of(to).ProvincesLost++;
				}
			}
			foreach (int row in control.Where(C(control, "to"), code))
			{
				if (Text(control[row, C(control, "from")]) is var from && atWar.Contains(from))
				{
					Of(from).ProvincesTaken++;
				}
			}
			int Sunk(int row) => raids[row, C(raids, "escorts_before")] - raids[row, C(raids, "escorts_after")]
				+ raids[row, C(raids, "transports_before")] - raids[row, C(raids, "transports_after")];
			foreach (int row in raids.Where(C(raids, "raider"), code))
			{
				if (Text(raids[row, C(raids, "convoy")]) is var convoy && atWar.Contains(convoy))
				{
					Of(convoy).ConvoySunk += Sunk(row);
				}
			}
			foreach (int row in raids.Where(C(raids, "convoy"), code))
			{
				if (Text(raids[row, C(raids, "raider")]) is var raider && atWar.Contains(raider))
				{
					Of(raider).ConvoyLost += Sunk(row);
				}
			}
		}
		return enemies.Values.Where(e => e.Battles + e.ProvincesTaken + e.ProvincesLost + e.ConvoySunk + e.ConvoyLost > 0)
			.OrderByDescending(e => e.Battles).ThenByDescending(e => e.ProvincesTaken + e.ProvincesLost)
			.ThenByDescending(e => e.ConvoySunk + e.ConvoyLost).ThenBy(e => e.Country, StringComparer.Ordinal).ToList();
	}

	/// <summary>
	/// One figure against another as a page says it, to a tenth: "3.2 times what it lost", "about as much as it lost",
	/// "40% of what it lost" - or null where nothing was lost or inflicted, or one is more than twenty times the other.
	/// </summary>
	public string? Ratio(long inflicted, long lost)
	{
		if (lost <= 0 || inflicted <= 0)
		{
			return null;
		}
		double ratio = inflicted / (double)lost;
		// Past twenty to one either way the figure says only that one side lost next to nothing.
		if (ratio > 20 || ratio < 0.05)
		{
			return null;
		}
		var invariant = System.Globalization.CultureInfo.InvariantCulture;
		return ratio >= 1.05 ? Words.Text("WIKI_RATIO_TIMES", "$R$ times what it lost", ("R", ratio.ToString(ratio >= 10 ? "0" : "0.#", invariant)))
			: ratio > 0.95 ? Words.Text("WIKI_RATIO_EVEN", "about as much as it lost")
			: Words.Text("WIKI_RATIO_SHARE", "$R$ of what it lost", ("R", (ratio * 100).ToString("0", invariant) + "%"));
	}

	/// <summary>
	/// A battle's name before it is numbered, with the year or date that tells it from others of its form's name at its
	/// place ("Battle of Pinerolo (1942)"), and its number among the battles of that name - 1 the First - or 0 where it is
	/// not numbered.
	/// </summary>
	public (string Plain, int Number) Numbered(int engagementOrBattle)
	{
		Build();
		return _titles?.Of(BattleOf(engagementOrBattle)) is { } title ? (title.Named, title.Number) : (BattleName(engagementOrBattle), 0);
	}

	/// <summary>
	/// A unit's names before the one it has, oldest first: the name it was made with and each it was renamed to after,
	/// its present name aside.
	/// </summary>
	public List<string> FormerNames(int unit)
	{
		var names = new List<string>();
		CPlaythroughTable created = T("unit_created"), renamed = T("unit_renamed");
		int made = created.Where(C(created, "unit"), unit).FirstOrDefault(-1);
		if (made >= 0)
		{
			names.Add(Text(created[made, C(created, "name")]));
		}
		foreach (int row in renamed.Where(C(renamed, "unit"), unit))
		{
			names.Add(Text(renamed[row, C(renamed, "name")]));
		}
		string now = UnitName(unit);
		return names.Where(n => n.Length > 0 && n != now).Distinct().ToList();
	}

	/// <summary>The map, where whoever reads the Wiki gave one: what a page's small maps are drawn and framed from.</summary>
	public OpenHOI3.Content.Map.CMap? Map { get; set; }

	/// <summary>
	/// How many days a battle lasted, as its dates are given: from the day its first engagement began to the day its last
	/// ended, both counted - "1–9 September" is nine days, one fought within a day one. One not yet over - still fought, or
	/// in its lull - to today, as its dates "18 Nov 1941 – present" give it.
	/// </summary>
	public long BattleDays(int battle) => Days(Eng(battle).Start, BattleOver(battle) ? BattleEnd(battle) : Math.Max(Now, BattleEnd(battle)));

	/// <summary>
	/// How many days something lasted, as its dates are given: from the day of its first hour to the day of its last, both
	/// counted - "1–9 September" is nine days, within a day one. A battle's (<see cref="BattleDays"/>) and a pocket's.
	/// </summary>
	public static long Days(long from, long to) => DaysBetween(from, to) + 1;

	/// <summary>The days from one hour's day to another's, as a calendar counts them: from 1 to 9 September is eight.</summary>
	public static long DaysBetween(long from, long to) => to / CGameState.HoursPerDay - from / CGameState.HoursPerDay;

	/// <summary>The first hour of a day.</summary>
	public static long HourOf(CDate day) => (long)day.DayNumber * CGameState.HoursPerDay;

	/// <summary>An hour's month, counted from the year nought: a year's twelve months, then the next's.</summary>
	public static int MonthOf(long hour)
	{
		CDate d = DateOf(hour);
		return d.Year * 12 + d.Month - 1;
	}

	/// <summary>The first hour of a month counted as <see cref="MonthOf"/> counts it.</summary>
	public static long MonthStart(int month) => HourOf(new CDate(month / 12, month % 12 + 1, 1));

	/// <summary>
	/// A war's countries, each with its side - 1 the attackers', 2 the defenders' - and when it joined and left, -1 for
	/// neither told: as the record told them joining and leaving, and the game's own sides for one under way as the record
	/// began: when it first joined and last left. The spans it was in the war are <see cref="WarSpans"/>.
	/// </summary>
	public Dictionary<string, (int Side, long Joined, long Left)> WarMembers(int war)
	{
		CPlaythroughTable sides = T("war_side");
		var members = new Dictionary<string, (int Side, long Joined, long Left)>();
		foreach (int row in sides.Where(C(sides, "war"), war))
		{
			string tag = Text(sides[row, C(sides, "country")]);
			int side = sides[row, C(sides, "attacking")] == 1 ? 1 : 2;
			bool joined = sides[row, C(sides, "joined")] == 1;
			(int Side, long Joined, long Left) was = members.GetValueOrDefault(tag, (side, -1L, -1L));
			members[tag] = joined ? (side, was.Joined < 0 ? sides.Hours[row] : was.Joined, -1) : (was.Side, was.Joined, sides.Hours[row]);
		}
		if (war >= 1 && war <= State.Wars.Count)
		{
			foreach (var tag in WarSide(war, 1))
			{
				members.TryAdd(tag.Value, (1, -1, -1));
			}
			foreach (var tag in WarSide(war, 2))
			{
				members.TryAdd(tag.Value, (2, -1, -1));
			}
		}
		return members;
	}

	/// <summary>
	/// Whether a month's row of a country's units, written at an hour, is of a time it was in a war, in any of its spans
	/// (<see cref="WarSpans"/>): from the month before it joined - the row at the first of the month it joined in - to when
	/// it left. What a war's men under arms and its campaigns' men in the field count.
	/// </summary>
	public static bool InWarAt(IEnumerable<(long From, long To)> spans, long hour) =>
		spans.Any(s => hour >= s.From - 31 * CGameState.HoursPerDay && (s.To < 0 || hour <= s.To));

	private Dictionary<string, CPlaythroughTable>? _pocketTables;

	/// <summary>
	/// A pocket table as the record writes it now. An older save keeps a rising's pockets - the
	/// rebels' divisions, which hold no home to be cut out of (<c>playthrough.md</c>, section 2) - whose rows, in every
	/// pocket table, are left out, so that no page, list, count or search finds one; and divisions lost in a pocket's
	/// land that were not of its trapped side - an encircler's lost attacking into it - which <c>pocket_unit</c> is read
	/// without, by the record's own rule (<see cref="CPlaythroughPockets.OfTrappedSide"/>, at war as <see cref="AtWarAt"/>
	/// reads it). Made once for the record read.
	/// </summary>
	private CPlaythroughTable PocketTable(string name)
	{
		if (_pocketTables is null)
		{
			var pocketTables = new Dictionary<string, CPlaythroughTable>();
			CPlaythroughTable started = Whole("pocket_started");
			var risings = new HashSet<int>();
			var holders = new Dictionary<int, string>();
			for (int row = 0; row < started.Count; row++)
			{
				string tag = Text(started[row, C(started, "country")]);
				holders.TryAdd(started[row, C(started, "pocket")], tag);
				if (tag.Length > 0 && OpenHOI3.Sim.Revolts.CRebelFactions.IsRebels(new CCountryTag(tag)))
				{
					risings.Add(started[row, C(started, "pocket")]);
				}
			}
			foreach (CPlaythroughTable table in Tables.Where(t => t.Name.StartsWith("pocket_", StringComparison.Ordinal)))
			{
				int pocket = C(table, "pocket"), owner = table.Name == "pocket_unit" ? C(table, "owner") : -1;
				int lost = table.Name == "pocket_unit" ? C(table, "lost") : -1;
				// Asked at the hour the division was lost, which a row written later - one lost before the pocket had
				// lasted, told as it did - keeps in its lost column.
				long When(int row) => lost >= 0 && table[row, lost] > 0 ? table[row, lost] : table.Hours[row];
				bool Left(int row)
				{
					if (pocket < 0)
					{
						return false;
					}
					if (risings.Contains(table[row, pocket]))
					{
						return true;
					}
					return owner >= 0 && holders.TryGetValue(table[row, pocket], out string? holder) && holder.Length > 0
						&& Text(table[row, owner]) is { Length: > 0 } of
						&& !CPlaythroughPockets.OfTrappedSide(new CCountryTag(of), new CCountryTag(holder), other => AtWarAt(other.Value, holder, When(row)));
				}
				var left = Enumerable.Range(0, table.Count).Where(Left).ToHashSet();
				if (left.Count == 0)
				{
					continue;
				}
				var kept = new CPlaythroughTable(table.Name, string.Join(" ", table.Columns.Select((c, i) => (table.IsIndexed[i] ? "*" : "") + (table.IsText[i] ? "$" : "") + c)));
				var figures = new int[table.Columns.Length];
				for (int row = 0; row < table.Count; row++)
				{
					if (left.Contains(row))
					{
						continue;
					}
					for (int column = 0; column < figures.Length; column++)
					{
						figures[column] = table[row, column];
					}
					kept.Add(table.Hours[row], figures);
				}
				pocketTables[table.Name] = kept;
			}
			_pocketTables = pocketTables;
		}
		return _pocketTables.TryGetValue(name, out var only) ? only : Whole(name);
	}

	private readonly Dictionary<int, Dictionary<string, (int Side, List<(long From, long To)> Spans)>> _warSpans = new();

	/// <summary>
	/// The side of a war a country was on at an hour - 1 attacking, 2 defending - by the last time it joined before then,
	/// its side then kept after it left (<see cref="SideSpans"/>); before it first joined, the side it first joined; 0 for
	/// one never in it. A country that changed sides is on each in its turn.
	/// </summary>
	public int SideAt(int war, string tag, long hour)
	{
		if (!SideSpans(war).TryGetValue(tag, out var spans) || spans.Count == 0)
		{
			return 0;
		}
		int side = spans[0].Side;
		foreach ((long from, _, int on) in spans)
		{
			if (from <= hour)
			{
				side = on;
			}
		}
		return side;
	}

	/// <summary>
	/// The side of a war a country was on at an hour while it was in it - in a span of <see cref="SideSpans"/>, from the
	/// hour it joined to the hour it left, that one not in it - and 0 outside them. What a figure of an hour is credited
	/// by: a country that changed sides counts for each only while it was on it.
	/// </summary>
	public int SideIn(int war, string tag, long hour)
	{
		if (SideSpans(war).TryGetValue(tag, out var spans))
		{
			foreach ((long from, long to, int side) in spans)
			{
				if (from <= hour && (to < 0 || hour < to))
				{
					return side;
				}
			}
		}
		return 0;
	}

	/// <summary>Each country in a war at an hour (<see cref="SideIn"/>), with its side then.</summary>
	public Dictionary<string, int> WarSidesAt(int war, long hour)
	{
		var sides = new Dictionary<string, int>();
		foreach (string tag in SideSpans(war).Keys)
		{
			if (SideIn(war, tag, hour) is > 0 and int side)
			{
				sides[tag] = side;
			}
		}
		return sides;
	}

	/// <summary>The sides of a war a country was on, in the order it first joined each: one for most, both for one that changed sides.</summary>
	public List<int> SidesOf(int war, string tag) =>
		SideSpans(war).TryGetValue(tag, out var spans) ? spans.Select(s => s.Side).Distinct().ToList() : new List<int>();

	private readonly Dictionary<int, Dictionary<string, List<(long From, long To, int Side)>>> _sideSpans = new();

	/// <summary>
	/// A war's countries' spans in it, each with the side it was on - 1 the attackers', 2 the defenders' - from the hour it
	/// joined to the hour it left, -1 for either not told: as <see cref="WarSpans"/> has them, but each span keeping its own
	/// side, and a country told joining the other side while still in the war beginning a new span at that hour, its
	/// leaving of the side it was on told after that closing nothing more. A
	/// country that changed sides - one that surrendered and joined the war again on its enemies' side - is in a span on
	/// each; one of the game's own sides for a war under way as the record began is in one span, unbounded.
	/// </summary>
	public Dictionary<string, List<(long From, long To, int Side)>> SideSpans(int war)
	{
		if (_sideSpans.TryGetValue(war, out var known))
		{
			return known;
		}
		CPlaythroughTable sides = T("war_side");
		var members = new Dictionary<string, List<(long From, long To, int Side)>>();
		int country = C(sides, "country"), attacking = C(sides, "attacking"), joined = C(sides, "joined");
		foreach (int row in sides.Where(C(sides, "war"), war))
		{
			string tag = Text(sides[row, country]);
			int side = sides[row, attacking] == 1 ? 1 : 2;
			long hour = sides.Hours[row];
			if (!members.TryGetValue(tag, out var spans))
			{
				members[tag] = spans = new List<(long From, long To, int Side)>();
			}
			bool open = spans.Count > 0 && spans[^1].To < 0;
			if (sides[row, joined] == 1)
			{
				if (open && spans[^1].Side == side)
				{
					continue;
				}
				if (open)
				{
					spans[^1] = (spans[^1].From, hour, spans[^1].Side);
				}
				spans.Add((hour, -1, side));
			}
			else if (open)
			{
				// Leaving the side it is on closes its span. Leaving the other is the side it left by joining this one: the
				// hourly look tells the attackers before the defenders, so a country gone from the defenders to the attackers
				// within an hour, its leaving never told as it left, is told joining one and then leaving the other - which
				// closed nothing that the joining had not.
				if (spans[^1].Side == side)
				{
					spans[^1] = (spans[^1].From, hour, spans[^1].Side);
				}
			}
			else
			{
				spans.Add((-1, hour, side));
			}
		}
		if (war >= 1 && war <= State.Wars.Count)
		{
			foreach (var tag in WarSide(war, 1))
			{
				members.TryAdd(tag.Value, new List<(long From, long To, int Side)> { (-1, -1, 1) });
			}
			foreach (var tag in WarSide(war, 2))
			{
				members.TryAdd(tag.Value, new List<(long From, long To, int Side)> { (-1, -1, 2) });
			}
		}
		_sideSpans[war] = members;
		return members;
	}

	private readonly Dictionary<int, CWikiBelligerents> _belligerents = new();

	/// <summary>A war's sides as its pages list and name them, made once (<see cref="CWikiBelligerents.Of"/>).</summary>
	internal CWikiBelligerents Belligerents(int war, Func<CWikiBelligerents> make) =>
		_belligerents.TryGetValue(war, out var known) ? known : _belligerents[war] = make();

	/// <summary>Whether two countries were in a war on opposite sides at some hour together (<see cref="SideSpans"/>).</summary>
	public bool Opposed(int war, string one, string other)
	{
		var spans = SideSpans(war);
		if (!spans.TryGetValue(one, out var a) || !spans.TryGetValue(other, out var b))
		{
			return false;
		}
		foreach (var x in a)
		{
			foreach (var y in b)
			{
				long from = Math.Max(x.From, y.From), to = x.To < 0 ? y.To : y.To < 0 ? x.To : Math.Min(x.To, y.To);
				if (x.Side != y.Side && (to < 0 || to > from))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// The hour a war ended, as the record told it; -1 for one not ended. For one found over as the record began or went on
	/// (<see cref="WarEndUnseen"/>), the hour it was found so: no later than its end, never a day to print.
	/// </summary>
	public long WarEndHour(int war)
	{
		CPlaythroughTable ended = T("war_ended");
		int row = ended.Where(C(ended, "war"), war).FirstOrDefault(-1);
		return row < 0 ? -1 : ended.Hours[row];
	}

	/// <summary>
	/// Whether a row of <c>war_ended</c> is an end the record saw (<c>playthrough.md</c>, section 2): not one written as it
	/// found the war already over, whose hour is when it found it and not when it ended - no news of any day.
	/// </summary>
	public static bool EndSeen(CPlaythroughTable ended, int row) =>
		ended[row, C(ended, "how")] != (int)OpenHOI3.Sim.Playthrough.ESettlement.BeforeRecord;

	/// <summary>
	/// For a war the record found already over (<see cref="OpenHOI3.Sim.Playthrough.ESettlement.BeforeRecord"/>), the hour it
	/// found it so - the record's first where it was over before the record began, else a load's; -1 for a war it saw end,
	/// or going on.
	/// </summary>
	public long WarEndUnseen(int war)
	{
		CPlaythroughTable ended = T("war_ended");
		int row = ended.Where(C(ended, "war"), war).FirstOrDefault(-1);
		return row < 0 || EndSeen(ended, row) ? -1 : ended.Hours[row];
	}

	/// <summary>Whether a war was over before the record began: found so at the record's first hour, so that it holds nothing of it.</summary>
	public bool WarOverBeforeRecord(int war) => WarEndUnseen(war) is >= 0 and var found && found <= Began;

	/// <summary>
	/// The earlier wars that took battles between this war's countries (<c>playthrough.md</c>, section 2): a battle's war
	/// is the first, by number, its two sides are opposed in, so where two countries on opposite sides of this war were at
	/// the same hour on opposite sides of an earlier one not yet ended, their battles then went to that one. Those wars, in
	/// order; none where no earlier war overlapped this one so.
	/// </summary>
	public List<int> WarsTakingBattles(int war)
	{
		var found = new List<int>();
		if (war < 2 || war > State.Wars.Count)
		{
			return found;
		}
		var mine = SideSpans(war);
		long myEnd = WarEndHour(war);
		// The hours two spans share, -1 for an end not told; empty where it closes at or before it opens.
		static (long From, long To) Shared((long From, long To) a, (long From, long To) b) =>
			(Math.Max(a.From, b.From), a.To < 0 ? b.To : b.To < 0 ? a.To : Math.Min(a.To, b.To));
		static bool Empty((long From, long To) s) => s.To >= 0 && s.To <= s.From;
		for (int other = 1; other < war; other++)
		{
			var theirs = SideSpans(other);
			(long, long) otherWar = (-1, WarEndHour(other)), myWar = (-1, myEnd);
			var both = mine.Keys.Where(theirs.ContainsKey).ToList();
			bool Overlap()
			{
				for (int i = 0; i < both.Count; i++)
				{
					for (int j = i + 1; j < both.Count; j++)
					{
						foreach (var a1 in mine[both[i]])
						{
							foreach (var b1 in mine[both[j]])
							{
								var here = Shared(Shared((a1.From, a1.To), (b1.From, b1.To)), myWar);
								if (a1.Side == b1.Side || Empty(here))
								{
									continue;
								}
								foreach (var a2 in theirs[both[i]])
								{
									foreach (var b2 in theirs[both[j]])
									{
										if (a2.Side != b2.Side && !Empty(Shared(Shared(here, Shared((a2.From, a2.To), (b2.From, b2.To))), otherWar)))
										{
											return true;
										}
									}
								}
							}
						}
					}
				}
				return false;
			}
			if (Overlap())
			{
				found.Add(other);
			}
		}
		return found;
	}

	/// <summary>
	/// A war's countries, each with its side - 1 the attackers', 2 the defenders', the side it last joined - and every
	/// span it was in the war, from the hour it joined to the hour it left, -1 for either not told: as the record told
	/// them joining and leaving, a country that left and joined again in two spans, and the game's own sides for one under
	/// way as the record began. The war's own end is not a span's: a page bounds by it.
	/// </summary>
	public Dictionary<string, (int Side, List<(long From, long To)> Spans)> WarSpans(int war)
	{
		if (_warSpans.TryGetValue(war, out var known))
		{
			return known;
		}
		CPlaythroughTable sides = T("war_side");
		var members = new Dictionary<string, (int Side, List<(long From, long To)> Spans)>();
		foreach (int row in sides.Where(C(sides, "war"), war))
		{
			string tag = Text(sides[row, C(sides, "country")]);
			int side = sides[row, C(sides, "attacking")] == 1 ? 1 : 2;
			long hour = sides.Hours[row];
			if (!members.TryGetValue(tag, out var was))
			{
				was = (side, new List<(long From, long To)>());
			}
			bool open = was.Spans.Count > 0 && was.Spans[^1].To < 0;
			if (sides[row, C(sides, "joined")] == 1)
			{
				if (!open)
				{
					was.Spans.Add((hour, -1));
				}
				was.Side = side;
			}
			else if (open)
			{
				was.Spans[^1] = (was.Spans[^1].From, hour);
			}
			else
			{
				was.Spans.Add((-1, hour));
			}
			members[tag] = was;
		}
		if (war >= 1 && war <= State.Wars.Count)
		{
			foreach (var tag in WarSide(war, 1))
			{
				members.TryAdd(tag.Value, (1, new List<(long From, long To)> { (-1, -1) }));
			}
			foreach (var tag in WarSide(war, 2))
			{
				members.TryAdd(tag.Value, (2, new List<(long From, long To)> { (-1, -1) }));
			}
		}
		_warSpans[war] = members;
		return members;
	}

	/// <summary>
	/// Whether two countries were at war at an hour, as the record keeps its wars: on opposite sides of one neither had
	/// left by then and that had not ended - what the game's <c>CWarSides.Between</c> asks of the hour.
	/// </summary>
	public bool AtWarAt(string one, string other, long hour)
	{
		CPlaythroughTable ended = T("war_ended");
		// Its ends are not in it: a war ended, or a country gone from it, in an hour is no longer fought in that hour, as
		// the record asked the game when it wrote the row (CPlaythroughPockets.OfTrappedSide); each on the side it was on
		// then (SideIn), a country that changed sides an enemy of its former allies only from then.
		for (int war = 1; war <= State.Wars.Count; war++)
		{
			if (SideIn(war, one, hour) is not (> 0 and int a) || SideIn(war, other, hour) is not (> 0 and int b) || a == b)
			{
				continue;
			}
			int end = ended.Where(C(ended, "war"), war).FirstOrDefault(-1);
			if (end < 0 || ended.Hours[end] > hour)
			{
				return true;
			}
		}
		return false;
	}

	// ---- A unit's page: what it held, where it stood, what it sank, raided, took and commanded --------------------------

	private HashSet<int>? _held;

	/// <summary>
	/// Whether a unit ever held a brigade, ship or air group - made in it or moved into it. The AI makes units that hold
	/// nothing and removes them within the hour, hundreds of thousands over a long game, nameless; they are no unit a
	/// reader knows, and no list of units counts them.
	/// </summary>
	public bool HeldAny(int unit)
	{
		if (_held is null)
		{
			var held = new HashSet<int>();
			(_heldCreated, _heldMoved) = AddHeld(held, 0, 0);
			_held = held;
		}
		return _held.Contains(unit);
	}

	/// <summary>The rows of <c>brigade_created</c> and <c>brigade_moved</c> <see cref="_held"/> was read from.</summary>
	private int _heldCreated, _heldMoved;

	/// <summary>The units a brigade or ship was made in or moved to, from rows of each on; the rows read.</summary>
	private (int Created, int Moved) AddHeld(HashSet<int> held, int createdFrom, int movedFrom)
	{
		CPlaythroughTable created = T("brigade_created"), moved = T("brigade_moved");
		int unitColumn = C(created, "unit"), toColumn = C(moved, "to");
		for (int row = createdFrom; row < created.Count; row++)
		{
			held.Add(created[row, unitColumn]);
		}
		for (int row = movedFrom; row < moved.Count; row++)
		{
			held.Add(moved[row, toColumn]);
		}
		return (created.Count, moved.Count);
	}

	/// <summary>
	/// Whether a ship the record saw sunk was one of a convoy's, made for a raid as the convoy's escorts and transports and
	/// gone with it (<c>CConvoyRaid.MakeFleet</c>): no ship of any fleet, the record never told it made. A raid is told by
	/// its convoy's ships before and after (<c>convoy_raid</c>), not by these.
	/// </summary>
	public bool IsConvoyShip(int ship)
	{
		CPlaythroughTable created = T("brigade_created");
		return created.Where(C(created, "brigade"), ship).Count == 0;
	}

	/// <summary>
	/// The headquarters a unit is under now, or was when it went: the last the record told it moved under - none, where it
	/// was last detached - else the one it was made under; 0 for none.
	/// </summary>
	public int ParentOf(int unit)
	{
		CPlaythroughTable parents = T("unit_parent"), created = T("unit_created");
		int last = parents.Where(C(parents, "unit"), unit).LastOrDefault(-1);
		if (last >= 0)
		{
			return parents[last, C(parents, "to")];
		}
		int made = created.Where(C(created, "unit"), unit).FirstOrDefault(-1);
		return made >= 0 ? created[made, C(created, "parent")] : 0;
	}

	/// <summary>The unit a merged unit's brigades went to in the hour it went, or 0 - as the order of battle names it.</summary>
	public int MergedInto(int unit, long hour)
	{
		CPlaythroughTable moved = T("brigade_moved");
		return moved.Where(C(moved, "from"), unit, hour, hour + 2).Select(row => moved[row, C(moved, "to")]).FirstOrDefault(to => to != 0);
	}

	/// <summary>The unit a brigade, ship or group was in at an hour: the last it was told moved to by then, else the one it was made in; 0 for none.</summary>
	public int UnitOfBrigadeAt(int brigade, long hour)
	{
		CPlaythroughTable created = T("brigade_created"), moved = T("brigade_moved");
		int last = moved.Where(C(moved, "brigade"), brigade, 0, hour + 1).LastOrDefault(-1);
		return last >= 0 ? moved[last, C(moved, "to")]
			: created.Where(C(created, "brigade"), brigade).Select(row => created[row, C(created, "unit")]).FirstOrDefault();
	}

	/// <summary>
	/// Why a ship on the game's list of those gone (<c>ship_sunk</c>, a row of it) left the game, from what the record holds:
	/// <see cref="EUnitRemoval.Sunk"/> where it was sunk - a battle it lost strength in that hour, or a ship or group told
	/// sinking it, or its fleet gone the same hour with its last ship sunk; else the reason its fleet left the game that hour
	/// with it still aboard (<c>CCombatRetreat.RemoveFromGame</c> lists every ship still in a fleet it removes) - annexed,
	/// disbanded, its government in exile, no port left; else <see cref="EUnitRemoval.Unknown"/>, never "sunk": a ship taken
	/// out of a fleet that stays, by an event's <c>remove_brigade</c>, is on the list too.
	/// </summary>
	public EUnitRemoval ShipEnd(int row)
	{
		CPlaythroughTable sunk = T("ship_sunk");
		if (sunk[row, C(sunk, "battle")] != 0 || sunk[row, C(sunk, "by")] != 0)
		{
			return EUnitRemoval.Sunk;
		}
		long hour = sunk.Hours[row];
		int fleet = UnitOfBrigadeAt(sunk[row, C(sunk, "brigade")], hour);
		if (fleet == 0)
		{
			return EUnitRemoval.Unknown;
		}
		CPlaythroughTable removed = T("unit_removed");
		int gone = removed.Where(C(removed, "unit"), fleet, hour, hour + 1).LastOrDefault(-1);
		return gone < 0 ? EUnitRemoval.Unknown : (EUnitRemoval)removed[gone, C(removed, "reason")];
	}

	/// <summary>A ship's row on the list of those gone (<c>ship_sunk</c>), or -1 for one still in service.</summary>
	public int ShipGoneRow(int ship)
	{
		CPlaythroughTable sunk = T("ship_sunk");
		return sunk.Where(C(sunk, "brigade"), ship).FirstOrDefault(-1);
	}

	/// <summary>Whether a ship was sunk - not merely gone from the game with its fleet or by an event (<see cref="ShipEnd"/>).</summary>
	public bool WasSunk(int ship) => ShipGoneRow(ship) is int row and >= 0 && ShipEnd(row) == EUnitRemoval.Sunk;

	/// <summary>
	/// Whether a brigade the record told made is a ship: made in a fleet, or of a naval type the game knows. A land
	/// brigade's or an air group's id is no ship's, though the game numbers them all alike.
	/// </summary>
	public bool IsShip(int brigade)
	{
		CPlaythroughTable created = T("brigade_created");
		int made = created.Where(C(created, "brigade"), brigade).FirstOrDefault(-1);
		if (made < 0)
		{
			return false;
		}
		return UnitKind(created[made, C(created, "unit")]) == EUnitKind.Navy
			|| State.SubUnitTypes.TryGetValue(Text(created[made, C(created, "type")]), out CSubUnitType? type) && type.Branch == EUnitBranch.Naval;
	}

	/// <summary>
	/// A cause of loss in words for a unit of a kind: as <see cref="CausePhrase"/>, but for an air wing what the game counts
	/// as lost to air attack is what it lost on the air attacks it flew - nothing bombs a wing.
	/// </summary>
	public string UnitCausePhrase(ELossCause cause, EUnitKind kind) => cause == ELossCause.Bombing && kind == EUnitKind.Air
		? Words.Text("WIKI_CAUSE_BOMBING_AIR", "on its air attacks")
		: CausePhrase(cause);

	private Dictionary<int, CUnit>? _live;

	/// <summary>A unit of the game's now, by its id, or null for one gone or never seen.</summary>
	public CUnit? LiveUnit(int unit)
	{
		// As of a past day the game's units are not read: what a unit held is the record's then.
		if (Past)
		{
			return null;
		}
		if (_live is null)
		{
			var live = new Dictionary<int, CUnit>();
			foreach (CCountry country in State.Countries)
			{
				foreach (CUnit u in country.AllUnits())
				{
					live.TryAdd(u.Id, u);
				}
				foreach (CUnit u in country.LentUnits)
				{
					live.TryAdd(u.Id, u);
				}
			}
			_live = live;
		}
		return _live.GetValueOrDefault(unit);
	}

	/// <summary>
	/// The brigades, ships or groups a unit holds now - the game's, in its order - or, for one gone, those the record last
	/// told in it and never moved out, in the order they came: what its counter and its make-up are drawn from.
	/// </summary>
	public List<int> Holding(int unit)
	{
		if (LiveUnit(unit) is { } live)
		{
			return live.SubUnits.Select(s => s.Id).ToList();
		}
		CPlaythroughTable created = T("brigade_created"), moved = T("brigade_moved");
		var held = new List<int>();
		foreach (int brigade in BrigadesOf(unit))
		{
			int last = moved.Where(C(moved, "brigade"), brigade).LastOrDefault(-1);
			int at = last >= 0 ? moved[last, C(moved, "to")] : created.Where(C(created, "brigade"), brigade).Select(row => created[row, C(created, "unit")]).FirstOrDefault();
			if (at == unit)
			{
				held.Add(brigade);
			}
		}
		return held;
	}

	/// <summary>
	/// The type a unit's counter shows now: the map's (<c>CCounterText.TypeKey</c>), its first brigade's, ship's or wing's
	/// as the game holds it; for a unit gone, the first the record last told in it; else its first brigade ever.
	/// </summary>
	public string CounterTypeNow(int unit)
	{
		if (LiveUnit(unit) is { } live)
		{
			return live.SubUnits.Count > 0 ? live.SubUnits[0].Type.Key : "";
		}
		return Holding(unit) is { Count: > 0 } held && Brigade(held[0]).Type is { Length: > 0 } type ? type : CounterType(unit);
	}

	private Dictionary<int, List<(long Hour, int Province, string From)>>? _taken;

	/// <summary>
	/// The units whose provinces taken may have changed as they grew (<see cref="GrowTaken"/>) - every unit that moved in
	/// the hours read again - and whether they grew, while a record is grown.
	/// </summary>
	private readonly HashSet<int> _takenChanged = new();
	private bool _takenGrown;

	/// <summary>The rows of <c>province_controller</c> and <c>unit_created</c> <see cref="_taken"/> was read from.</summary>
	private int _takenRows, _takenCreated;

	/// <summary>
	/// The provinces divisions took from a row of <c>province_controller</c> on: each change of hands to the country of a
	/// division that moved into the province that hour, its country then its last handing before the hour, else its making's.
	/// </summary>
	private void AddTaken(Dictionary<int, List<(long Hour, int Province, string From)>> takenBy, int from)
	{
		CPlaythroughTable control = T("province_controller"), moved = T("unit_moved"), created = T("unit_created"), owners = T("unit_owner");
		int movedUnit = C(moved, "unit"), movedProvince = C(moved, "province");
		for (int row = from; row < control.Count; row++)
		{
			long hour = control.Hours[row];
			int province = control[row, C(control, "province")];
			int to = control[row, C(control, "to")];
			(int first, int end) = moved.Between(hour, hour + 1);
			for (int m = first; m < end; m++)
			{
				int mover = moved[m, movedUnit];
				if (moved[m, movedProvince] != province || !IsDivision(mover))
				{
					continue;
				}
				// Its country then: the last it passed to before the hour, else the one it was made under.
				int handed = owners.Where(C(owners, "unit"), mover, 0, hour + 1).LastOrDefault(-1);
				int owner = handed >= 0 ? owners[handed, C(owners, "to")]
					: created.Where(C(created, "unit"), mover).Select(c => created[c, C(created, "owner")]).FirstOrDefault();
				if (owner == to)
				{
					if (!takenBy.TryGetValue(mover, out var list))
					{
						takenBy[mover] = list = new();
					}
					list.Add((hour, province, Text(control[row, C(control, "from")])));
				}
			}
		}
	}

	/// <summary>
	/// The provinces taken grown: the changes of hands of the last hour read and every one since read again - a move or a
	/// handing of that hour may have been told after - those of the hours before kept. Read whole where a unit told made
	/// since was made before, which may make it a division.
	/// </summary>
	private void GrowTaken(CWikiRecord was)
	{
		var takenBy = was._taken;
		was._taken = null;
		CPlaythroughTable control = T("province_controller"), created = T("unit_created"), moved = T("unit_moved");
		if (takenBy is null)
		{
			return;
		}
		int createdUnit = C(created, "unit");
		bool again = control.Count < was._takenRows || created.Count < was._takenCreated;
		for (int row = was._takenCreated; row < created.Count && !again; row++)
		{
			again = created.Where(createdUnit, created[row, createdUnit]).FirstOrDefault(row) != row;
		}
		if (again)
		{
			RemadeIndexes.Add("provinces taken");
			return;
		}
		int from = was._takenRows;
		if (from > 0)
		{
			long last = control.Hours[from - 1];
			from = control.FirstAtOrAfter(last);
			(int first, int end) = moved.Between(last, long.MaxValue);
			for (int m = first; m < end; m++)
			{
				int unit = moved[m, C(moved, "unit")];
				_takenChanged.Add(unit);
				if (takenBy.TryGetValue(unit, out var list))
				{
					list.RemoveAll(t => t.Hour >= last);
				}
			}
		}
		AddTaken(takenBy, from);
		(_taken, _takenRows, _takenCreated) = (takenBy, control.Count, created.Count);
		_takenGrown = true;
		GrownIndexes.Add("provinces taken");
	}

	/// <summary>
	/// The provinces a division took: those whose control passed to its country in the hour it moved in
	/// (<c>province_controller</c> beside <c>unit_moved</c>, both told in that hour), each with the hour, the province and
	/// whom it was taken from; every division of the country moving in then is told as taking it. A province that passed
	/// with nobody moving in - a peace, a rising, a country gone - is no division's.
	/// </summary>
	public List<(long Hour, int Province, string From)> ProvincesTaken(int unit)
	{
		if (_taken is null)
		{
			// Filled, then kept: a read that throws half way leaves no half-made cache behind.
			var takenBy = new Dictionary<int, List<(long Hour, int Province, string From)>>();
			CPlaythroughTable control = T("province_controller");
			AddTaken(takenBy, 0);
			(_taken, _takenRows, _takenCreated) = (takenBy, control.Count, T("unit_created").Count);
		}
		return _taken.TryGetValue(unit, out var taken) ? taken : new();
	}

	private Dictionary<(long Hour, int Country, int Theatre), int>? _theatreHeadquarters;
	private Dictionary<(long Hour, int Country, int Theatre, int Front), int>? _frontEnemies;

	/// <summary>
	/// The headquarters of a country's theatre in a month, as <c>theatre_month</c> told it at the hour of the month's rows;
	/// 0 where the record told none - a theatre the country holds no command in. The country is the record's text number.
	/// </summary>
	public int TheatreHeadquarters(long hour, int country, int theatre)
	{
		if (_theatreHeadquarters is null)
		{
			var headquarters = new Dictionary<(long Hour, int Country, int Theatre), int>();
			CPlaythroughTable months = T("theatre_month");
			for (int row = 0; row < months.Count; row++)
			{
				headquarters[(months.Hours[row], months[row, C(months, "country")], months[row, C(months, "theatre")])] = months[row, C(months, "headquarters")];
			}
			_theatreHeadquarters = headquarters;
		}
		return _theatreHeadquarters.GetValueOrDefault((hour, country, theatre));
	}

	/// <summary>
	/// The enemy a front of a country's theatre faced in a month (<c>front_month</c>), the record's text number: a front
	/// facing an enemy (<c>hot</c>) - one along a neighbour at peace is no front against it; 0 for none.
	/// </summary>
	public int FrontEnemy(long hour, int country, int theatre, int front)
	{
		if (_frontEnemies is null)
		{
			var enemies = new Dictionary<(long Hour, int Country, int Theatre, int Front), int>();
			CPlaythroughTable months = T("front_month");
			for (int row = 0; row < months.Count; row++)
			{
				if (months[row, C(months, "hot")] != 0)
				{
					enemies[(months.Hours[row], months[row, C(months, "country")], months[row, C(months, "theatre")], months[row, C(months, "front")])] = months[row, C(months, "enemy")];
				}
			}
			_frontEnemies = enemies;
		}
		return _frontEnemies.GetValueOrDefault((hour, country, theatre, front));
	}

	private Dictionary<int, List<int>>? _commandRows;
	private Dictionary<int, SortedDictionary<long, long>>? _commandStrength;

	/// <summary>
	/// The <c>battle_unit</c> rows of the divisions under a headquarters - under it or under one under it, at any depth -
	/// in the hour each was written, which is when the division left its engagement or the engagement ended.
	/// </summary>
	public List<int> CommandRows(int headquarters)
	{
		Command();
		return _commandRows!.TryGetValue(headquarters, out var rows) ? rows : new();
	}

	/// <summary>
	/// The strength of the divisions under a headquarters at any depth on the first of each month, in thousandths, by the
	/// hour of the record's month rows (<c>unit_month</c>).
	/// </summary>
	public SortedDictionary<long, long> CommandStrength(int headquarters)
	{
		Command();
		return _commandStrength!.TryGetValue(headquarters, out var months) ? months : new();
	}

	/// <summary>
	/// One pass over the record in the order of its hours: each unit's headquarters as it was told made and moved, and at
	/// each division's battle row and month row, every headquarters above it then.
	/// </summary>
	private void Command()
	{
		if (_commandRows is not null)
		{
			return;
		}
		// Filled, then kept: a read that throws half way leaves no half-made cache behind.
		var commandRows = new Dictionary<int, List<int>>();
		var commandStrength = new Dictionary<int, SortedDictionary<long, long>>();
		CPlaythroughTable created = T("unit_created"), parents = T("unit_parent"), units = T("battle_unit"), months = T("unit_month");
		int madeUnit = C(created, "unit"), madeParent = C(created, "parent"), movedUnit = C(parents, "unit"), movedTo = C(parents, "to");
		int rowUnit = C(units, "unit"), monthUnit = C(months, "unit"), monthStrength = C(months, "strength");
		var parent = new Dictionary<int, int>();
		int c = 0, p = 0, u = 0, m = 0;
		void Told(long hour)
		{
			for (; c < created.Count && created.Hours[c] <= hour; c++)
			{
				int unit = created[c, madeUnit];
				if (created[c, madeParent] is int up and not 0 && HeldAny(unit))
				{
					parent[unit] = up;
				}
			}
			for (; p < parents.Count && parents.Hours[p] <= hour; p++)
			{
				parent[parents[p, movedUnit]] = parents[p, movedTo];
			}
		}
		IEnumerable<int> Above(int unit)
		{
			for (int depth = 0; depth < 8 && parent.TryGetValue(unit, out int up) && up != 0; depth++)
			{
				yield return up;
				unit = up;
			}
		}
		while (u < units.Count || m < months.Count)
		{
			bool battle = m >= months.Count || (u < units.Count && units.Hours[u] <= months.Hours[m]);
			long hour = battle ? units.Hours[u] : months.Hours[m];
			Told(hour);
			if (battle)
			{
				int unit = units[u, rowUnit];
				if (IsDivision(unit))
				{
					foreach (int hq in Above(unit))
					{
						if (!commandRows.TryGetValue(hq, out var rows))
						{
							commandRows[hq] = rows = new();
						}
						rows.Add(u);
					}
				}
				u++;
			}
			else
			{
				int unit = months[m, monthUnit];
				if (IsDivision(unit))
				{
					foreach (int hq in Above(unit))
					{
						if (!commandStrength.TryGetValue(hq, out var series))
						{
							commandStrength[hq] = series = new();
						}
						series[hour] = series.GetValueOrDefault(hour) + months[m, monthStrength];
					}
				}
				m++;
			}
		}
		_commandStrength = commandStrength;
		_commandRows = commandRows;
	}

	// ---- Events, a page each ----------------------------------------------------------------------------------------

	private Dictionary<int, List<CWikiEventFiring>>? _firings;

	/// <summary>
	/// Every event the record saw fire, by its id, each firing with its answer (<see cref="CWikiEventFiring"/>), in the order
	/// they fired; made once for the record. An answer is the first of its country's to that event that no earlier firing
	/// took: a firing waits for its answer as the game queues them, so that an event fired again while a person's window
	/// was open - which opens no second window and is answered once - leaves the later firing unanswered, and the AI's
	/// answers, one to each firing, go each to its own. An answer of a firing before the record began is no firing's.
	/// </summary>
	public IReadOnlyDictionary<int, List<CWikiEventFiring>> EventFirings()
	{
		if (_firings is not null)
		{
			return _firings;
		}
		var firings = new Dictionary<int, List<CWikiEventFiring>>();
		if (Record.TableNamed("event") is null || Whole("event") is not { } events)
		{
			return _firings = firings;
		}
		CPlaythroughTable? answers = Record.TableNamed("event_answer") is null ? null : Whole("event_answer");
		int eventId = C(events, "event"), eventCountry = C(events, "country"), eventProvince = C(events, "province");
		int answerId = answers is null ? 0 : C(answers, "event"), answerCountry = answers is null ? 0 : C(answers, "country");
		int answerOption = answers is null ? 0 : C(answers, "option"), answerBy = answers is null ? -1 : answers.ColumnOf("by");
		// The firings waiting for their answers, by country and event, as places in their event's list.
		var waiting = new Dictionary<(int Country, int Event), Queue<int>>();
		int a = 0, answerCount = answers?.Count ?? 0;
		void Answer(int row)
		{
			var key = (answers![row, answerCountry], answers[row, answerId]);
			if (waiting.TryGetValue(key, out var queue) && queue.Count > 0)
			{
				List<CWikiEventFiring> list = firings[key.Item2];
				int at = queue.Dequeue();
				EEventAnswerer by = answerBy >= 0 ? (EEventAnswerer)answers[row, answerBy] : EEventAnswerer.Unknown;
				list[at] = list[at] with { Option = answers[row, answerOption], Answered = answers.Hours[row], By = by };
			}
		}
		for (int row = 0; row < events.Count; row++)
		{
			// The answers before this firing's hour first; one of the same hour after it, its own or an earlier one's.
			while (a < answerCount && answers!.Hours[a] < events.Hours[row])
			{
				Answer(a++);
			}
			int id = events[row, eventId];
			if (!firings.TryGetValue(id, out var list))
			{
				firings[id] = list = new List<CWikiEventFiring>();
			}
			int code = events[row, eventCountry];
			list.Add(new CWikiEventFiring(events.Hours[row], Text(code), events[row, eventProvince], -1, -1, EEventAnswerer.Unknown));
			var key = (code, id);
			if (!waiting.TryGetValue(key, out var queue))
			{
				waiting[key] = queue = new Queue<int>();
			}
			queue.Enqueue(list.Count - 1);
		}
		while (a < answerCount)
		{
			Answer(a++);
		}
		return _firings = firings;
	}

	/// <summary>The event the game declares by an id, its first of the id; null for none.</summary>
	public OpenHOI3.Sim.Script.CEvent? EventOf(int id)
	{
		_eventsById ??= State.Events.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());
		return _eventsById.TryGetValue(id, out var e) ? e : null;
	}

	/// <summary>Whether a name is words to show: localised, or written out in words in the file rather than a key such as <c>EVTNAME990000</c>.</summary>
	public bool IsWorded(string name) => Worded(name);

	// ---- Decisions, a page each -------------------------------------------------------------------------------------

	private Dictionary<string, List<CWikiDecisionTaking>>? _takings;

	private Dictionary<string, OpenHOI3.Sim.Script.CDecision>? _decisionsByName;

	/// <summary>
	/// Every decision the record saw taken (<c>decision</c>), by its name, each taking in the order they came, with who took
	/// it where the record kept that; made once for the record.
	/// </summary>
	public IReadOnlyDictionary<string, List<CWikiDecisionTaking>> DecisionTakings()
	{
		if (_takings is not null)
		{
			return _takings;
		}
		var takings = new Dictionary<string, List<CWikiDecisionTaking>>(StringComparer.Ordinal);
		CPlaythroughTable table = T("decision");
		int country = C(table, "country"), decision = C(table, "decision"), by = table.ColumnOf("by");
		for (int row = 0; row < table.Count; row++)
		{
			string name = Text(table[row, decision]);
			if (!takings.TryGetValue(name, out var list))
			{
				takings[name] = list = new List<CWikiDecisionTaking>();
			}
			list.Add(new CWikiDecisionTaking(table.Hours[row], Text(table[row, country]), by >= 0 ? (EDecisionTaker)table[row, by] : EDecisionTaker.Unknown));
		}
		return _takings = takings;
	}

	/// <summary>The decision the game declares by a name, the first of the name; null for none.</summary>
	public OpenHOI3.Sim.Script.CDecision? DecisionOf(string name)
	{
		_decisionsByName ??= State.Decisions.GroupBy(d => d.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
		return _decisionsByName.TryGetValue(name, out var d) ? d : null;
	}

	private CWikiFallen? _fallen;

	/// <summary>Every division, air wing and ship the playthrough lost, as the memorial tells them: read on first use, kept with the record.</summary>
	public CWikiFallen Fallen => _fallen ??= new CWikiFallen(this);

	private Maps.CWikiMapExtent? _extent;

	/// <summary>How many land provinces each country held over the record (<see cref="Maps.CWikiMapExtent"/>): made on first use, kept with the record.</summary>
	public Maps.CWikiMapExtent Extent => _extent ??= Maps.CWikiMapExtent.Of(this);

	private Maps.CWikiMapExtent? _owned;

	/// <summary>How many land provinces each country owned over the record (<see cref="Maps.CWikiMapExtent.OwnedOf"/>): made on first use, kept with the record.</summary>
	public Maps.CWikiMapExtent OwnedExtent => _owned ??= Maps.CWikiMapExtent.OwnedOf(this);
	private CWikiRecordBook? _book;
	private long _bookNow;

	/// <summary>
	/// The record book: careers year by year, streaks, rivals and the year's leaders, made on first use
	/// (<see cref="CWikiRecordBook"/>) - and again when the hour has moved since, as each of its bouts holds whether its
	/// battle was over then.
	/// </summary>
	public CWikiRecordBook Book
	{
		get
		{
			if (_book is null || _bookNow != Now)
			{
				// The hour moved with no row added: the bouts of the battles not settled then made again, the rest kept.
				_book = (_book is { } was && was.R == this ? was.Grown(this, new HashSet<int>(), _bookNow) : null) ?? new CWikiRecordBook(this);
				_bookNow = Now;
			}
			return _book;
		}
	}

	private Stories.CWikiStories? _stories;

	/// <summary>The stories sifted from the record (section 4b), on first asking, and kept with it - made again as the record is read again.</summary>
	public Stories.CWikiStories Stories => _stories ??= new Stories.CWikiStories(this);

	/// <summary>
	/// What draws the stories a page shows by chance - the main page's "Did you know" - a generator of the window's, never
	/// the game's: null draws none by chance, the first of each pattern shown.
	/// </summary>
	public Random? Rotation { get; set; }

	/// <summary>How many sideshows <see cref="Campaigns"/> left out of each war it has made the campaigns of.</summary>
	private Dictionary<int, int> _smallerCampaigns = new();

	private int[]? _movedToStart, _movedToRows;
	private int _movedToCount;

	/// <summary>
	/// The rows of <c>unit_moved</c> that moved a unit to a province, in order: what <c>Where</c> on its province column
	/// gives, which the table keeps no index of - read once for a reading of the record, as a province's page asks it.
	/// </summary>
	public ArraySegment<int> MovedTo(int province)
	{
		CPlaythroughTable moved = T("unit_moved");
		if (_movedToStart is null || _movedToRows is null || _movedToCount != moved.Count)
		{
			// Counted, then placed: each province's rows side by side in one array, in the table's order.
			int column = C(moved, "province");
			int most = 0;
			for (int row = 0; row < moved.Count; row++)
			{
				most = Math.Max(most, moved[row, column]);
			}
			var start = new int[most + 2];
			for (int row = 0; row < moved.Count; row++)
			{
				if (moved[row, column] >= 0)
				{
					start[moved[row, column] + 1]++;
				}
			}
			for (int p = 1; p < start.Length; p++)
			{
				start[p] += start[p - 1];
			}
			var rows = new int[start[^1]];
			var next = (int[])start.Clone();
			for (int row = 0; row < moved.Count; row++)
			{
				if (moved[row, column] >= 0)
				{
					rows[next[moved[row, column]]++] = row;
				}
			}
			(_movedToStart, _movedToRows, _movedToCount) = (start, rows, moved.Count);
		}
		return province >= 0 && province + 1 < _movedToStart.Length
			? new ArraySegment<int>(_movedToRows, _movedToStart[province], _movedToStart[province + 1] - _movedToStart[province])
			: ArraySegment<int>.Empty;
	}

	// ---- Grown with the record (docs/mechanics/wiki.md, section 5, The indexes grown with the record) -----------------

	/// <summary>
	/// The indexes a record read before this one made, taken over from it and grown with the rows added since, where what
	/// they then hold is what they would hold made whole from the record as it stands; every other index is made again as a
	/// page asks for it, as for any record read. The record before gives them up, holding none after. Only of the same game
	/// as it stands - never as of a past day - and only while nothing else reads either record.
	/// </summary>
	internal void GrowFrom(CWikiRecord was)
	{
		if (Past || was.Past || !ReferenceEquals(was.State, State) || !ReferenceEquals(was.Record, Record))
		{
			return;
		}
		GrowControl(was);
		bool kindsChanged = KindsChanged(was);
		GrowUnits(was);
		GrowBrigades(was);
		GrowDivisionKm(was);
		GrowTaken(was);
		GrowBattles(was);
		GrowStrengthLost(was, kindsChanged);
		GrowCampaigns(was);
		GrowBook(was, kindsChanged);
		GrowStories(was, kindsChanged);
		(_battlesTouched, _placedAgain, _warsTouched, _battlesBefore, _renamed) = (null, null, null, null, null);
	}

	/// <summary>The battles whose titles changed as the titles grew, while a record is grown; null where they were named whole.</summary>
	private HashSet<int>? _renamed;

	/// <summary>The wars of the engagements <see cref="GrowBattles"/> touched, as read before and now, while a record is grown.</summary>
	private HashSet<int>? _warsTouched;

	/// <summary>What the battles grown were read from before (<see cref="GrowBattles"/>), while a record is grown.</summary>
	private CWikiBattleGrowth? _battlesBefore;

	/// <summary>
	/// The campaigns of each war settled taken over, each bound to this record: a war that ended a year and the reach of a
	/// landing before the battles were read, none of whose engagements were touched since, with no row of its sides or its
	/// convoys' raids told since, the capitals and the provinces' cores and worth as they were - what its campaigns'
	/// grouping and names read. Every other war's campaigns are made again as a page asks for them.
	/// </summary>
	private void GrowCampaigns(CWikiRecord was)
	{
		var campaigns = was._campaigns;
		var atSea = was._campaignsAtSea;
		var index = was._campaignIndex;
		(var smaller, var smallerAtSea) = (was._smallerCampaigns, was._smallerCampaignsAtSea);
		(long capitals, long provinces) = (was._campaignsCapitals, was._campaignsProvinces);
		was.ForgetCampaigns();
		if (_warsTouched is not { } touched || _battlesBefore is not { } before || campaigns.Count == 0 || capitals != CapitalsFigure()
			|| provinces != CWikiBattleTitles.ProvincesFigure(this))
		{
			return;
		}
		long hour = before.Hour;
		CPlaythroughTable sides = T("war_side"), raids = T("convoy_raid");
		var told = new HashSet<int>();
		for (int row = before.Sides; row < sides.Count; row++)
		{
			told.Add(sides[row, C(sides, "war")]);
		}
		for (int row = before.Raids; row < raids.Count; row++)
		{
			told.Add(raids[row, C(raids, "war")]);
		}
		int kept = 0;
		foreach (int war in campaigns.Keys)
		{
			long end = WarEndHour(war);
			if (end < 0 || end + CWikiCampaignGrouping.YearHours + CWikiSeaCampaignGrouping.LandingBeforeHours >= hour || touched.Contains(war) || told.Contains(war))
			{
				continue;
			}
			var bound = new Dictionary<CWikiCampaign, CWikiCampaign>();
			CWikiCampaign Bind(CWikiCampaign c) => bound.TryGetValue(c, out var b) ? b : bound[c] = Bound(c);
			// Its leaders worked out by this record from its battles alone: a campaign of the record before, held by the
			// closure, would hold that record and every one before it.
			CWikiCampaign Bound(CWikiCampaign c)
			{
				List<int> battles = c.Battles;
				return new CWikiCampaign
				{
					Id = c.Id, War = c.War, Leaders = () => SideLeaders(war, battles), Engagements = c.Engagements, Name = c.Name, Display = c.Display,
					Land = c.Land, Continent = c.Continent, Invaded = c.Invaded, Surrendered = c.Surrendered, Battles = c.Battles, AtSea = c.AtSea,
					SeaBattles = c.SeaBattles, Raids = c.Raids, Sea = c.Sea,
				};
			}
			_campaigns[war] = campaigns[war].Select(Bind).ToList();
			_campaignsAtSea[war] = atSea[war].Select(Bind).ToList();
			var (byBattle, byId, unlisted) = index[war];
			_campaignIndex[war] = (byBattle.ToDictionary(p => p.Key, p => Bind(p.Value)), byId.ToDictionary(p => p.Key, p => Bind(p.Value)), unlisted);
			_smallerCampaigns[war] = smaller[war];
			_smallerCampaignsAtSea[war] = smallerAtSea[war];
			kept++;
		}
		(_campaignsCapitals, _campaignsProvinces) = (capitals, provinces);
		GrownIndexes.Add($"campaigns ({kept} of {campaigns.Count} wars kept)");
	}

	/// <summary>A figure of every country's capital as it stands, which a campaign's name reads (<see cref="CWikiCampaignName"/>).</summary>
	private long CapitalsFigure()
	{
		long figure = State.Countries.Count;
		foreach (var country in State.Countries)
		{
			figure = figure * 31 + country.Capital;
		}
		return figure;
	}

	/// <summary>The campaigns let go, each war's made again as a page asks.</summary>
	private void ForgetCampaigns()
	{
		(_campaigns, _campaignsAtSea, _campaignIndex) = (new(), new(), new());
		(_smallerCampaigns, _smallerCampaignsAtSea) = (new(), new());
	}

	/// <summary>The capitals and the provinces' cores and worth as the first campaigns were made (<see cref="GrowCampaigns"/>).</summary>
	private long _campaignsCapitals, _campaignsProvinces;

	/// <summary>The engagements <see cref="GrowBattles"/> placed again, while a record is grown.</summary>
	private HashSet<int>? _placedAgain;

	/// <summary>
	/// The stories: what their patterns share grown where the battles grew and no unit's kind changed
	/// (<see cref="Stories.CWikiStories.Grown"/>), every pattern sifted again as it is asked for.
	/// </summary>
	private void GrowStories(CWikiRecord was, bool kindsChanged)
	{
		Stories.CWikiStories? stories = was._stories;
		was._stories = null;
		if (stories is null || _battlesTouched is not { } touched || _placedAgain is not { } placed || kindsChanged)
		{
			return;
		}
		_stories = stories.Grown(this, touched, placed, _book is { Again: not null } book ? book.Kept : null, _book?.Again,
			_takenGrown ? _takenChanged : null, _renamed);
		GrownIndexes.Add("stories' facts");
	}

	/// <summary>The battles <see cref="GrowBattles"/> placed again, began or added units' rows to, while a record is grown.</summary>
	private HashSet<int>? _battlesTouched;

	/// <summary>
	/// Whether a unit told made since had rows of battle before - its kind, which was a division's for want of its making,
	/// says otherwise now, and what its losses counted for with it.
	/// </summary>
	private bool KindsChanged(CWikiRecord was)
	{
		CPlaythroughTable created = T("unit_created"), fought = T("battle_unit");
		if (was._battleGrowth is not { } g || created.Count < g.Created)
		{
			return true;
		}
		// A unit's rows counted before with the kind it had then: those read as the battles were, or as the strength was.
		int from = g.Created, fromFought = Math.Max(g.Units, was._strengthByEngagement is not null ? was._strengthRows : 0);
		int unitColumn = C(created, "unit"), foughtUnit = C(fought, "unit");
		for (int row = from; row < created.Count; row++)
		{
			int unit = created[row, unitColumn];
			if (created.Where(unitColumn, unit).FirstOrDefault(row) == row && fought.Where(foughtUnit, unit).FirstOrDefault(int.MaxValue) < fromFought)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// The record book taken over and grown (<see cref="CWikiRecordBook.Grown"/>): only where the battles grew, and no unit's
	/// kind changed; else it is made again as it is asked for.
	/// </summary>
	private void GrowBook(CWikiRecord was, bool kindsChanged)
	{
		CWikiRecordBook? book = was._book;
		long hour = was._bookNow;
		was._book = null;
		if (book is null)
		{
			return;
		}
		long placedFrom = _battlesBefore is { } before && before.OpenFrom < T("battle_started").Count ? T("battle_started").Hours[before.OpenFrom] : long.MaxValue;
		if (_battlesTouched is not { } touched || kindsChanged || book.Grown(this, touched, hour, placedFrom) is not { } grown)
		{
			RemadeIndexes.Add(book.NotGrown is { } part ? $"record book ({part})" : "record book");
			return;
		}
		(_book, _bookNow) = (grown, Now);
		GrownIndexes.Add("record book");
	}

	/// <summary>Whether a number is a battle's: its first engagement's.</summary>
	public bool IsBattle(int number)
	{
		Build();
		return _battles.ContainsKey(number);
	}

	/// <summary>The row of <c>battle_started</c> a battle's first engagement began on: the battles are taken in that order.</summary>
	public int BattleRow(int battle)
	{
		CPlaythroughTable started = T("battle_started");
		return started.Where(C(started, "battle"), battle).FirstOrDefault(-1);
	}

	/// <summary>
	/// The units' kinds, names, divisions and the units that held anything taken over, the rows told since added as read
	/// whole; and what the game's script and map give, which no row changes: its events and decisions by name, the size of
	/// each piece of land.
	/// </summary>
	private void GrowUnits(CWikiRecord was)
	{
		CPlaythroughTable created = T("unit_created"), renamed = T("unit_renamed"), brigades = T("brigade_created"), moved = T("brigade_moved");
		if (was._unitKinds is { } kinds && created.Count >= was._unitKindsRows)
		{
			(_unitKinds, _unitKindsRows) = (kinds, AddUnitKinds(kinds, was._unitKindsRows));
			GrownIndexes.Add("unit kinds");
		}
		if (was._unitNames is { } names && created.Count >= was._unitNamesCreated && renamed.Count >= was._unitNamesRenamed)
		{
			_unitNames = names;
			(_unitNamesCreated, _unitNamesRenamed) = AddUnitNames(names, was._unitNamesCreated, was._unitNamesRenamed);
			GrownIndexes.Add("unit names");
		}
		if (was._divisions is { } divisions && created.Count >= was._divisionsRows)
		{
			(_divisions, _divisionsRows) = (divisions, AddDivisions(divisions, was._divisionsRows));
			GrownIndexes.Add("divisions");
		}
		if (was._held is { } held && brigades.Count >= was._heldCreated && moved.Count >= was._heldMoved)
		{
			_held = held;
			(_heldCreated, _heldMoved) = AddHeld(held, was._heldCreated, was._heldMoved);
			GrownIndexes.Add("units that held");
		}
		(_eventsById, _decisionsByName, _landPieces) = (was._eventsById, was._decisionsByName, was._landPieces);
		(was._unitKinds, was._unitNames, was._divisions, was._held) = (null, null, null, null);
	}

	/// <summary>The indexes this record took over from the one read before and grew (<see cref="GrowFrom"/>), for the tools' look.</summary>
	public List<string> GrownIndexes { get; } = new();

	/// <summary>The indexes the record read before held that this one could not grow, to be made whole again, for the tools' look.</summary>
	public List<string> RemadeIndexes { get; } = new();

	/// <summary>The changes of hands taken over, those recorded since added.</summary>
	private void GrowControl(CWikiRecord was)
	{
		Dictionary<int, List<(long, string, string)>>? control = was._control;
		was._control = null;
		CPlaythroughTable t = T("province_controller");
		if (control is null || t.Count < was._controlRows)
		{
			return;
		}
		AddControl(control, t, was._controlRows);
		_control = control;
		_controlRows = t.Count;
		GrownIndexes.Add("control");
	}

	/// <summary>
	/// The battles taken over and grown: every engagement begun before the first still being fought as they were read had
	/// ended, so it stays as it was read, in the battle it was placed in, with its camps; the engagements from that one on
	/// are taken out and placed again with those begun since, as they are read whole - each place's battles as they stood
	/// before it, the engagements ended since read from their rows, those still being fought from the game. Grown only where
	/// the new rows change nothing read of an engagement that had ended - its end told again, a country of it told, a change
	/// of hands before it - and while the provinces that are cities are those they were; else they are read whole again.
	/// </summary>
	private void GrowBattles(CWikiRecord was)
	{
		CWikiBattleGrowth? g = was._battleGrowth;
		Dictionary<int, CEngagement>? engagements = was._engagements;
		CWikiBattleTitles? titles = was._titles;
		(_battleOf, _battles, _camp, _countries, _campCountries, _overAt, _landStrength, _rowSides) =
			(was._battleOf, was._battles, was._camp, was._countries, was._campCountries, was._overAt, was._landStrength, was._rowSides);
		was.ForgetBattles();
		if (g is null || g.Twice || engagements is null)
		{
			ForgetBattles();
			if (engagements is not null)
			{
				RemadeIndexes.Add("battles");
			}
			return;
		}
		_engagements = engagements;
		bool grown;
		try
		{
			grown = TryGrowBattles(g, titles);
		}
		catch
		{
			grown = false;
		}
		if (!grown)
		{
			ForgetBattles();
			// What a growth that threw half way had already told of itself goes with it: the book, the stories and the
			// campaigns are grown only by battles that grew, and with none of this are made again as they are asked for.
			(_battlesTouched, _placedAgain, _warsTouched, _renamed) = (null, null, null, null);
			RemadeIndexes.Add("battles");
		}
		else
		{
			GrownIndexes.Add("battles");
			_battlesBefore = g;
		}
	}

	private bool TryGrowBattles(CWikiBattleGrowth g, CWikiBattleTitles? wasTitles)
	{
		CPlaythroughTable started = T("battle_started"), ended = T("battle_ended"), countries = T("battle_country"),
			control = T("province_controller"), units = T("battle_unit");
		if (started.Count < g.Started || ended.Count < g.Ended || countries.Count < g.Countries || control.Count < g.Control
			|| units.Count < g.Units || g.Cities != CitiesFigure())
		{
			return false;
		}
		var c = new CWikiEngagementColumns(started, ended);
		Dictionary<int, CEngagement> engagements = _engagements!;
		// The engagements placed again, as they were read.
		var tail = new HashSet<int>();
		for (int row = g.OpenFrom; row < g.Started; row++)
		{
			tail.Add(started[row, c.Battle]);
		}
		// What would change an engagement that had ended: its end told again, a country of it told, a change of hands at or
		// before its start.
		for (int row = g.Ended; row < ended.Count; row++)
		{
			if (engagements.TryGetValue(ended[row, c.EndedBattle], out CEngagement? e) && !e.Ongoing)
			{
				return false;
			}
		}
		int countriesBattle = C(countries, "battle");
		for (int row = g.Countries; row < countries.Count; row++)
		{
			int n = countries[row, countriesBattle];
			if (engagements.ContainsKey(n) && !tail.Contains(n))
			{
				return false;
			}
		}
		for (int row = g.Control; row < control.Count; row++)
		{
			if (control.Hours[row] <= g.SettledUntil)
			{
				return false;
			}
		}

		// The battles touched: those of the engagements placed again, and of those a unit's row has been added to since; and
		// the wars of their engagements, as read before and now.
		var touched = new HashSet<int>();
		var wars = new HashSet<int>();
		for (int row = g.Started - 1; row >= g.OpenFrom; row--)
		{
			// Taken out last first, so that the dictionaries hold the rest in the order they were added.
			int n = started[row, c.Battle];
			int battle = _battleOf[n];
			touched.Add(battle);
			wars.Add(engagements[n].War);
			engagements.Remove(n);
			_battleOf.Remove(n);
			List<int> list = _battles[battle];
			if (list[^1] != n)
			{
				return false;
			}
			list.RemoveAt(list.Count - 1);
			if (list.Count == 0)
			{
				_battles.Remove(battle);
			}
			_camp.Remove((n, 1));
			_camp.Remove((n, 2));
		}

		// The countries: those the game gave let go, the rows told since added, then the game's for those still being fought.
		foreach (int n in g.CountriesFromGame)
		{
			_countries.Remove(n);
		}
		int countriesCountry = C(countries, "country"), countriesSide = C(countries, "side");
		for (int row = g.Countries; row < countries.Count; row++)
		{
			int n = countries[row, countriesBattle];
			if (!_countries.TryGetValue(n, out var list))
			{
				_countries[n] = list = new List<(string, int)>();
			}
			list.Add((Text(countries[row, countriesCountry]), countries[row, countriesSide]));
		}
		var growth = new CWikiBattleGrowth
		{
			Hour = Now, Started = started.Count, Ended = ended.Count, Countries = countries.Count, Control = control.Count,
			Units = units.Count, Created = T("unit_created").Count, Sides = T("war_side").Count, Raids = T("convoy_raid").Count, Cities = g.Cities, SettledUntil = g.SettledUntil, BattlesOfPlace = g.BattlesOfPlace,
		};
		var open = Record.OpenBattles(State).ToDictionary(b => b.Battle);
		foreach (var battle in open.Values)
		{
			if (!_countries.ContainsKey(battle.Battle))
			{
				_countries[battle.Battle] = battle.Countries.ToList();
				growth.CountriesFromGame.Add(battle.Battle);
			}
		}

		// Each place's battles as they stood before the first engagement still being fought, then the engagements from it on
		// placed again.
		var lastOfPlace = new Dictionary<long, (int Battle, long End)>(g.PlacesAtOpen);
		foreach (long place in g.BattlesOfPlace.Keys.ToList())
		{
			List<int> battles = g.BattlesOfPlace[place];
			int kept = g.PlaceBattlesAtOpen.GetValueOrDefault(place);
			if (kept == 0)
			{
				g.BattlesOfPlace.Remove(place);
			}
			else if (battles.Count > kept)
			{
				battles.RemoveRange(kept, battles.Count - kept);
			}
		}
		var noWars = new Dictionary<int, int>();
		for (int row = g.OpenFrom; row < started.Count; row++)
		{
			int n = started[row, c.Battle];
			int e = ended.Where(c.EndedBattle, n).LastOrDefault(-1);
			if (e < 0 && !growth.Opened)
			{
				MarkOpen(growth, row, lastOfPlace);
			}
			Place(row, started, ended, e, c, open, noWars, lastOfPlace, growth);
			touched.Add(_battleOf[n]);
		}
		if (!growth.Opened)
		{
			MarkOpen(growth, started.Count, lastOfPlace);
		}
		if (growth.Twice)
		{
			return false;
		}

		var camps = new[] { new HashSet<string>(), new HashSet<string>(), new HashSet<string>() };
		foreach (int battle in touched)
		{
			if (_battles.TryGetValue(battle, out List<int>? list))
			{
				MakeCamps(list, camps);
			}
		}

		// What a unit's row added since changes: what its battle cost.
		int unitsBattle = C(units, "battle");
		var unitsTouched = new HashSet<int>();
		for (int row = g.Units; row < units.Count; row++)
		{
			int n = units[row, unitsBattle];
			if (_battleOf.TryGetValue(n, out int battle))
			{
				unitsTouched.Add(battle);
			}
		}

		// What was worked out of each battle, kept for those untouched: whether it is over, which holds once it is; its camps'
		// countries; what it cost on land.
		foreach (int battle in _overAt.Where(p => p.Value > g.Hour || touched.Contains(p.Key)).Select(p => p.Key).ToList())
		{
			_overAt.Remove(battle);
		}
		foreach (int battle in touched)
		{
			_campCountries.Remove((long)battle << 2 | 1L);
			_campCountries.Remove((long)battle << 2 | 2L);
			_landStrength.Remove(battle);
		}
		foreach (int battle in unitsTouched)
		{
			_landStrength.Remove(battle);
		}
		GrowRowSides(units, tail, g);
		touched.UnionWith(unitsTouched);
		(_battlesTouched, _placedAgain) = (touched, tail);
		foreach (int battle in touched)
		{
			if (_battles.TryGetValue(battle, out List<int>? list))
			{
				foreach (int n in list)
				{
					wars.Add(engagements[n].War);
				}
			}
		}
		_warsTouched = wars;

		_titles = wasTitles?.Grown(this, growth.BattlesOfPlace.Values, touched, g.Control);
		_renamed = _titles?.Renamed;
		(_titles is not null ? GrownIndexes : RemadeIndexes).Add("titles");
		_titles ??= new CWikiBattleTitles(this, growth.BattlesOfPlace.Values);
		_battleGrowth = growth;
		return true;
	}

	/// <summary>
	/// The sides and camps of <c>battle_unit</c>'s rows taken over: those of the engagements placed again worked out again,
	/// as their countries and camps may have changed; a row added since is worked out as it is asked, until they are many,
	/// when the arrays are made again with them.
	/// </summary>
	private void GrowRowSides(CPlaythroughTable units, HashSet<int> placedAgain, CWikiBattleGrowth g)
	{
		if (_rowSides is not { } kept || !ReferenceEquals(kept.Item1, units))
		{
			_rowSides = null;
			return;
		}
		int[] sides = kept.Item2, camps = kept.Item3;
		int battleColumn = C(units, "battle");
		// Rows worked out beyond those there were as the battles were read - by a record asked again after the record grew -
		// may be of engagements read only now.
		for (int row = Math.Min(g.Units, sides.Length); row < sides.Length; row++)
		{
			sides[row] = SideOf(units, row);
			camps[row] = Camp(units[row, battleColumn], sides[row]);
		}
		foreach (int n in placedAgain)
		{
			foreach (int row in units.Where(battleColumn, n))
			{
				if (row < sides.Length)
				{
					sides[row] = SideOf(units, row);
					camps[row] = Camp(n, sides[row]);
				}
			}
		}
		if (units.Count - sides.Length > sides.Length / 16)
		{
			int from = sides.Length;
			Array.Resize(ref sides, units.Count);
			Array.Resize(ref camps, units.Count);
			for (int row = from; row < units.Count; row++)
			{
				sides[row] = SideOf(units, row);
				camps[row] = Camp(units[row, battleColumn], sides[row]);
			}
			_rowSides = Tuple.Create(units, sides, camps);
		}
	}

	// ---- The record as of a past day (docs/mechanics/wiki.md, section 9) ----------------------------------------------

	/// <summary>
	/// The record as it stood at an hour before now: its tables cut there, so that every page reads only the rows recorded
	/// at or before it, and "now" is that hour (<see cref="Now"/>). What the record keeps of its own built from it - the
	/// battles, the book, the fallen, the stories - is built again for it, as for any record read.
	/// </summary>
	public CWikiRecord(CGameState state, CWikiWords words, long asOf) : this(state, words)
	{
		AsOf = asOf;
	}

	/// <summary>The hour the record is read as of where it is a past one; null for the record as it stands.</summary>
	public long? AsOf { get; }

	/// <summary>Whether the record is read as of a past hour: what the pages read of the game as it stands has no past, and is left out.</summary>
	public bool Past => AsOf is not null;

	/// <summary>The hour the pages are written as of: the game's own, or the past hour read.</summary>
	public long Now => AsOf ?? State.TotalHours;

	/// <summary>The day the pages are written as of.</summary>
	public CDate Today => AsOf is { } hour ? DateOf(hour) : State.Date;

	private readonly Dictionary<string, CPlaythroughTable> _cut = new();

	/// <summary>A table of the record whole, or as cut at the past hour read.</summary>
	private CPlaythroughTable Whole(string name)
	{
		CPlaythroughTable table = Record.TableNamed(name)!;
		if (AsOf is not { } hour)
		{
			return table;
		}
		lock (_cut)
		{
			if (!_cut.TryGetValue(name, out CPlaythroughTable? cut))
			{
				_cut[name] = cut = table.Upto(hour);
			}
			return cut;
		}
	}

	/// <summary>The record's tables, cut at the past hour where one is read.</summary>
	private IEnumerable<CPlaythroughTable> Tables => AsOf is null ? Record.Tables : Record.Tables.Select(t => Whole(t.Name));

	/// <summary>
	/// A table of the record whole, not cut at the past hour read: asked only for what held before a change the cut
	/// record has not reached yet - a change's "from" (<see cref="CWikiAsOf.Held"/>).
	/// </summary>
	public CPlaythroughTable Full(string name) => Record.TableNamed(name)!;

	/// <summary>
	/// Whether a unit is in service as the pages are written: the game's now, or as of a past day, raised and not yet
	/// removed by its last hour.
	/// </summary>
	public bool Alive(int unit)
	{
		if (!Past)
		{
			return LiveUnit(unit) is not null;
		}
		CPlaythroughTable created = T("unit_created"), removed = T("unit_removed");
		return created.Where(C(created, "unit"), unit).Count > 0 && removed.Where(C(removed, "unit"), unit).Count == 0;
	}

	/// <summary>
	/// A war's side in the game: its attackers (1) or defenders (2) as they stand, which the record's sides are filled from
	/// for a war under way as it began. As of a past day, only for a war begun by then: those the record never told joining
	/// or leaving it, and those whose first row of it is their leaving after the day, on that row's side - there from its
	/// start and still in it on the day, the cut record holding no row of them.
	/// </summary>
	private IEnumerable<CCountryTag> WarSide(int war, int side)
	{
		IReadOnlyList<CCountryTag> now = side == 1 ? State.Wars[war - 1].Attackers : State.Wars[war - 1].Defenders;
		if (!Past)
		{
			return now;
		}
		if (!CWikiAsOf.WarBegun(this, war))
		{
			return Array.Empty<CCountryTag>();
		}
		CPlaythroughTable full = Full("war_side");
		var rows = full.Where(C(full, "war"), war);
		var told = rows.Select(row => Text(full[row, C(full, "country")])).ToHashSet();
		var members = now.Where(tag => !told.Contains(tag.Value)).ToList();
		var seen = new HashSet<string>();
		foreach (int row in rows)
		{
			string tag = Text(full[row, C(full, "country")]);
			if (seen.Add(tag) && full[row, C(full, "joined")] == 0 && full.Hours[row] > Now && (full[row, C(full, "attacking")] == 1 ? 1 : 2) == side)
			{
				members.Add(new CCountryTag(tag));
			}
		}
		return members;
	}

	/// <summary>The sieges as last worked out from this reading, and the hour they were (<see cref="CWikiSieges.Sieges"/>).</summary>
	internal (long Hour, List<CWikiSieges.CSiege> Sieges)? SiegesFound { get; set; }

	private Dictionary<int, string>? _firstHolders;

	/// <summary>
	/// Who held a province before the record's first change of its control: that change's "from", read from the whole
	/// record, so that as of a past day a province the cut record has seen no change of yet is held by whom it was taken
	/// from later - not by who holds it in the game now (<see cref="CWikiAsOf.Held"/>). Who holds it now where the whole
	/// record has no change of it either.
	/// </summary>
	public string FirstHolder(int province)
	{
		if (_firstHolders is null)
		{
			var first = new Dictionary<int, string>();
			CPlaythroughTable t = Full("province_controller");
			for (int row = 0; row < t.Count; row++)
			{
				first.TryAdd(t[row, C(t, "province")], Text(t[row, C(t, "from")]));
			}
			_firstHolders = first;
		}
		return _firstHolders.TryGetValue(province, out string? held) ? held
			: province > 0 && province < State.Provinces.Count ? State.Province(province).Controller?.Value ?? "" : "";
	}

	private Dictionary<string, long>? _formed;

	/// <summary>Each country's life as this record tells it, read once a country (<see cref="CWikiLifetime"/>).</summary>
	internal System.Collections.Concurrent.ConcurrentDictionary<string, CWikiLifetime.CLife> Lives { get; } = new(StringComparer.Ordinal);

	private CWikiCountryLand.CHeld? _land;

	/// <summary>Every country's coming into land and losing it, as this record tells it (<see cref="CWikiCountryLand"/>), read once.</summary>
	internal CWikiCountryLand.CHeld Land(Func<CWikiRecord, CWikiCountryLand.CHeld> read) =>
		System.Threading.LazyInitializer.EnsureInitialized(ref _land, () => read(this));

	private HashSet<string>? _landOwners;

	/// <summary>The countries that own land as of this record's hour (<see cref="CWikiAsOf.HoldsLand"/>), read once.</summary>
	internal HashSet<string> LandOwners(Func<CWikiRecord, HashSet<string>> read) =>
		System.Threading.LazyInitializer.EnsureInitialized(ref _landOwners, () => read(this));

	private List<CWikiFirsts.CFirst>? _firsts;

	/// <summary>The firsts in the world of this record (<see cref="CWikiFirsts"/>), read once.</summary>
	internal List<CWikiFirsts.CFirst> Firsts(Func<CWikiRecord, List<CWikiFirsts.CFirst>> read) =>
		System.Threading.LazyInitializer.EnsureInitialized(ref _firsts, () => read(this));

	/// <summary>
	/// The hour a country came into being in play: the first change of owner that gave it land, read from the whole
	/// record, for a country that owned none as the record began - each province's owner then the first change's "from",
	/// or its owner now where it never changed. -1 for a country that owned land as the record began, or never owned any.
	/// </summary>
	public long Formed(string tag)
	{
		if (_formed is null)
		{
			var formed = new Dictionary<string, long>();
			CPlaythroughTable t = Full("province_owner");
			int province = C(t, "province"), from = C(t, "from"), to = C(t, "to");
			var changed = new HashSet<int>();
			var atStart = new HashSet<string>();
			for (int row = 0; row < t.Count; row++)
			{
				if (changed.Add(t[row, province]))
				{
					atStart.Add(Text(t[row, from]));
				}
			}
			for (int id = 1; id < State.Provinces.Count; id++)
			{
				if (!changed.Contains(id) && State.Province(id).Owner is { } owner)
				{
					atStart.Add(owner.Value);
				}
			}
			for (int row = 0; row < t.Count; row++)
			{
				string gainer = Text(t[row, to]);
				if (gainer.Length > 0 && !atStart.Contains(gainer))
				{
					formed.TryAdd(gainer, t.Hours[row]);
				}
			}
			_formed = formed;
		}
		return _formed.TryGetValue(tag, out long hour) ? hour : -1;
	}
}
