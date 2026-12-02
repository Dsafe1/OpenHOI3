using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

/// <summary>
/// <c>OpenHOI3.SaveCheck wiki &lt;install&gt; &lt;save.hoi3&gt; &lt;out.json&gt; [war=N]</c>: a prototype of OpenHOI3Pedia's pages,
/// read from an enhanced save's playthrough record (<c>docs/mechanics/playthrough.md</c>) - a war's (the one with the most
/// battles, or the one given), its greatest land battle's, its busiest land commander's and a division of that battle -
/// written as JSON for a mock-up of the window to draw. What each page says, not how it is drawn.
/// <para>
/// A battle here is what an encyclopedia calls one: the game's engagements of one kind at one place, each begun within
/// <see cref="Context.SameBattleHours"/> of the one before ending, are one battle, its sides two camps - who attacked first
/// and who was attacked - whichever side the game puts each in an engagement. A place that has seen more than one battle
/// of a kind numbers them through the game: "First Battle of Pinerolo", "Second Battle of Pinerolo".
/// </para>
/// </summary>
internal static class CWikiDump
{
	private sealed record Engagement(int Number, ECombatKind Kind, int Province, long Start, long End, int Winner, int War,
		int AttackerLeader, int DefenderLeader, long AttackerStrength, long DefenderStrength)
	{
		public int Weather, Temperature, Frozen, Mud, Night, Season, AttackerTheatre, DefenderTheatre, EndWeather, EndTemperature, EndNight;
	}

	private sealed class Context
	{
		/// <summary>An engagement begun within this many hours of the last one at its place ending is the same battle.</summary>
		public const long SameBattleHours = 7 * 24;

		/// <summary>At a city a battle has lulls: an engagement within this many hours is still the same battle.</summary>
		public const long SameCityBattleHours = 30 * 24;

		/// <summary>A city: a province with victory points, or urban ground.</summary>
		public bool IsCity(int province) => State.Province(province) is { } p && (p.Points >= 1 || p.Terrain?.Name == "urban");

		public required CGameState State { get; init; }
		public required CPlaythrough Record { get; init; }
		public required Func<string, string> Localise { get; init; }

		public CPlaythroughTable T(string name) => Record.TableNamed(name)!;

		public int C(CPlaythroughTable table, string column) => table.ColumnOf(column);

		public string Text(int number) => Record.Texts.Text(number);

		public string Date(long hour) => CDate.FromDayNumber((int)(hour / CGameState.HoursPerDay)).ToString();

		public string Country(string tag) => string.IsNullOrEmpty(tag) ? "" : Localise(tag);

		public object CountryRef(string tag) => new { tag, name = Country(tag), adj = Adjective(tag) };

		/// <summary>A country's adjective, as the game's localisation gives it ("French"), its name where it has none.</summary>
		public string Adjective(string tag) => string.IsNullOrEmpty(tag) ? "" : Localise(tag + "_ADJ") is { } adj && adj != tag + "_ADJ" ? adj.Trim() : Country(tag);

		public string Province(int id) => id > 0 && id < State.Provinces.Count ? State.Province(id).Name : $"province {id}";

		public string Leader(int id) => State.Leaders.TryGetValue(id, out var leader) ? leader.Name : $"leader {id}";

		public string UnitName(int id)
		{
			CPlaythroughTable created = T("unit_created");
			List<int> rows = created.Where(C(created, "unit"), id);
			if (rows.Count > 0 && Text(created[rows[0], C(created, "name")]) is { Length: > 0 } name)
			{
				return name;
			}
			return State.Countries.SelectMany(country => country.AllUnits()).FirstOrDefault(unit => unit.Id == id)?.Name ?? $"unit {id}";
		}

		/// <summary>Strength lost in thousandths as men, a strength point a hundred.</summary>
		public static long Men(long strength) => strength / 10;

		// ---- Battles as an encyclopedia counts them -------------------------------------------------------------------

		private Dictionary<int, Engagement>? _engagements;
		private readonly Dictionary<int, int> _battleOf = new();
		private readonly Dictionary<int, List<int>> _battles = new();
		private readonly Dictionary<(int Engagement, int Side), int> _camp = new();
		private readonly Dictionary<int, string> _names = new();
		private readonly Dictionary<int, List<(string Country, int Side)>> _countries = new();

		public Engagement Eng(int number)
		{
			Build();
			return _engagements![number];
		}

		/// <summary>The battle an engagement is part of: the number of its first engagement.</summary>
		public int BattleOf(int engagement)
		{
			Build();
			return _battleOf.GetValueOrDefault(engagement, engagement);
		}

		public IEnumerable<int> AllBattles()
		{
			Build();
			return _battles.Keys;
		}

		public IReadOnlyList<int> EngagementsOf(int battle)
		{
			Build();
			return _battles.TryGetValue(battle, out var list) ? list : new List<int> { battle };
		}

		/// <summary>The camp a side of an engagement fought for: 1 for those who attacked first in its battle, 2 for the others.</summary>
		public int Camp(int engagement, int side)
		{
			Build();
			return _camp.GetValueOrDefault((engagement, side), side);
		}

		/// <summary>A camp's countries over its battle's engagements, in the order they first fought.</summary>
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
			return _names.GetValueOrDefault(BattleOf(engagementOrBattle), $"Battle {engagementOrBattle}");
		}

		private Dictionary<int, List<(long Hour, string From, string To)>>? _control;

		/// <summary>Every change of a province's controller the record holds, by province, in order.</summary>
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

		/// <summary>A battle's outcome for its camps: the last engagement's victor's camp, 0 while it goes on or none won.</summary>
		public int Victor(int battle)
		{
			Engagement last = Eng(EngagementsOf(battle)[^1]);
			return last.Winner == 0 ? 0 : Camp(last.Number, last.Winner);
		}

		private void Build()
		{
			if (_engagements is not null)
			{
				return;
			}
			_engagements = new Dictionary<int, Engagement>();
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
				var engagement = new Engagement(number, kind, province, started.Hours[row], over ? ended.Hours[e] : State.TotalHours,
					over ? ended[e, C(ended, "winner")] : 0, over ? ended[e, C(ended, "war")] : 0,
					over ? ended[e, C(ended, "attacker_leader")] : 0, over ? ended[e, C(ended, "defender_leader")] : 0,
					started[row, C(started, "attacker_strength")], started[row, C(started, "defender_strength")])
				{
					Weather = started[row, C(started, "weather")], Temperature = started[row, C(started, "temperature")],
					Frozen = started[row, C(started, "frozen")], Mud = started[row, C(started, "mud")], Night = started[row, C(started, "night")],
					Season = started[row, C(started, "season")], AttackerTheatre = started[row, C(started, "attacker_theatre")],
					DefenderTheatre = started[row, C(started, "defender_theatre")],
					EndWeather = over ? ended[e, C(ended, "weather")] : 0, EndTemperature = over ? ended[e, C(ended, "temperature")] : 0,
					EndNight = over ? ended[e, C(ended, "night")] : 0,
				};
				_engagements[number] = engagement;

				string place = Stem(kind, province);
				int battle;
				long lull = kind == ECombatKind.Land && IsCity(province) ? SameCityBattleHours : SameBattleHours;
				if (lastOfPlace.TryGetValue(place, out var last) && engagement.Start <= last.End + lull)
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

			// The camps: those on the first engagement's attacking side, and the others; a later engagement's attackers are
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

			// A land battle's name says what kind of fight it was where the record can tell: a long assault on a city is a
			// siege, a city held through every attack a defence. Then the battles of one name at one place are numbered.
			var named = new Dictionary<string, List<int>>();
			foreach ((string place, List<int> battles) in battlesOfPlace)
			{
				foreach (int battle in battles)
				{
					string name = place;
					Engagement first = _engagements[battle];
					if (first.Kind == ECombatKind.Land)
					{
						List<Engagement> all = _battles[battle].Select(n => _engagements[n]).ToList();
						long days = (all[^1].End - first.Start) / CGameState.HoursPerDay;
						double firstCampAttacking = all.Count(e => Camp(e.Number, 1) == 1) / (double)all.Count;
						var province = State.Province(first.Province);
						bool city = IsCity(first.Province);
						// Judged on the game's pace, shorter than history's: HOI3's engagements last days, not weeks.
						int decided = all.Count(e => e.Winner != 0);
						int held = all.Count(e => e.Winner != 0 && Camp(e.Number, e.Winner) == 2);
						// Taken: the province passed to the attackers' camp during the battle or two days after, and they won.
						// A capital or a great city taken falls; a province taken back by a country with a core there is
						// liberated.
						var attackers = new HashSet<string>(CampCountries(battle, 1));
						var taken = ControlOf(first.Province).Where(c => c.Hour >= first.Start && c.Hour <= all[^1].End + 48 && attackers.Contains(c.To)).ToList();
						bool capital = State.Countries.Any(c => c.Capital == first.Province || c.OriginalCapital == first.Province);
						bool liberated = taken.Any(c => province.Cores.Any(core => core.Value == c.To) && !province.Cores.Any(core => core.Value == c.From));
						if (taken.Count > 0 && liberated && province.Points >= 1)
						{
							name = $"Liberation of {Province(first.Province)}";
						}
						else if (taken.Count > 0 && Victor(battle) == 1 && (capital || province.Points >= 10))
						{
							name = $"Fall of {Province(first.Province)}";
						}
						else if (city && days >= 14 && all.Count >= 3 && firstCampAttacking >= 0.75)
						{
							name = $"Siege of {Province(first.Province)}";
						}
						else if (all.Count >= 5 && decided > 0 && held >= 0.8 * decided)
						{
							name = $"Defence of {Province(first.Province)}";
						}
					}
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
					_names[battles[i]] = battles.Count == 1 ? char.ToUpperInvariant(name[0]) + name[1..] : $"{Ordinal(i + 1)} {name}";
				}
			}
		}

		private string Stem(ECombatKind kind, int province) => kind switch
		{
			ECombatKind.Air => $"air battle over {Province(province)}",
			// Ground bombing strikes a province's buildings; land bombing strikes the troops in it (ECombatKind).
			ECombatKind.GroundBombing => $"bombing of {Province(province)}",
			ECombatKind.LandBombing => $"air attack at {Province(province)}",
			ECombatKind.NavalBombing => $"air attack on shipping at {Province(province)}",
			_ => $"Battle of {Province(province)}",
		};

		private static string Ordinal(int n)
		{
			string[] words = { "First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth", "Ninth", "Tenth" };
			if (n <= words.Length)
			{
				return words[n - 1];
			}
			string suffix = (n % 100) is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
			return $"{n}{suffix}";
		}
	}

	public static int Run(string[] args)
	{
		if (args.Length < 4)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck wiki <install folder> <save.hoi3> <out.json> [war=N]");
			return 2;
		}
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		(CGameState state, _) = CSaveLoader.Load(directories, map, localisation, countries, args[2], null, null, warnings.Add);
		var x = new Context { State = state, Record = state.Playthrough, Localise = localisation.Localise };
		CPlaythroughTable ended = x.T("battle_ended");
		int eWar = x.C(ended, "war");

		int war = args.FirstOrDefault(a => a.StartsWith("war=", StringComparison.Ordinal)) is { } given && int.TryParse(given[4..], out int n)
			? n
			: Enumerable.Range(0, ended.Count).Where(row => ended[row, eWar] != 0).GroupBy(row => ended[row, eWar])
				.OrderByDescending(group => group.Count()).First().Key;
		object warPage = War(x, war, out int greatest, out int commander);
		object battlePage = Battle(x, greatest, out int division);
		object leaderPage = Leader(x, commander);
		object unitPage = Unit(x, division);
		string tag = x.Text(x.T("war_started")[x.T("war_started").Where(x.C(x.T("war_started"), "war"), war).FirstOrDefault(0), x.C(x.T("war_started"), "attacker")]);
		object countryPage = Country(x, string.IsNullOrEmpty(tag) ? "GER" : tag);
		// How the names came out over the whole game: each kind of name, how many, and a few of them.
		string[] ordinals = { "First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth", "Ninth", "Tenth" };
		var names = x.AllBattles().Select(x.BattleName)
			.GroupBy(name => string.Join(" ", name.Split(' ').SkipWhile(w => ordinals.Contains(w) || char.IsDigit(w[0])).Take(2)).ToLowerInvariant())
			.ToDictionary(g => g.Key, g => new { count = g.Count(), examples = g.Take(4).ToList() });
		// The longest land battles, with what the siege and defence rules test.
		foreach (int b in x.AllBattles().Where(b => x.Eng(b).Kind == ECombatKind.Land)
			.OrderByDescending(b => x.Eng(x.EngagementsOf(b)[^1]).End - x.Eng(b).Start).Take(12))
		{
			var all = x.EngagementsOf(b).Select(x.Eng).ToList();
			var p = x.State.Province(all[0].Province);
			Console.WriteLine($"  {x.BattleName(b)}: {(all[^1].End - all[0].Start) / 24} days, {all.Count} engagements, " +
				$"first camp attacking {all.Count(e => x.Camp(e.Number, 1) == 1)}/{all.Count}, VP {p.Points}, terrain {p.Terrain?.Name}, " +
				$"defender won {all.Count(e => e.Winner != 0 && x.Camp(e.Number, e.Winner) == 2)}");
		}
		var pages = new { names, generated_from = Path.GetFileName(args[2]), date = state.Date.ToString(), war = warPage, battle = battlePage, leader = leaderPage, unit = unitPage, country = countryPage };
		File.WriteAllText(args[3], JsonSerializer.Serialize(pages, new JsonSerializerOptions { WriteIndented = true }));
		Console.WriteLine($"war {war}, battle {greatest}, leader {commander}, unit {division} written to {args[3]}");
		return 0;
	}

	private static object War(Context x, int war, out int greatest, out int busiest)
	{
		CPlaythroughTable started = x.T("war_started"), sides = x.T("war_side"), endedWar = x.T("war_ended"), ended = x.T("battle_ended");
		CPlaythroughTable units = x.T("battle_unit"), sunk = x.T("ship_sunk"), raids = x.T("convoy_raid");
		int startRow = started.Where(x.C(started, "war"), war).FirstOrDefault(-1);
		string name = war >= 1 && war <= x.State.Wars.Count ? CWarText.Name(x.Localise, x.State.Wars[war - 1]) : $"war {war}";

		// The sides: who joined which, when, and left.
		var members = new Dictionary<string, (int Side, long Joined, long Left)>();
		foreach (int row in sides.Where(x.C(sides, "war"), war))
		{
			string tag = x.Text(sides[row, x.C(sides, "country")]);
			int side = sides[row, x.C(sides, "attacking")] == 1 ? 1 : 2;
			bool joined = sides[row, x.C(sides, "joined")] == 1;
			(int Side, long Joined, long Left) was = members.GetValueOrDefault(tag, (side, -1L, -1L));
			members[tag] = joined ? (side, was.Joined < 0 ? sides.Hours[row] : was.Joined, -1) : (was.Side, was.Joined, sides.Hours[row]);
		}

		// The war's engagements, each country's losses in them, and each battle's men lost by camp.
		List<int> engagements = ended.Where(x.C(ended, "war"), war).Select(row => ended[row, x.C(ended, "battle")]).ToList();
		var inWar = new HashSet<int>(engagements);
		var losses = new Dictionary<string, (long Men, int Ships, long Air, long Bombing, int ConvoyShips)>();
		var battleMen = new Dictionary<int, (long A, long B)>();
		var led = new Dictionary<int, HashSet<int>>();
		foreach (int engagement in engagements)
		{
			Engagement e = x.Eng(engagement);
			int battle = x.BattleOf(engagement);
			foreach (int leader in new[] { e.AttackerLeader, e.DefenderLeader }.Where(l => l != 0))
			{
				if (!led.TryGetValue(leader, out var set))
				{
					led[leader] = set = new HashSet<int>();
				}
				set.Add(battle);
			}
			foreach (int row in units.Where(x.C(units, "battle"), engagement))
			{
				string tag = x.Text(units[row, x.C(units, "owner")]);
				long lost = units[row, x.C(units, "strength_lost")];
				var was = losses.GetValueOrDefault(tag);
				losses[tag] = e.Kind switch
				{
					ECombatKind.Land => (was.Men + Context.Men(lost), was.Ships, was.Air, was.Bombing, was.ConvoyShips),
					ECombatKind.Air => (was.Men, was.Ships, was.Air + lost, was.Bombing, was.ConvoyShips),
					ECombatKind.Naval => was,
					_ => (was.Men, was.Ships, was.Air, was.Bombing + lost, was.ConvoyShips),
				};
				if (e.Kind == ECombatKind.Land)
				{
					var men = battleMen.GetValueOrDefault(battle);
					battleMen[battle] = x.Camp(engagement, units[row, x.C(units, "side")]) == 1
						? (men.A + Context.Men(lost), men.B) : (men.A, men.B + Context.Men(lost));
				}
			}
		}
		for (int row = 0; row < sunk.Count; row++)
		{
			if (inWar.Contains(sunk[row, x.C(sunk, "battle")]))
			{
				string tag = x.Text(sunk[row, x.C(sunk, "owner")]);
				var was = losses.GetValueOrDefault(tag);
				losses[tag] = (was.Men, was.Ships + 1, was.Air, was.Bombing, was.ConvoyShips);
			}
		}
		foreach (int row in raids.Where(x.C(raids, "war"), war))
		{
			string tag = x.Text(raids[row, x.C(raids, "convoy")]);
			int lostShips = raids[row, x.C(raids, "escorts_before")] - raids[row, x.C(raids, "escorts_after")]
				+ raids[row, x.C(raids, "transports_before")] - raids[row, x.C(raids, "transports_after")];
			var was = losses.GetValueOrDefault(tag);
			losses[tag] = (was.Men, was.Ships, was.Air, was.Bombing, was.ConvoyShips + lostShips);
		}

		// The most active commanders of a side, the first three of each service, so that the army's are not lost under
		// the air force's: air battles are the most of a war's.
		object Commanders(int side) => led
			.Where(pair => x.State.Leaders.TryGetValue(pair.Key, out var l) && l.Country is { } c && members.TryGetValue(c.Value, out var m) && m.Side == side)
			.GroupBy(pair => x.State.Leaders[pair.Key].Type).SelectMany(g => g.OrderByDescending(pair => pair.Value.Count).Take(3))
			.OrderByDescending(pair => pair.Value.Count)
			.Select(pair => new { id = pair.Key, name = x.Leader(pair.Key), country = x.CountryRef(x.State.Leaders[pair.Key].Country!.Value.Value),
				service = x.State.Leaders[pair.Key].Type.ToString(), battles = pair.Value.Count })
			.ToList();

		object Side(int side)
		{
			var casualties = members.Where(pair => pair.Value.Side == side)
				.Select(pair => (pair.Key, Loss: losses.GetValueOrDefault(pair.Key)))
				.OrderByDescending(item => item.Loss.Men).ToList();
			return new
			{
				countries = members.Where(pair => pair.Value.Side == side).OrderBy(pair => pair.Value.Joined)
					.Select(pair => new { country = x.CountryRef(pair.Key), joined = pair.Value.Joined < 0 ? null : x.Date(pair.Value.Joined), left = pair.Value.Left < 0 ? null : x.Date(pair.Value.Left) })
					.ToList(),
				commanders = Commanders(side),
				casualties = casualties.Select(item => new { country = x.CountryRef(item.Key), men = item.Loss.Men, ships_sunk = item.Loss.Ships,
					aircraft_strength = item.Loss.Air / 1000, bombing_strength = item.Loss.Bombing / 1000, convoy_ships = item.Loss.ConvoyShips }).ToList(),
				total = new { men = casualties.Sum(c => c.Loss.Men), ships_sunk = casualties.Sum(c => c.Loss.Ships), aircraft_strength = casualties.Sum(c => c.Loss.Air) / 1000,
					bombing_strength = casualties.Sum(c => c.Loss.Bombing) / 1000, convoy_ships = casualties.Sum(c => c.Loss.ConvoyShips) },
			};
		}

		var ranked = battleMen.OrderByDescending(pair => pair.Value.A + pair.Value.B).ToList();
		greatest = ranked[0].Key;
		// Enough for the war's story month by month (its three greatest each month); a table shows the first ten.
		var biggest = ranked.Take(400).Select(pair =>
		{
			IReadOnlyList<int> list = x.EngagementsOf(pair.Key);
			int victor = x.Victor(pair.Key);
			return new
			{
				battle = pair.Key,
				name = x.BattleName(pair.Key),
				started = x.Date(x.Eng(list[0]).Start),
				ended = x.Date(x.Eng(list[^1]).End),
				engagements = list.Count,
				attackers = x.CampCountries(pair.Key, 1).Select(x.CountryRef).ToList(),
				defenders = x.CampCountries(pair.Key, 2).Select(x.CountryRef).ToList(),
				result = victor == 1 ? "attackers" : victor == 2 ? "defenders" : "none",
				attacker_men = pair.Value.A,
				defender_men = pair.Value.B,
			};
		}).ToList();

		// The busiest land commander, for the mock-up's commander page.
		busiest = led.Where(pair => pair.Value.Any(b => x.Eng(b).Kind == ECombatKind.Land))
			.OrderByDescending(pair => pair.Value.Count(b => x.Eng(b).Kind == ECombatKind.Land)).Select(pair => pair.Key).FirstOrDefault();

		var battlesByKind = engagements.Select(x.BattleOf).Distinct().GroupBy(b => x.Eng(b).Kind).ToDictionary(g => g.Key.ToString(), g => g.Count());
		int endRow = endedWar.Where(x.C(endedWar, "war"), war).FirstOrDefault(-1);
		return new
		{
			number = war,
			name,
			started = startRow < 0 ? null : x.Date(started.Hours[startRow]),
			ended = endRow < 0 ? null : x.Date(endedWar.Hours[endRow]),
			battles = battlesByKind,
			engagements = engagements.Count,
			side1 = Side(1),
			side2 = Side(2),
			biggest_battles = biggest,
			campaigns = Campaigns(x, war, members),
			pockets = Pockets(x, war),
		};
	}

	private static object Battle(Context x, int battle, out int division)
	{
		CPlaythroughTable units = x.T("battle_unit");
		IReadOnlyList<int> list = x.EngagementsOf(battle);
		Engagement first = x.Eng(list[0]), last = x.Eng(list[^1]);

		// Each camp's units over the engagements, their losses together.
		var byUnit = new Dictionary<(int Camp, int Unit), (string Owner, long Lost, HashSet<int> In)>();
		foreach (int engagement in list)
		{
			foreach (int row in units.Where(x.C(units, "battle"), engagement))
			{
				int camp = x.Camp(engagement, units[row, x.C(units, "side")]);
				var key = (camp, units[row, x.C(units, "unit")]);
				(string Owner, long Lost, HashSet<int> In) was = byUnit.GetValueOrDefault(key, (x.Text(units[row, x.C(units, "owner")]), 0L, new HashSet<int>()));
				was.In.Add(engagement);
				byUnit[key] = (was.Owner, was.Lost + units[row, x.C(units, "strength_lost")], was.In);
			}
		}
		division = byUnit.OrderByDescending(pair => pair.Value.Lost).Select(pair => pair.Key.Unit).First();

		object Camp(int camp)
		{
			var leaders = list.Select(x.Eng).Select(e => x.Camp(e.Number, 1) == camp ? e.AttackerLeader : e.DefenderLeader).Where(l => l != 0)
				.GroupBy(l => l).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
			return new
			{
				countries = x.CampCountries(battle, camp).Select(x.CountryRef).ToList(),
				commanders = leaders.Select(l => new { id = l, name = x.Leader(l) }).ToList(),
				strength_at_start = (camp == 1 ? first.AttackerStrength : first.DefenderStrength) / 1000,
				men_lost = byUnit.Where(pair => pair.Key.Camp == camp).Sum(pair => Context.Men(pair.Value.Lost)),
				units = byUnit.Where(pair => pair.Key.Camp == camp).OrderByDescending(pair => pair.Value.Lost)
					.Select(pair => new { id = pair.Key.Unit, name = x.UnitName(pair.Key.Unit), country = pair.Value.Owner,
						men_lost = Context.Men(pair.Value.Lost), engagements = pair.Value.In.Count }).ToList(),
			};
		}

		int victor = x.Victor(battle);
		return new
		{
			number = battle,
			name = x.BattleName(battle),
			kind = first.Kind.ToString(),
			province = new { id = first.Province, name = x.Province(first.Province) },
			terrain = x.State.Province(first.Province).Terrain is { } terrain
				? new { name = x.Localise(terrain.Name), attack_percent = terrain.Attack.Raw / 10, defence_percent = terrain.Defence.Raw / 10,
					victory_points = x.State.Province(first.Province).Points }
				: null,
			started = x.Date(first.Start),
			ended = last.Winner == 0 && last.End == x.State.TotalHours ? null : x.Date(last.End),
			days = (last.End - first.Start + CGameState.HoursPerDay - 1) / CGameState.HoursPerDay,
			result = victor == 1 ? "attackers" : victor == 2 ? "defenders" : "none",
			war = first.War,
			weather = new
			{
				sky = x.Localise(Sky(first.Weather)),
				sky_at_end = x.Localise(Sky(last.EndWeather)),
				ground = x.Localise(first.Frozen > 0 ? "WEATHER_FROZEN" : first.Mud > 0 ? "WEATHER_MUDDY" : "WEATHER_DRY"),
				// The codes beside the game's words, for a sentence's own phrasing: the picture 1-7, the ground.
				picture = first.Weather,
				ground_kind = first.Frozen > 0 ? "frozen" : first.Mud > 0 ? "muddy" : "dry",
				night = first.Night == 1,
				temperature = first.Temperature / 1000.0,
				season = first.Season,
				engagements_at_night = list.Count(n => x.Eng(n).Night == 1),
				engagements_in_snow = list.Count(n => x.Eng(n).Weather is 6 or 7),
				engagements_in_rain = list.Count(n => x.Eng(n).Weather is 4 or 5),
				coldest = list.Min(n => x.Eng(n).Temperature) / 1000.0,
				warmest = list.Max(n => x.Eng(n).Temperature) / 1000.0,
			},
			attackers = Camp(1),
			defenders = Camp(2),
			engagements = list.Select(x.Eng).Select(e =>
			{
				long Lost(int camp) => units.Where(x.C(units, "battle"), e.Number).Where(r => x.Camp(e.Number, units[r, x.C(units, "side")]) == camp)
					.Sum(r => Context.Men(units[r, x.C(units, "strength_lost")]));
				return new
				{
					started = x.Date(e.Start),
					ended = x.Date(e.End),
					attacked = x.Camp(e.Number, 1) == 1 ? "attackers" : "defenders",
					result = e.Winner == 0 ? "none" : x.Camp(e.Number, e.Winner) == 1 ? "attackers" : "defenders",
					attacker_men = Lost(1),
					defender_men = Lost(2),
				};
			}).ToList(),
		};
	}

	/// <summary>A weather picture's key in the game's own localisation, as the province view words it.</summary>
	private static string Sky(int picture) => picture switch
	{
		7 => "WEATHER_SNOW_STORM",
		6 => "WEATHER_SNOW",
		5 => "WEATHER_STORM",
		4 => "WEATHER_RAIN",
		3 => "WEATHER_CLOUD",
		2 => "WEATHER_PARTIAL_CLOUD",
		_ => "WEATHER_CLEAR_SKY",
	};

	/// <summary>
	/// A war's campaigns: its land battles' theatres - the defender's, and the attackers' - joined wherever a battle links
	/// two, each such group split where sixty days pass without a battle. Named after the country defending its first
	/// battle ("Polish campaign"), with the group's foremost province where two would share a name. For each, the men each
	/// side fielded in its theatres on the first of each month: land units' strength, a point a hundred men.
	/// </summary>
	private static object Campaigns(Context x, int war, Dictionary<string, (int Side, long Joined, long Left)> members)
	{
		CPlaythroughTable ended = x.T("battle_ended"), countries = x.T("battle_country"), units = x.T("battle_unit"), months = x.T("unit_month"), created = x.T("unit_created");
		List<Engagement> land = ended.Where(x.C(ended, "war"), war).Select(r => x.Eng(ended[r, x.C(ended, "battle")]))
			.Where(e => e.Kind == ECombatKind.Land && e.DefenderTheatre != 0).OrderBy(e => e.Start).ToList();
		var parent = new Dictionary<int, int>();
		int Root(int t) { while (parent.TryGetValue(t, out int p) && p != t) { t = p; } return t; }
		foreach (Engagement e in land)
		{
			parent.TryAdd(e.DefenderTheatre, e.DefenderTheatre);
			if (e.AttackerTheatre != 0)
			{
				parent.TryAdd(e.AttackerTheatre, e.AttackerTheatre);
				int a = Root(e.AttackerTheatre), d = Root(e.DefenderTheatre);
				if (a != d)
				{
					parent[a] = d;
				}
			}
		}
		var campaigns = new List<List<Engagement>>();
		foreach (var group in land.GroupBy(e => Root(e.DefenderTheatre)))
		{
			List<Engagement> current = new();
			foreach (Engagement e in group.OrderBy(e => e.Start))
			{
				if (current.Count > 0 && e.Start - current.Max(c => c.End) > 60 * 24)
				{
					campaigns.Add(current);
					current = new();
				}
				current.Add(e);
			}
			campaigns.Add(current);
		}

		var kind = new Dictionary<int, EUnitKind>();
		for (int row = 0; row < created.Count; row++)
		{
			kind[created[row, x.C(created, "unit")]] = (EUnitKind)created[row, x.C(created, "kind")];
		}
		bool IsLand(int unit) => kind.TryGetValue(unit, out var k) && k is EUnitKind.Division or EUnitKind.Corps or EUnitKind.Army or EUnitKind.ArmyGroup or EUnitKind.Theatre;
		string FirstDefender(Engagement e) => countries.Where(x.C(countries, "battle"), e.Number).Where(r => countries[r, x.C(countries, "side")] == 2)
			.Select(r => x.Text(countries[r, x.C(countries, "country")])).FirstOrDefault() ?? "";

		var made = campaigns.Where(c => c.Count >= 3).Select(c =>
		{
			var theatres = new HashSet<int>(c.SelectMany(e => new[] { e.AttackerTheatre, e.DefenderTheatre }).Where(t => t != 0));
			long from = c.Min(e => e.Start), to = c.Max(e => e.End);
			var lost = new long[3];
			foreach (Engagement e in c)
			{
				foreach (int row in units.Where(x.C(units, "battle"), e.Number))
				{
					if (members.TryGetValue(x.Text(units[row, x.C(units, "owner")]), out var m))
					{
						lost[m.Side] += Context.Men(units[row, x.C(units, "strength_lost")]);
					}
				}
			}
			// Men in its theatres each month, from the month before its first battle to the month after its last.
			var fielded = new SortedDictionary<long, long[]>();
			for (int row = months.FirstAtOrAfter(from - 31 * 24); row < months.Count && months.Hours[row] <= to + 31 * 24; row++)
			{
				int unit = months[row, x.C(months, "unit")];
				if (!theatres.Contains(months[row, x.C(months, "theatre")]) || !IsLand(unit)
					|| !members.TryGetValue(x.Text(months[row, x.C(months, "owner")]), out var m))
				{
					continue;
				}
				if (!fielded.TryGetValue(months.Hours[row], out var sides))
				{
					fielded[months.Hours[row]] = sides = new long[3];
				}
				sides[m.Side] += months[row, x.C(months, "strength")] / 10;
			}
			int top = c.OrderByDescending(e => x.State.Province(e.Province).Points).First().Province;
			string defender = FirstDefender(c[0]);
			return new
			{
				name = $"{x.Adjective(defender)} campaign",
				foremost = x.Province(top),
				started = x.Date(from),
				ended = x.Date(to),
				battles = c.Select(e => x.BattleOf(e.Number)).Distinct().Count(),
				engagements = c.Count,
				first_battle = x.BattleOf(c[0].Number),
				first_battle_name = x.BattleName(c[0].Number),
				opened_by = x.CountryRef(x.CampCountries(x.BattleOf(c[0].Number), 1).FirstOrDefault() ?? ""),
				defender = x.CountryRef(defender),
				men_lost = new { side1 = lost[1], side2 = lost[2] },
				fielded = fielded.Select(pair => new { date = x.Date(pair.Key), side1 = pair.Value[1], side2 = pair.Value[2] }).ToList(),
			};
		}).OrderBy(c => c.started).ToList();
		// Two campaigns of one name are told apart by their foremost province.
		var clash = made.GroupBy(c => c.name).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
		return made.Select(c => new { c.name, display = clash.Contains(c.name) ? $"{c.name} ({c.foremost})" : c.name, c.foremost, c.started, c.ended,
			c.battles, c.engagements, c.first_battle, c.first_battle_name, c.opened_by, c.defender, c.men_lost, c.fielded }).ToList();
	}

	/// <summary>
	/// A war's encirclements: each pocket named after its province of most victory points ("Kiev pocket"), when it
	/// formed and ended, who was trapped and by whom, how many divisions and men it held, how it ended, and the divisions
	/// lost in it with why.
	/// </summary>
	private static object Pockets(Context x, int war)
	{
		CPlaythroughTable started = x.T("pocket_started"), ended = x.T("pocket_ended"), lost = x.T("pocket_unit");
		return started.Where(x.C(started, "war"), war).Select(row =>
		{
			int pocket = started[row, x.C(started, "pocket")];
			int e = ended.Where(x.C(ended, "pocket"), pocket).FirstOrDefault(-1);
			var losses = lost.Where(x.C(lost, "pocket"), pocket);
			return new
			{
				pocket,
				name = $"{x.Province(started[row, x.C(started, "province")])} pocket",
				formed = x.Date(started[row, x.C(started, "formed")]),
				ended = e < 0 ? null : x.Date(ended.Hours[e]),
				days = ((e < 0 ? x.State.TotalHours : ended.Hours[e]) - started[row, x.C(started, "formed")]) / CGameState.HoursPerDay,
				trapped = x.CountryRef(x.Text(started[row, x.C(started, "country")])),
				encircler = x.CountryRef(x.Text(started[row, x.C(started, "encircler")])),
				provinces = started[row, x.C(started, "provinces")],
				divisions = started[row, x.C(started, "divisions")],
				men = started[row, x.C(started, "men")],
				by_sea = started[row, x.C(started, "by_sea")] == 1,
				outcome = e < 0 ? "holding" : ((OpenHOI3.Sim.Playthrough.EPocketEnd)ended[e, x.C(ended, "outcome")]).ToString(),
				divisions_lost = losses.Count,
				lost_why = losses.GroupBy(r => ((EUnitRemoval)lost[r, x.C(lost, "reason")]).ToString()).ToDictionary(g => g.Key, g => g.Count()),
			};
		}).ToList();
	}

	private static object Leader(Context x, int id)
	{
		CPlaythroughTable rank = x.T("leader_rank"), skill = x.T("leader_skill"), traits = x.T("leader_trait"), given = x.T("unit_leader"), ended = x.T("battle_ended");
		x.State.Leaders.TryGetValue(id, out var leader);

		// The battles led, by battle: the engagements led, won and lost, and how the battle ended for the camp led.
		var byBattle = new Dictionary<int, (int Camp, int Led, int Won, int Lost, long First, long Last)>();
		foreach ((string column, int side) in new[] { ("attacker_leader", 1), ("defender_leader", 2) })
		{
			foreach (int row in ended.Where(x.C(ended, column), id))
			{
				Engagement e = x.Eng(ended[row, x.C(ended, "battle")]);
				int battle = x.BattleOf(e.Number);
				int camp = x.Camp(e.Number, side);
				(int Camp, int Led, int Won, int Lost, long First, long Last) was = byBattle.GetValueOrDefault(battle, (camp, 0, 0, 0, long.MaxValue, 0L));
				byBattle[battle] = (was.Camp, was.Led + 1, was.Won + (e.Winner == side ? 1 : 0), was.Lost + (e.Winner != 0 && e.Winner != side ? 1 : 0),
					Math.Min(was.First, e.Start), Math.Max(was.Last, e.End));
			}
		}
		return new
		{
			id,
			name = x.Leader(id),
			country = leader?.Country is { } c ? x.CountryRef(c.Value) : null,
			type = leader?.Type.ToString(),
			rank_now = leader?.Rank,
			skill_now = leader?.Skill,
			picture = leader?.Picture,
			traits_now = leader?.Traits.Select(t => x.Localise(t.Key)).ToList(),
			promotions = rank.Where(x.C(rank, "leader"), id).Select(r => new { date = x.Date(rank.Hours[r]), from = rank[r, x.C(rank, "from")], to = rank[r, x.C(rank, "to")] }).ToList(),
			skill_changes = skill.Where(x.C(skill, "leader"), id).Select(r => new { date = x.Date(skill.Hours[r]), from = skill[r, x.C(skill, "from")], to = skill[r, x.C(skill, "to")] }).ToList(),
			traits_gained = traits.Where(x.C(traits, "leader"), id).Select(r => new { date = x.Date(traits.Hours[r]), trait = x.Localise(x.Text(traits[r, x.C(traits, "trait")])) }).ToList(),
			commands = given.Where(x.C(given, "to"), id).Select(r => new { date = (string?)x.Date(given.Hours[r]), unit = given[r, x.C(given, "unit")], name = x.UnitName(given[r, x.C(given, "unit")]) })
				// A save recorded before the starting leaders were told: the unit commanded now, undated.
				.DefaultIfEmpty(leader?.Unit is { } now ? new { date = (string?)null, unit = now.Id, name = now.Name } : null!).Where(c => c is not null).ToList(),
			battles = byBattle.OrderBy(pair => pair.Value.First).Select(pair => new
			{
				battle = pair.Key,
				name = x.BattleName(pair.Key),
				ended = x.Date(pair.Value.Last),
				kind = x.Eng(pair.Key).Kind.ToString(),
				as_side = pair.Value.Camp == 1 ? "attacker" : "defender",
				engagements_led = pair.Value.Led,
				engagements_won = pair.Value.Won,
				engagements_lost = pair.Value.Lost,
				won = x.Victor(pair.Key) == 0 ? (bool?)null : x.Victor(pair.Key) == pair.Value.Camp,
			}).ToList(),
		};
	}

	/// <summary>
	/// A country's page: who it is now, its figures each month, its army's size each month, and its history - what the
	/// game's message log would have told of it: events and decisions by their titles, wars entered and left, countries
	/// annexed, factions joined, laws and ministers changed, battles won and lost; technology as a count.
	/// </summary>
	private static object Country(Context x, string tag)
	{
		var country = x.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(tag));
		var history = new List<(long Hour, string Kind, string Text, int Link, string Body)>();
		int code = x.Record.Texts.Find(tag);
		CPlaythroughTable events = x.T("event"), decisions = x.T("decision"), sides = x.T("war_side"), annexed = x.T("annexed"), faction = x.T("faction");
		CPlaythroughTable laws = x.T("law"), ministers = x.T("minister"), technology = x.T("technology"), months = x.T("country_month"), unitMonths = x.T("unit_month");
		// An event by its title and its text, worded as its window words them for the country and province it fired in.
		var byId = x.State.Events.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());
		foreach (int row in events.Where(x.C(events, "country"), code))
		{
			int id = events[row, x.C(events, "event")];
			if (!byId.TryGetValue(id, out var fired))
			{
				continue;
			}
			var scope = OpenHOI3.Sim.Script.CEventScope.Start(new OpenHOI3.Sim.Countries.CCountryTag(tag), events[row, x.C(events, "province")]);
			string title = OpenHOI3.Interface.Events.CEventText.Localise(x.Localise, x.State, fired.Title, scope);
			string body = fired.Description.Length > 0 ? OpenHOI3.Interface.Events.CEventText.Localise(x.Localise, x.State, fired.Description, scope) : "";
			if (!string.IsNullOrWhiteSpace(title) && title != fired.Title)
			{
				history.Add((events.Hours[row], "event", title, 0, body == fired.Description ? "" : body));
			}
		}
		foreach (int row in decisions.Where(x.C(decisions, "country"), code))
		{
			// A decision's words are its name's "_title" key, as the decision list shows it.
			string decision = x.Text(decisions[row, x.C(decisions, "decision")]);
			string title = x.Localise(decision + "_title");
			history.Add((decisions.Hours[row], "decision", title != decision + "_title" ? title : decision, 0, ""));
		}
		foreach (int row in sides.Where(x.C(sides, "country"), code))
		{
			int war = sides[row, x.C(sides, "war")];
			string name = war >= 1 && war <= x.State.Wars.Count ? CWarText.Name(x.Localise, x.State.Wars[war - 1]) : $"war {war}";
			history.Add((sides.Hours[row], "war", (sides[row, x.C(sides, "joined")] == 1 ? "Entered the " : "Left the ") + name, war, ""));
		}
		foreach (int row in annexed.Where(x.C(annexed, "by"), code))
		{
			history.Add((annexed.Hours[row], "annexation", "Annexed " + x.Country(x.Text(annexed[row, x.C(annexed, "country")])), 0, ""));
		}
		foreach (int row in annexed.Where(x.C(annexed, "country"), code))
		{
			history.Add((annexed.Hours[row], "annexation", "Annexed by " + x.Country(x.Text(annexed[row, x.C(annexed, "by")])), 0, ""));
		}
		foreach (int row in faction.Where(x.C(faction, "country"), code))
		{
			string to = x.Text(faction[row, x.C(faction, "to")]), from = x.Text(faction[row, x.C(faction, "from")]);
			history.Add((faction.Hours[row], "faction", to.Length > 0 ? "Joined the " + x.Localise(to) : "Left the " + x.Localise(from), 0, ""));
		}
		foreach (int row in laws.Where(x.C(laws, "country"), code))
		{
			history.Add((laws.Hours[row], "law", $"{x.Localise(x.Text(laws[row, x.C(laws, "group")]))}: {x.Localise(x.Text(laws[row, x.C(laws, "law")]))}", 0, ""));
		}
		foreach (int row in ministers.Where(x.C(ministers, "country"), code))
		{
			int id = ministers[row, x.C(ministers, "minister")];
			string who = country is not null && country.Ministers.TryGetValue(id, out var minister) ? minister.Name : $"minister {id}";
			history.Add((ministers.Hours[row], "minister", $"{who} became {x.Localise(x.Text(ministers[row, x.C(ministers, "post")]))}", 0, ""));
		}
		var techByYear = technology.Where(x.C(technology, "country"), code).GroupBy(row => x.Date(technology.Hours[row]).Split('.')[0])
			.ToDictionary(g => g.Key, g => g.Count());

		// Its army each month: land units, men (a strength point a hundred), and the divisions among them.
		var army = unitMonths.Where(x.C(unitMonths, "owner"), code).GroupBy(row => unitMonths.Hours[row]).OrderBy(g => g.Key)
			.Select(g => new { date = x.Date(g.Key), units = g.Count(), men = g.Sum(r => (long)unitMonths[r, x.C(unitMonths, "strength")]) / 10 }).ToList();
		return new
		{
			tag,
			name = x.Country(tag),
			capital = country is null ? null : x.Province(country.Capital),
			faction = country is null || country.Faction.Length == 0 ? null : x.Localise(country.Faction),
			head_of_state = country is null ? null : CLobbyText.HeadOfState(country),
			months = months.Where(x.C(months, "country"), code).Select(r => new { date = x.Date(months.Hours[r]), ic = months[r, x.C(months, "ic")],
				// Manpower in thousands of men, as the game shows it: a unit of it a thousand.
				manpower = months[r, x.C(months, "manpower")] / 1000.0 }).ToList(),
			army,
			technologies_by_year = techByYear,
			history = history.OrderBy(h => h.Hour).Select(h => new { date = x.Date(h.Hour), kind = h.Kind, text = h.Text, war = h.Link, body = h.Body }).ToList(),
		};
	}

	private static object Unit(Context x, int id)
	{
		CPlaythroughTable created = x.T("unit_created"), removed = x.T("unit_removed"), leaders = x.T("unit_leader"), parents = x.T("unit_parent");
		CPlaythroughTable battles = x.T("battle_unit"), months = x.T("unit_month"), moved = x.T("unit_moved"), brigades = x.T("brigade_created");
		int c = created.Where(x.C(created, "unit"), id).FirstOrDefault(-1);
		int r = removed.Where(x.C(removed, "unit"), id).FirstOrDefault(-1);

		// The battles fought, by battle: its first hour in it, its losses over the engagements, how it ended for its camp.
		var byBattle = new Dictionary<int, (int Camp, long First, long Lost)>();
		foreach (int row in battles.Where(x.C(battles, "unit"), id))
		{
			int engagement = battles[row, x.C(battles, "battle")];
			int battle = x.BattleOf(engagement);
			(int Camp, long First, long Lost) was = byBattle.GetValueOrDefault(battle, (x.Camp(engagement, battles[row, x.C(battles, "side")]), x.Eng(engagement).Start, 0L));
			byBattle[battle] = (was.Camp, Math.Min(was.First, x.Eng(engagement).Start), was.Lost + battles[row, x.C(battles, "strength_lost")]);
		}
		return new
		{
			id,
			name = x.UnitName(id),
			owner = c < 0 ? null : x.CountryRef(x.Text(created[c, x.C(created, "owner")])),
			kind = c < 0 ? null : ((EUnitKind)created[c, x.C(created, "kind")]).ToString(),
			first_seen = c < 0 ? null : x.Date(created.Hours[c]),
			// Told as the record began: in service at the start, not raised then.
			at_start = c >= 0 && created.Hours[c] == created.Hours[0],
			raised_in = c < 0 ? null : x.Province(created[c, x.C(created, "province")]),
			brigades = brigades.Where(x.C(brigades, "unit"), id).Select(b => new { id = brigades[b, x.C(brigades, "brigade")],
				type = x.Localise(x.Text(brigades[b, x.C(brigades, "type")])), name = x.Text(brigades[b, x.C(brigades, "name")]) }).ToList(),
			removed = r < 0 ? null : new { date = x.Date(removed.Hours[r]), reason = ((EUnitRemoval)removed[r, x.C(removed, "reason")]).ToString(),
				where = x.Province(removed[r, x.C(removed, "province")]) },
			commanders = leaders.Where(x.C(leaders, "unit"), id).Select(l => new { date = x.Date(leaders.Hours[l]), leader = leaders[l, x.C(leaders, "to")],
				name = leaders[l, x.C(leaders, "to")] == 0 ? null : x.Leader(leaders[l, x.C(leaders, "to")]) }).ToList(),
			under = parents.Where(x.C(parents, "unit"), id).Select(p => new { date = x.Date(parents.Hours[p]), parent = parents[p, x.C(parents, "to")],
				name = parents[p, x.C(parents, "to")] == 0 ? null : x.UnitName(parents[p, x.C(parents, "to")]) }).ToList(),
			battles = byBattle.OrderBy(pair => pair.Value.First).Select(pair => new
			{
				battle = pair.Key,
				name = x.BattleName(pair.Key),
				date = x.Date(pair.Value.First),
				men_lost = Context.Men(pair.Value.Lost),
				won = x.Victor(pair.Key) == 0 ? (bool?)null : x.Victor(pair.Key) == pair.Value.Camp,
			}).ToList(),
			strength_by_month = months.Where(x.C(months, "unit"), id).Select(m => new { date = x.Date(months.Hours[m]), strength = months[m, x.C(months, "strength")] / 1000.0,
				province = x.Province(months[m, x.C(months, "province")]) }).ToList(),
			moves = moved.Where(x.C(moved, "unit"), id).Count,
		};
	}
}
