using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// The playthrough record as OpenHOI3Pedia reads it (<c>docs/mechanics/pedia.md</c>, section 2): its tables, the game's
/// names for what they hold, and battles as an encyclopedia counts them - the game's engagements of one kind at one
/// place, each begun within a week of the last ending (a month at a city), one battle, its sides two camps, those who
/// attacked first and those attacked, whoever attacks in an engagement. A battle is named by its kind and place, and
/// where the record says more, a Siege, a Defence, a Fall or a Liberation; a place that has seen more than one of a name
/// numbers them through the game. Made for one look at a game and kept while the record does not grow.
/// </summary>
public sealed class CPediaRecord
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

	public CPediaRecord(CGameState state, CPediaWords words)
	{
		State = state;
		Words = words;
		Record = state.Playthrough;
		Rows = Record.Rows;
	}

	public CGameState State { get; }
	public CPediaWords Words { get; }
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

	public string Leader(int id) => State.Leaders.TryGetValue(id, out var leader) ? leader.Name : $"#{id}";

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
		return _unitNames.TryGetValue(id, out string? name) && name.Length > 0 ? name : $"#{id}";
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
				: EngagementsOf(battle).Sum(n => units.Where(C(units, "battle"), n).Sum(row => Men(units[row, C(units, "strength_lost")])));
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
			return (Words.Text("OHP_EVENT_N", "Event $N$", ("N", id.ToString())), null);
		}
		var scope = OpenHOI3.Sim.Script.CEventScope.Start(new CCountryTag(tag), province);
		string title = Events.CEventText.Localise(Words.Game, State, fired.Title, scope);
		string body = fired.Description.Length > 0 ? Events.CEventText.Localise(Words.Game, State, fired.Description, scope) : "";
		if (string.IsNullOrWhiteSpace(title))
		{
			title = fired.Title.Length > 0 ? fired.Title : Words.Text("OHP_EVENT_N", "Event $N$", ("N", id.ToString()));
		}
		return (Clean(title), body.Length > 0 && body != fired.Description ? Clean(body) : null);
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
		var lastOfPlace = new Dictionary<string, (int Battle, long End)>();
		var battlesOfPlace = new Dictionary<string, List<int>>();
		for (int row = 0; row < started.Count; row++)
		{
			int number = started[row, C(started, "battle")];
			var kind = (ECombatKind)started[row, C(started, "kind")];
			int province = started[row, C(started, "province")];
			bool over = ends.TryGetValue(number, out int e);
			var engagement = new CEngagement(number, kind, province, started.Hours[row], over ? ended.Hours[e] : State.TotalHours,
				over ? ended[e, C(ended, "winner")] : 0, over ? ended[e, C(ended, "war")] : 0,
				over ? ended[e, C(ended, "attacker_leader")] : 0, over ? ended[e, C(ended, "defender_leader")] : 0,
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
				&& !(kind == ECombatKind.Land && ControlOf(province).Any(c => c.Hour > last.End && c.Hour < engagement.Start)))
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
					: Words.Text("OHP_NUMBERED_BATTLE", "$ORDINAL$ $NAME$", ("ORDINAL", Words.Ordinal(i + 1)), ("NAME", name));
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
		string plain = first.Kind switch
		{
			ECombatKind.Air => Words.Text("OHP_AIR_BATTLE_OVER", "air battle over $PLACE$", ("PLACE", place)),
			ECombatKind.GroundBombing => Words.Has("BOMBING_OF") ? $"{Words.Game("BOMBING_OF")} {place}" : $"bombing of {place}",
			ECombatKind.LandBombing => Words.Text("OHP_AIR_ATTACK_AT", "air attack at $PLACE$", ("PLACE", place)),
			ECombatKind.NavalBombing => Words.Text("OHP_AIR_ATTACK_ON_SHIPPING", "air attack on shipping at $PLACE$", ("PLACE", place)),
			_ => Words.Has("BATTLE_OF") ? $"{Words.Game("BATTLE_OF")} {place}" : $"Battle of {place}",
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
			return Words.Text("OHP_LIBERATION_OF", "Liberation of $PLACE$", ("PLACE", place));
		}
		if (taken.Count > 0 && Victor(battle) == 1 && (capital || province.Points >= 10))
		{
			return Words.Text("OHP_FALL_OF", "Fall of $PLACE$", ("PLACE", place));
		}
		long days = (all[^1].End - first.Start) / CGameState.HoursPerDay;
		double firstCampAttacking = all.Count(e => Camp(e.Number, 1) == 1) / (double)all.Count;
		if (IsCity(first.Province) && days >= 14 && all.Count >= 3 && firstCampAttacking >= 0.75)
		{
			return Words.Text("OHP_SIEGE_OF", "Siege of $PLACE$", ("PLACE", place));
		}
		int decided = all.Count(e => e.Winner != 0);
		int held = all.Count(e => e.Winner != 0 && Camp(e.Number, e.Winner) == 2);
		if (all.Count >= 5 && decided > 0 && held >= 0.8 * decided)
		{
			return Words.Text("OHP_DEFENCE_OF", "Defence of $PLACE$", ("PLACE", place));
		}
		return plain;
	}

	// ---- Campaigns -------------------------------------------------------------------------------------------------

	private readonly Dictionary<int, List<CPediaCampaign>> _campaigns = new();

	/// <summary>
	/// A war's campaigns of ten battles or more, in the order they began: its land battles by the two leading enemies of
	/// each - the first country of each camp - split where sixty days pass without a battle between them, named after the
	/// country that defended most of them. <paramref name="smaller"/> is how many sideshows of fewer were left out.
	/// </summary>
	public List<CPediaCampaign> Campaigns(int war, out int smaller)
	{
		CPlaythroughTable ended = T("battle_ended");
		var land = ended.Where(C(ended, "war"), war).Select(row => Eng(ended[row, C(ended, "battle")]))
			.Where(e => e.Kind == ECombatKind.Land).OrderBy(e => e.Start).ToList();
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
		smaller = groups.Count(g => Battles(g.Item3) < 10);
		if (_campaigns.TryGetValue(war, out var known))
		{
			return known;
		}
		var kept = groups.Where(g => Battles(g.Item3) >= 10).OrderBy(g => g.Item3[0].Start).ToList();
		string Defender(List<CEngagement> c) => c.Select(e => CampCountries(BattleOf(e.Number), 2).FirstOrDefault() ?? "")
			.GroupBy(t => t).OrderByDescending(g => g.Count()).First().Key;
		var names = kept.Select(g => Words.Text("OHP_CAMPAIGN", "$ADJ$ campaign", ("ADJ", Adjective(Defender(g.Item3))))).ToList();
		var list = new List<CPediaCampaign>();
		for (int i = 0; i < kept.Count; i++)
		{
			var c = kept[i].Item3;
			string display = names.Count(n => n == names[i]) > 1
				? $"{names[i]} ({Province(c.OrderByDescending(e => State.Province(e.Province).Points).First().Province)})" : names[i];
			list.Add(new CPediaCampaign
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

	private readonly Dictionary<int, Dictionary<string, CPediaLosses>> _warLosses = new();

	/// <summary>
	/// What each country lost in a war: men, air strength and bombing in its engagements, warships sunk in them, convoy
	/// ships lost to its raids.
	/// </summary>
	public Dictionary<string, CPediaLosses> WarLosses(int war)
	{
		if (_warLosses.TryGetValue(war, out var known))
		{
			return known;
		}
		CPlaythroughTable ended = T("battle_ended"), units = T("battle_unit"), sunk = T("ship_sunk"), raids = T("convoy_raid");
		var losses = new Dictionary<string, CPediaLosses>();
		CPediaLosses Of(string tag) => losses.TryGetValue(tag, out var l) ? l : losses[tag] = new CPediaLosses();
		var inWar = new HashSet<int>();
		foreach (int row in ended.Where(C(ended, "war"), war))
		{
			int number = ended[row, C(ended, "battle")];
			inWar.Add(number);
			var kind = Eng(number).Kind;
			foreach (int u in units.Where(C(units, "battle"), number))
			{
				CPediaLosses l = Of(Text(units[u, C(units, "owner")]));
				long lost = units[u, C(units, "strength_lost")];
				switch (kind)
				{
					case ECombatKind.Land:
						l.Men += Men(lost);
						break;
					case ECombatKind.Air:
						l.Air += lost;
						break;
					case ECombatKind.Naval:
						break;
					default:
						l.Bombing += lost;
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

	/// <summary>A campaign by its id, in whichever war it was: null where none has it.</summary>
	public CPediaCampaign? Campaign(int id)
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
}
