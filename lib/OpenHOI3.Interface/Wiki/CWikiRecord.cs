using System;
using System.Collections.Generic;
using System.Linq;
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
/// where the record says more, a Siege, a Defence, a Fall or a Liberation; a place that has seen more than one of a name
/// numbers them through the game. Made for one look at a game and kept while the record does not grow.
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

	public CPlaythroughTable T(string name) => Record.TableNamed(name)!;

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

	/// <summary>What a unit is, as the record told it made; a division where the record never saw it.</summary>
	public EUnitKind UnitKind(int unit)
	{
		if (_unitKinds is null)
		{
			_unitKinds = new();
			CPlaythroughTable created = T("unit_created");
			for (int row = 0; row < created.Count; row++)
			{
				_unitKinds.TryAdd(created[row, C(created, "unit")], (EUnitKind)created[row, C(created, "kind")]);
			}
		}
		return _unitKinds.TryGetValue(unit, out var kind) ? kind : EUnitKind.Division;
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
		_openLosses ??= Record.OpenBattleLosses().ToDictionary(b => b.Battle, b => b.Units);
		return _openLosses.TryGetValue(engagement, out var units) ? units : Array.Empty<(int, string, int, long)>();
	}

	/// <summary>Strength lost in thousandths as men, a strength point a hundred, the game's own rule.</summary>
	public static long Men(long strength) => strength / 10;

	public bool IsCity(int province) => province > 0 && province < State.Provinces.Count
		&& (State.Province(province).Points >= 1 || State.Province(province).Terrain?.Name == "urban");

	private Dictionary<int, string>? _unitNames;

	public string UnitName(int id)
	{
		if (_unitNames is null)
		{
			_unitNames = new Dictionary<int, string>();
			CPlaythroughTable created = T("unit_created");
			for (int row = 0; row < created.Count; row++)
			{
				_unitNames.TryAdd(created[row, C(created, "unit")], Text(created[row, C(created, "name")]));
			}
			CPlaythroughTable renamed = T("unit_renamed");
			for (int row = 0; row < renamed.Count; row++)
			{
				_unitNames[renamed[row, C(renamed, "unit")]] = Text(renamed[row, C(renamed, "name")]);
			}
		}
		// A mod's names may carry the game's colour codes ("§Y2. Infanterie-Division§W"): a page names it without them.
		return _unitNames.TryGetValue(id, out string? name) && name.Length > 0 ? (name.Contains('§') ? Clean(name) : name) : $"#{id}";
	}

	/// <summary>The hour the record began: its earliest row in any table, or now for an empty one.</summary>
	public long Began => Record.Tables.Where(t => t.Count > 0).Select(t => (long)t.Hours[0]).DefaultIfEmpty(State.TotalHours).Min();

	/// <summary>A date from an hour of the game.</summary>
	public static CDate DateOf(long hour) => CDate.FromDayNumber((int)(hour / CGameState.HoursPerDay));

	private readonly Dictionary<int, long> _landMen = new();

	/// <summary>The men a battle cost both sides on land: its units' strength lost, a point a hundred men.</summary>
	public long LandMenLost(int battle)
	{
		if (!_landMen.TryGetValue(battle, out long men))
		{
			CPlaythroughTable units = T("battle_unit");
			men = Eng(battle).Kind != ECombatKind.Land ? 0
				: EngagementsOf(battle).Sum(n => units.Where(C(units, "battle"), n).Sum(row => Men(units[row, C(units, "strength_lost")]))
					+ OpenLosses(n).Sum(u => Men(u.Lost)));
			_landMen[battle] = men;
		}
		return men;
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

	/// <summary>Whether a unit is a division: what men under arms count - not a fleet, a wing, or a headquarters' own.</summary>
	public bool IsDivision(int unit)
	{
		if (_divisions is null)
		{
			_divisions = new HashSet<int>();
			CPlaythroughTable created = T("unit_created");
			for (int row = 0; row < created.Count; row++)
			{
				if ((EUnitKind)created[row, C(created, "kind")] == EUnitKind.Division)
				{
					_divisions.Add(created[row, C(created, "unit")]);
				}
			}
		}
		return _divisions.Contains(unit);
	}

	private Dictionary<int, (string Name, string Type)>? _brigades;

	/// <summary>A brigade's or ship's name and type key as the record told it made, or at the start.</summary>
	public (string Name, string Type) Brigade(int id)
	{
		if (_brigades is null)
		{
			_brigades = new();
			CPlaythroughTable created = T("brigade_created");
			for (int row = 0; row < created.Count; row++)
			{
				_brigades.TryAdd(created[row, C(created, "brigade")], (Text(created[row, C(created, "name")]), Text(created[row, C(created, "type")])));
			}
			CPlaythroughTable sunk = T("ship_sunk");
			for (int row = 0; row < sunk.Count; row++)
			{
				_brigades.TryAdd(sunk[row, C(sunk, "brigade")], ("", Text(sunk[row, C(sunk, "type")])));
			}
		}
		return _brigades.TryGetValue(id, out var b) ? b : ("", "");
	}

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

	/// <summary>
	/// An event's title and text as its window words them, for the country it fired for and the province it named:
	/// worded today, from the country's scope - who it fired from is not in the record. An event whose title is not
	/// localised is named by its key; one the game no longer declares, by its number.
	/// </summary>
	public (string Title, string? Body) EventText(int id, string tag, int province)
	{
		_eventsById ??= State.Events.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());
		if (!_eventsById.TryGetValue(id, out var fired))
		{
			return (Words.Text("WIKI_EVENT_N", "Event $N$", ("N", id.ToString())), null);
		}
		var scope = OpenHOI3.Sim.Script.CEventScope.Start(new CCountryTag(tag), province);
		string title = Events.CEventText.Localise(Words.Game, State, fired.Title, scope);
		string body = fired.Description.Length > 0 ? Events.CEventText.Localise(Words.Game, State, fired.Description, scope) : "";
		if (string.IsNullOrWhiteSpace(title))
		{
			title = fired.Title.Length > 0 ? fired.Title : Words.Text("WIKI_EVENT_N", "Event $N$", ("N", id.ToString()));
		}
		// A title as a heading, without the full stop some files end it with.
		return (Clean(title).TrimEnd('.'), body.Length > 0 && body != fired.Description ? Clean(body) : null);
	}

	/// <summary>A game text without its colour codes, its written line breaks made real.</summary>
	public static string Clean(string text) => System.Text.RegularExpressions.Regex.Replace(text, "§.", "").Replace("\\n", "\n").Trim();

	// ---- Battles as an encyclopedia counts them -----------------------------------------------------------------------

	private Dictionary<int, CEngagement>? _engagements;
	private readonly Dictionary<int, int> _battleOf = new();
	private readonly Dictionary<int, List<int>> _battles = new();
	private readonly Dictionary<(int Engagement, int Side), int> _camp = new();
	private readonly Dictionary<int, string> _names = new();
	private readonly Dictionary<int, List<(string Country, int Side)>> _countries = new();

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

	public List<string> CampCountries(int battle, int camp)
	{
		var list = new List<string>();
		foreach (int engagement in EngagementsOf(battle))
		{
			foreach ((string country, int side) in _countries.GetValueOrDefault(engagement) ?? new())
			{
				if (Camp(engagement, side) == camp && !list.Contains(country))
				{
					list.Add(country);
				}
			}
		}
		return list;
	}

	public string BattleName(int engagementOrBattle)
	{
		Build();
		return _names.GetValueOrDefault(BattleOf(engagementOrBattle), $"#{engagementOrBattle}");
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

	/// <summary>Whether none of a battle's engagements is still being fought.</summary>
	public bool BattleOver(int battle) => EngagementsOf(battle).All(n => !Eng(n).Ongoing);

	private Dictionary<int, List<(long Hour, string From, string To)>>? _control;

	public List<(long Hour, string From, string To)> ControlOf(int province)
	{
		if (_control is null)
		{
			_control = new Dictionary<int, List<(long, string, string)>>();
			CPlaythroughTable t = T("province_controller");
			for (int row = 0; row < t.Count; row++)
			{
				int p = t[row, C(t, "province")];
				if (!_control.TryGetValue(p, out var list))
				{
					_control[p] = list = new List<(long, string, string)>();
				}
				list.Add((t.Hours[row], Text(t[row, C(t, "from")]), Text(t[row, C(t, "to")])));
			}
		}
		return _control.GetValueOrDefault(province) ?? new();
	}

	private void Build()
	{
		if (_engagements is not null)
		{
			return;
		}
		_engagements = new Dictionary<int, CEngagement>();
		CPlaythroughTable started = T("battle_started"), ended = T("battle_ended"), countries = T("battle_country");
		var ends = new Dictionary<int, int>();
		for (int row = 0; row < ended.Count; row++)
		{
			ends[ended[row, C(ended, "battle")]] = row;
		}
		for (int row = 0; row < countries.Count; row++)
		{
			int engagement = countries[row, C(countries, "battle")];
			if (!_countries.TryGetValue(engagement, out var list))
			{
				_countries[engagement] = list = new List<(string, int)>();
			}
			list.Add((Text(countries[row, C(countries, "country")]), countries[row, C(countries, "side")]));
		}
		// An engagement still being fought has no rows of its end yet: its countries, war and leaders are the game's now.
		var open = Record.OpenBattles(State).ToDictionary(b => b.Battle);
		foreach (var battle in open.Values)
		{
			if (!_countries.ContainsKey(battle.Battle))
			{
				_countries[battle.Battle] = battle.Countries.ToList();
			}
		}
		var lastOfPlace = new Dictionary<string, (int Battle, long End)>();
		var battlesOfPlace = new Dictionary<string, List<int>>();
		for (int row = 0; row < started.Count; row++)
		{
			int number = started[row, C(started, "battle")];
			var kind = (ECombatKind)started[row, C(started, "kind")];
			int province = started[row, C(started, "province")];
			bool over = ends.TryGetValue(number, out int e);
			var live = over ? null : open.GetValueOrDefault(number);
			var engagement = new CEngagement(number, kind, province, started.Hours[row], over ? ended.Hours[e] : State.TotalHours,
				over ? ended[e, C(ended, "winner")] : 0, over ? ended[e, C(ended, "war")] : live?.War ?? 0,
				over ? ended[e, C(ended, "attacker_leader")] : live?.AttackerLeader ?? 0, over ? ended[e, C(ended, "defender_leader")] : live?.DefenderLeader ?? 0,
				started[row, C(started, "attacker_strength")], started[row, C(started, "defender_strength")])
			{
				Weather = started[row, C(started, "weather")], Temperature = started[row, C(started, "temperature")],
				Frozen = started[row, C(started, "frozen")], Mud = started[row, C(started, "mud")], Night = started[row, C(started, "night")],
				Season = started[row, C(started, "season")], AttackerTheatre = started[row, C(started, "attacker_theatre")],
				DefenderTheatre = started[row, C(started, "defender_theatre")], EndWeather = over ? ended[e, C(ended, "weather")] : 0,
				Ongoing = !over,
			};
			_engagements[number] = engagement;

			string place = $"{(int)kind}:{province}";
			long lull = kind == ECombatKind.Land && IsCity(province) ? SameCityBattleHours : SameBattleHours;
			int battle;
			// A city's month-long lull holds for a battle's first ninety days only, so a front that stands still at a city is
			// not one battle of years; and a land battle ends where its ground changed hands between two engagements.
			if (lastOfPlace.TryGetValue(place, out var last)
				&& engagement.Start <= last.End + (engagement.Start - _engagements[last.Battle].Start <= LongBattleHours ? lull : SameBattleHours)
				&& !(kind == ECombatKind.Land && ControlOf(province).Any(c => c.Hour >= last.End && c.Hour <= engagement.Start)))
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
				if (!battlesOfPlace.TryGetValue(place, out var list))
				{
					battlesOfPlace[place] = list = new List<int>();
				}
				list.Add(battle);
			}
			_battleOf[number] = battle;
		}

		// The camps: those on the first engagement's attacking side and the others; a later engagement's attackers are
		// whichever camp any of them already fought in.
		foreach ((int battle, List<int> engagements) in _battles)
		{
			var camps = new[] { new HashSet<string>(), new HashSet<string>(), new HashSet<string>() };
			foreach (int engagement in engagements)
			{
				var sides = _countries.GetValueOrDefault(engagement) ?? new();
				List<string> attackers = sides.Where(s => s.Side == 1).Select(s => s.Country).ToList();
				List<string> defenders = sides.Where(s => s.Side == 2).Select(s => s.Country).ToList();
				bool swapped = !attackers.Any(camps[1].Contains) && (attackers.Any(camps[2].Contains) || defenders.Any(camps[1].Contains));
				int attackingCamp = swapped ? 2 : 1;
				_camp[(engagement, 1)] = attackingCamp;
				_camp[(engagement, 2)] = 3 - attackingCamp;
				camps[attackingCamp].UnionWith(attackers);
				camps[3 - attackingCamp].UnionWith(defenders);
			}
		}

		// Names: by kind and place, and where the record says more of a land battle, what kind of fight it was. Then the
		// battles of one name at one place are numbered.
		var named = new Dictionary<string, List<int>>();
		foreach (List<int> battles in battlesOfPlace.Values)
		{
			foreach (int battle in battles)
			{
				string name = Name(battle);
				if (!named.TryGetValue(name, out var list))
				{
					named[name] = list = new List<int>();
				}
				list.Add(battle);
			}
		}
		foreach ((string name, List<int> battles) in named)
		{
			for (int i = 0; i < battles.Count; i++)
			{
				_names[battles[i]] = battles.Count == 1 ? char.ToUpperInvariant(name[0]) + name[1..]
					: Words.Text("WIKI_NUMBERED_BATTLE", "$ORDINAL$ $NAME$", ("ORDINAL", Words.Ordinal(i + 1)), ("NAME", name));
			}
		}
	}

	/// <summary>
	/// A battle's name before it is numbered. Taken: the province passed to the attackers' camp during the battle or two
	/// days after, and they won - a capital or a great city (10 victory points) falls, a province taken by a country with a
	/// core there from one without is liberated. A siege: a long assault on a city (14 days, 3 engagements, the first camp
	/// attacking in three of four). A defence: a place held through most of five or more assaults. Thresholds judged on
	/// the game's pace, whose engagements last days, not weeks.
	/// </summary>
	private string Name(int battle)
	{
		CEngagement first = _engagements![battle];
		string place = Province(first.Province);
		// A sea zone is "the" sea in English: the Battle of the Northern Tyrrhenian Sea - but not "the The Narrows", nor "the
		// Cape Finisterre", a name that has its article or is a headland's.
		string sea = first.Province > 0 && first.Province < State.Provinces.Count && State.Province(first.Province).IsSea
			&& !place.StartsWith("The ", StringComparison.Ordinal) && !place.StartsWith("Cape ", StringComparison.Ordinal)
			? Words.Text("WIKI_THE_SEA", "the $PLACE$", ("PLACE", place)) : place;
		string plain = first.Kind switch
		{
			ECombatKind.Air => Words.Text("WIKI_AIR_BATTLE_OVER", "air battle over $PLACE$", ("PLACE", place)),
			ECombatKind.GroundBombing => Words.Has("BOMBING_OF") ? $"{Words.Game("BOMBING_OF")} {place}" : $"bombing of {place}",
			ECombatKind.LandBombing => Words.Text("WIKI_AIR_ATTACK_ON", "air attack on $PLACE$", ("PLACE", place)),
			ECombatKind.NavalBombing => Words.Text("WIKI_AIR_ATTACK_ON_SHIPPING", "air attack on shipping in $PLACE$", ("PLACE", sea)),
			_ => Words.Has("BATTLE_OF") ? $"{Words.Game("BATTLE_OF")} {sea}" : $"Battle of {sea}",
		};
		if (first.Kind != ECombatKind.Land)
		{
			return plain;
		}
		List<CEngagement> all = _battles[battle].Select(n => _engagements[n]).ToList();
		var province = State.Province(first.Province);
		var attackers = new HashSet<string>(CampCountries(battle, 1));
		var taken = ControlOf(first.Province).Where(c => c.Hour >= first.Start && c.Hour <= all.Max(x => x.End) + 48 && attackers.Contains(c.To)).ToList();
		bool capital = State.Countries.Any(c => c.Capital == first.Province || c.OriginalCapital == first.Province);
		bool liberated = taken.Any(c => province.Cores.Any(core => core.Value == c.To) && !province.Cores.Any(core => core.Value == c.From));
		if (taken.Count > 0 && liberated && province.Points >= 1)
		{
			return Words.Text("WIKI_LIBERATION_OF", "Liberation of $PLACE$", ("PLACE", place));
		}
		if (taken.Count > 0 && Victor(battle) == 1 && (capital || province.Points >= 10))
		{
			return Words.Text("WIKI_FALL_OF", "Fall of $PLACE$", ("PLACE", place));
		}
		long days = (all.Max(x => x.End) - first.Start) / CGameState.HoursPerDay;
		double firstCampAttacking = all.Count(e => Camp(e.Number, 1) == 1) / (double)all.Count;
		if (IsCity(first.Province) && days >= 14 && all.Count >= 3 && firstCampAttacking >= 0.75)
		{
			return Words.Text("WIKI_SIEGE_OF", "Siege of $PLACE$", ("PLACE", place));
		}
		int decided = all.Count(e => e.Winner != 0);
		int held = all.Count(e => e.Winner != 0 && Camp(e.Number, e.Winner) == 2);
		if (all.Count >= 5 && decided > 0 && held >= 0.8 * decided)
		{
			return Words.Text("WIKI_DEFENCE_OF", "Defence of $PLACE$", ("PLACE", place));
		}
		return plain;
	}

	// ---- Campaigns -------------------------------------------------------------------------------------------------

	private readonly Dictionary<int, List<CWikiCampaign>> _campaigns = new();

	/// <summary>
	/// A war's campaigns of ten battles or more, in the order they began: its land battles by the two leading enemies of
	/// each - the first country of each camp - split where sixty days pass without a battle between them, named after the
	/// country that defended most of them. <paramref name="smaller"/> is how many sideshows of fewer were left out.
	/// </summary>
	public List<CWikiCampaign> Campaigns(int war, out int smaller)
	{
		CPlaythroughTable ended = T("battle_ended");
		var land = EngagementsOfWar(war).Select(Eng).Where(e => e.Kind == ECombatKind.Land).OrderBy(e => e.Start).ToList();
		(string, string) Pair(CEngagement e)
		{
			int battle = BattleOf(e.Number);
			string x = CampCountries(battle, 1).FirstOrDefault() ?? "", y = CampCountries(battle, 2).FirstOrDefault() ?? "";
			return string.CompareOrdinal(x, y) < 0 ? (x, y) : (y, x);
		}
		var groups = new List<(string, string, List<CEngagement>)>();
		foreach (var group in land.GroupBy(Pair))
		{
			var current = new List<CEngagement>();
			foreach (var e in group.OrderBy(e => e.Start))
			{
				if (current.Count > 0 && e.Start - current.Max(c => c.End) > 60 * 24)
				{
					groups.Add((group.Key.Item1, group.Key.Item2, current));
					current = new();
				}
				current.Add(e);
			}
			groups.Add((group.Key.Item1, group.Key.Item2, current));
		}
		int Battles(List<CEngagement> c) => c.Select(e => BattleOf(e.Number)).Distinct().Count();
		// A campaign: ten battles, or a quarter of the war's land battles - so a big war's sideshows are counted and not
		// listed, and a small war's fighting is a campaign too.
		int all = land.Select(e => BattleOf(e.Number)).Distinct().Count();
		bool Counts(List<CEngagement> c) => Battles(c) >= 10 || Battles(c) * 4 >= all;
		smaller = groups.Count(g => !Counts(g.Item3));
		if (_campaigns.TryGetValue(war, out var known))
		{
			return known;
		}
		var kept = groups.Where(g => Counts(g.Item3)).OrderBy(g => g.Item3[0].Start).ToList();
		// Named after whose land it was fought on - the country with most cores among its battles' provinces, an engagement
		// a vote - else the country that defended most of them.
		string Whose(List<CEngagement> c)
		{
			var cores = c.SelectMany(e => e.Province > 0 && e.Province < State.Provinces.Count ? State.Province(e.Province).Cores.Select(t => t.Value) : Enumerable.Empty<string>())
				.GroupBy(t => t).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault()?.Key;
			return cores ?? c.Select(e => CampCountries(BattleOf(e.Number), 2).FirstOrDefault() ?? "").GroupBy(t => t).OrderByDescending(g => g.Count()).First().Key;
		}
		var names = kept.Select(g => Words.Text("WIKI_CAMPAIGN", "$ADJ$ campaign", ("ADJ", Adjective(Whose(g.Item3))))).ToList();
		var list = new List<CWikiCampaign>();
		for (int i = 0; i < kept.Count; i++)
		{
			var c = kept[i].Item3;
			string display = names.Count(n => n == names[i]) > 1
				? $"{names[i]} ({Province(c.GroupBy(e => e.Province).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key)})" : names[i];
			list.Add(new CWikiCampaign
			{
				Id = BattleOf(c[0].Number), War = war, First = kept[i].Item1, Second = kept[i].Item2, Engagements = c, Name = names[i], Display = display,
				Battles = c.Select(e => BattleOf(e.Number)).Distinct().ToList(),
			});
		}
		_campaigns[war] = list;
		return list;
	}

	/// <summary>
	/// Each country's side in a war - 1 the attackers', 2 the defenders' - as the record told them joining, and the game's
	/// own sides for one under way as the record began.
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
			foreach (var tag in State.Wars[war - 1].Attackers)
			{
				sides.TryAdd(tag.Value, 1);
			}
			foreach (var tag in State.Wars[war - 1].Defenders)
			{
				sides.TryAdd(tag.Value, 2);
			}
		}
		return sides;
	}

	private readonly Dictionary<int, Dictionary<string, CWikiLosses>> _warLosses = new();

	/// <summary>
	/// What each country lost in a war: men, air strength and bombing in its engagements, warships sunk in them, convoy
	/// ships lost to its raids.
	/// </summary>
	public Dictionary<string, CWikiLosses> WarLosses(int war)
	{
		if (_warLosses.TryGetValue(war, out var known))
		{
			return known;
		}
		CPlaythroughTable ended = T("battle_ended"), units = T("battle_unit"), sunk = T("ship_sunk"), raids = T("convoy_raid");
		var losses = new Dictionary<string, CWikiLosses>();
		CWikiLosses Of(string tag) => losses.TryGetValue(tag, out var l) ? l : losses[tag] = new CWikiLosses();
		var inWar = new HashSet<int>();
		foreach (int number in EngagementsOfWar(war))
		{
			inWar.Add(number);
			// By what lost it, whatever the battle: an army's units lose men - to an air attack too - a wing air strength, and a
			// fleet's damage is told by the ships it lost, counted below. An engagement still being fought, what it cost so far.
			var lossRows = units.Where(C(units, "battle"), number)
				.Select(u => (Owner: Text(units[u, C(units, "owner")]), Unit: units[u, C(units, "unit")], Lost: (long)units[u, C(units, "strength_lost")]))
				.Concat(OpenLosses(number).Select(o => (o.Owner, o.Unit, o.Lost)));
			foreach ((string owner, int unitId, long lost) in lossRows)
			{
				CWikiLosses l = Of(owner);
				switch (UnitKind(unitId))
				{
					case EUnitKind.Air:
						l.Air += lost;
						break;
					case EUnitKind.Navy:
						break;
					default:
						l.Men += Men(lost);
						break;
				}
			}
		}
		for (int row = 0; row < sunk.Count; row++)
		{
			if (inWar.Contains(sunk[row, C(sunk, "battle")]))
			{
				Of(Text(sunk[row, C(sunk, "owner")])).Ships++;
			}
		}
		foreach (int row in raids.Where(C(raids, "war"), war))
		{
			Of(Text(raids[row, C(raids, "convoy")])).Convoy += raids[row, C(raids, "escorts_before")] - raids[row, C(raids, "escorts_after")]
				+ raids[row, C(raids, "transports_before")] - raids[row, C(raids, "transports_after")];
		}
		_warLosses[war] = losses;
		return losses;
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
			if (State.Wars[war - 1].Attackers.Any(t => t.Value == tag))
			{
				wars.TryAdd(war, (1, -1, -1));
			}
			else if (State.Wars[war - 1].Defenders.Any(t => t.Value == tag))
			{
				wars.TryAdd(war, (2, -1, -1));
			}
		}
		return wars.Select(p => (p.Key, p.Value.Side, p.Value.Joined, p.Value.Left)).OrderBy(p => p.Key).ToList();
	}

	/// <summary>
	/// Strength lost by cause - in battle, to attrition, to air attack, in transports, when shattered - by the units a filter
	/// keeps, of the countries given, in the months from one hour to another. Each row is written at a month's turn and is
	/// that month's: a row counts where the month it closes falls between the hours.
	/// </summary>
	public Dictionary<ELossCause, long> LossesByCause(IEnumerable<string> owners, long from, long to, Func<int, bool> keep)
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
				if (closes >= from - 31 * CGameState.HoursPerDay && closes <= to && keep(losses[row, C(losses, "unit")]))
				{
					var cause = (ELossCause)losses[row, C(losses, "cause")];
					byCause[cause] = byCause.GetValueOrDefault(cause) + losses[row, C(losses, "strength")];
				}
			}
		}
		return byCause;
	}

	private double _kmPerPixel;

	/// <summary>
	/// The distance between two provinces' centres in kilometres, roughly: the map's width taken as the earth's girth at the
	/// equator, so a measure of the road, not a surveyor's.
	/// </summary>
	public double Km(int from, int to)
	{
		if (from <= 0 || to <= 0 || from >= State.Provinces.Count || to >= State.Provinces.Count)
		{
			return 0;
		}
		if (_kmPerPixel == 0)
		{
			int width = 1;
			for (int p = 1; p < State.Provinces.Count; p++)
			{
				width = Math.Max(width, State.Province(p).CentreX);
			}
			_kmPerPixel = 40075.0 / width;
		}
		var a = State.Province(from);
		var b = State.Province(to);
		double dx = a.CentreX - b.CentreX, dy = a.CentreY - b.CentreY;
		return Math.Sqrt(dx * dx + dy * dy) * _kmPerPixel;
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

	/// <summary>Every division's road in kilometres, read once: for the division that marched the furthest.</summary>
	public Dictionary<int, double> DivisionKm()
	{
		if (_divisionKm is null)
		{
			_divisionKm = new();
			CPlaythroughTable moved = T("unit_moved"), created = T("unit_created");
			var last = new Dictionary<int, int>();
			for (int row = 0; row < created.Count; row++)
			{
				if ((EUnitKind)created[row, C(created, "kind")] == EUnitKind.Division)
				{
					last[created[row, C(created, "unit")]] = created[row, C(created, "province")];
				}
			}
			for (int row = 0; row < moved.Count; row++)
			{
				int unit = moved[row, C(moved, "unit")];
				if (last.TryGetValue(unit, out int was))
				{
					int to = moved[row, C(moved, "province")];
					_divisionKm[unit] = _divisionKm.GetValueOrDefault(unit) + Km(was, to);
					last[unit] = to;
				}
			}
		}
		return _divisionKm;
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
		_ => Words.Text("WIKI_CAUSE_OTHER", "otherwise"),
	};

	private Dictionary<(string Technology, int Level), string>? _firstTo;

	/// <summary>
	/// The technology levels a country was the first in the world to research, in the order it did: the first row the
	/// record holds for each technology and level, a country's starting levels aside (they are not research).
	/// </summary>
	public List<(string Technology, int Level)> FirstsOf(string tag)
	{
		if (_firstTo is null)
		{
			_firstTo = new();
			CPlaythroughTable tech = T("technology");
			long start = Began + CGameState.HoursPerDay;
			for (int row = 0; row < tech.Count; row++)
			{
				if (tech.Hours[row] >= start)
				{
					_firstTo.TryAdd((Text(tech[row, C(tech, "technology")]), tech[row, C(tech, "level")]), Text(tech[row, C(tech, "country")]));
				}
			}
		}
		return _firstTo.Where(p => p.Value == tag).Select(p => p.Key).ToList();
	}

	/// <summary>A war's engagements, those still being fought among them, in the order they began.</summary>
	public List<int> EngagementsOfWar(int war)
	{
		Build();
		return _engagements!.Values.Where(e => e.War == war).OrderBy(e => e.Start).Select(e => e.Number).ToList();
	}

	/// <summary>The campaign a battle was fought in, or null for one of no campaign's.</summary>
	public CWikiCampaign? CampaignOf(int battle)
	{
		int war = Eng(battle).War;
		return war == 0 ? null : Campaigns(war, out _).FirstOrDefault(c => c.Battles.Contains(battle));
	}

	/// <summary>A campaign by its id, in whichever war it was: null where none has it.</summary>
	public CWikiCampaign? Campaign(int id)
	{
		if (!IsEngagement(id))
		{
			return null;
		}
		int war = Eng(id).War;
		return war == 0 ? null : Campaigns(war, out _).FirstOrDefault(c => c.Id == id);
	}

	/// <summary>The war a number names: its name as the game says it.</summary>
	public string WarName(int war) => war >= 1 && war <= State.Wars.Count ? Screens.CWarText.Name(Words.Game, State.Wars[war - 1]) : $"#{war}";

	/// <summary>
	/// Whether an event has a title its window would show as words: one the game declares, whose title the localisation
	/// gives or is written out in the file ("Do you want revolts ?") - not a key nothing localises ("EVTNAME990000"),
	/// which <see cref="EventText"/> would name it by.
	/// </summary>
	public bool EventTitled(int id)
	{
		_eventsById ??= State.Events.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());
		if (!_eventsById.TryGetValue(id, out var fired) || string.IsNullOrWhiteSpace(fired.Title))
		{
			return false;
		}
		return Worded(fired.Title);
	}

	/// <summary>Whether a name is words to show: localised, or written out in words in the file rather than a key such as <c>EVTNAME990000</c>.</summary>
	private bool Worded(string name) => Words.Has(name) || name.Any(char.IsWhiteSpace) || !name.Any(c => c == '_' || char.IsDigit(c));

	/// <summary>
	/// How a country answered an event fired for it at an hour - the first answer the record has to it from that hour
	/// (<c>event_answer</c>): the option's name where the event offered a choice, else null; and what the option did, as
	/// its button's tooltip words it, today, from the country's scope. Null where the record has no answer - one still
	/// open, or fired before the record kept answers.
	/// </summary>
	public (string? Choice, string? Effects)? EventOutcome(int id, string tag, int province, long fired)
	{
		if (Record.TableNamed("event_answer") is not { } answers || Record.Texts.Find(tag) is var code && code == 0)
		{
			return null;
		}
		_eventsById ??= State.Events.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());
		if (!_eventsById.TryGetValue(id, out var shown))
		{
			return null;
		}
		foreach (int row in answers.Where(C(answers, "country"), code))
		{
			if (answers[row, C(answers, "event")] != id || answers.Hours[row] < fired)
			{
				continue;
			}
			int option = answers[row, C(answers, "option")];
			if (option < 0 || option >= shown.Options.Count)
			{
				return null;
			}
			var scope = OpenHOI3.Sim.Script.CEventScope.Start(new CCountryTag(tag), province);
			OpenHOI3.Sim.Script.CEventOption chosen = shown.Options[option];
			string? choice = null;
			if (shown.Options.Count > 1)
			{
				string name = Clean(Events.CEventText.Localise(Words.Game, State, chosen.Name, scope)).TrimEnd('.');
				// Its localised name; else the name as written, where a mod writes words in place of a key ("38 cm Guns(750
				// days)"), as the event window shows it; else its place.
				choice = name.Length > 0 && (name != chosen.Name || Worded(chosen.Name)) ? name
					: Words.Text("WIKI_OPTION_N", "Option $N$", ("N", (option + 1).ToString()));
			}
			// Worded as on the day it was answered: a modifier's "until" counts from then.
			var words = new Script.CScriptWords(Words.Game, State, new CCountryTag(tag)) { Today = DateOf(answers.Hours[row]) };
			string effects = Clean(Script.CEffectText.For(words, chosen.Effects, scope));
			return (choice, effects.Length > 0 ? effects : null);
		}
		return null;
	}

	/// <summary>
	/// An event's text and how it was answered, as one text to open: its text, then "Chosen: Ration the food." and what the
	/// option did. Null where there is nothing to open.
	/// </summary>
	public string? EventDetail(string? body, (string? Choice, string? Effects)? outcome)
	{
		var parts = new List<string>();
		if (body is not null)
		{
			parts.Add(body);
		}
		if (outcome is { } said)
		{
			string answer = said.Choice is not null ? Words.Text("WIKI_EVENT_CHOSEN", "Chosen: $OPTION$.", ("OPTION", said.Choice)) : "";
			string effects = said.Effects ?? "";
			string both = (answer + (answer.Length > 0 && effects.Length > 0 ? "\n" : "") + effects).Trim();
			if (both.Length > 0)
			{
				parts.Add(both);
			}
		}
		return parts.Count > 0 ? string.Join("\n\n", parts) : null;
	}
}
