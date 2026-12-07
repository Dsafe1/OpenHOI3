using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The record book (<c>docs/mechanics/wiki.md</c>, section 4, *The record book*): every commander's, unit's and country's
/// battles as bouts (<see cref="CWikiBout"/>), counted by the rules their own pages count them by, and what is made of
/// them - careers year by year, the year's leaders, streaks, milestones, rivals and the last win of one country over
/// another. Derived from the record alone and made once for a reading of it (<see cref="CWikiRecord.Book"/>); the save
/// gains nothing.
/// </summary>
public sealed class CWikiRecordBook
{
	/// <summary>The groups units are compared within: armies' units, fleets, air units.</summary>
	public const int LandUnits = 0, Fleets = 1, AirUnits = 2;

	public CWikiRecordBook(CWikiRecord r)
	{
		R = r;
	}

	public CWikiRecord R { get; }

	private Dictionary<int, int>? _victors;

	/// <summary>A battle's victor (<see cref="CWikiRecord.Victor"/>), asked once.</summary>
	public int Victor(int battle)
	{
		_victors ??= new Dictionary<int, int>();
		if (!_victors.TryGetValue(battle, out int victor))
		{
			_victors[battle] = victor = R.Victor(battle);
		}
		return victor;
	}

	/// <summary>The year a battle is counted in: the year it began.</summary>
	public int YearOf(int battle) => CWikiRecord.DateOf(R.Eng(battle).Start).Year;

	private CWikiBout Bout(int battle, int camp)
	{
		int victor = Victor(battle);
		// A battle's end and whether it is over, asked once: a battle has a bout for each unit and commander in it.
		if (!_ends.TryGetValue(battle, out var end))
		{
			_ends[battle] = end = (R.BattleEnd(battle), R.BattleOver(battle));
		}
		return new CWikiBout
		{
			Battle = battle, Camp = camp, Start = R.Eng(battle).Start, End = end.End, Over = end.Over,
			Result = victor == 0 ? 0 : victor == camp ? 1 : -1,
		};
	}

	// ---- Commanders ---------------------------------------------------------------------------------------------------

	private Dictionary<int, List<CWikiBout>>? _leaders;
	private Dictionary<int, Dictionary<int, int>>? _leadersIn;

	/// <summary>
	/// Every commander's bouts: the battles of <see cref="CWikiRecord.LeaderBattles"/> - those he led a side in, and those a
	/// unit under him fought in, of his service - with his camp's strength lost and dealt in the land engagements he was in,
	/// as <see cref="CWikiRecord.LeaderInflicted"/> counts them; and each battle's commanders by camp.
	/// </summary>
	private void BuildLeaders()
	{
		if (_leaders is not null)
		{
			return;
		}
		CPlaythroughTable ended = R.T("battle_ended"), fought = R.T("battle_unit");
		// Gathered, then taken in the order of their ids.
		var ids = new HashSet<int>();
		foreach (string column in new[] { "attacker_leader", "defender_leader" })
		{
			int c = CWikiRecord.C(ended, column);
			for (int row = 0; row < ended.Count; row++)
			{
				if (ended[row, c] != 0)
				{
					ids.Add(ended[row, c]);
				}
			}
		}
		int leaderColumn = CWikiRecord.C(fought, "leader");
		for (int row = 0; row < fought.Count; row++)
		{
			if (fought[row, leaderColumn] != 0)
			{
				ids.Add(fought[row, leaderColumn]);
			}
		}
		// Each land engagement's camps' strength dealt and lost, summed once for every commander in it.
		var sums = new Dictionary<(int Engagement, int Camp), (long Dealt, long Lost)>();
		int battleColumn = CWikiRecord.C(fought, "battle");
		int dealtColumn = CWikiRecord.C(fought, "strength_dealt"), lostColumn = CWikiRecord.C(fought, "strength_lost");
		for (int row = 0; row < fought.Count; row++)
		{
			int engagement = fought[row, battleColumn];
			if (!R.IsEngagement(engagement) || R.Eng(engagement).Kind != ECombatKind.Land)
			{
				continue;
			}
			var key = (engagement, R.UnitCamp(fought, row));
			(long dealt, long lost) = sums.GetValueOrDefault(key);
			sums[key] = (dealt + fought[row, dealtColumn], lost + fought[row, lostColumn]);
		}
		var leaders = new Dictionary<int, List<CWikiBout>>();
		var leadersIn = new Dictionary<int, Dictionary<int, int>>();
		foreach (int id in ids.Order())
		{
			var bouts = new List<CWikiBout>();
			foreach ((int battle, var b) in R.LeaderBattles(id))
			{
				CWikiBout bout = Bout(battle, b.Camp);
				foreach (int engagement in b.Engagements)
				{
					if (sums.TryGetValue((engagement, b.Camp), out var s))
					{
						bout.DealtRaw += s.Dealt;
						bout.LostRaw += s.Lost;
					}
				}
				bouts.Add(bout);
				if (!leadersIn.TryGetValue(battle, out var camps))
				{
					leadersIn[battle] = camps = new Dictionary<int, int>();
				}
				camps[id] = b.Camp;
			}
			if (bouts.Count > 0)
			{
				leaders[id] = bouts.OrderBy(x => x.Start).ThenBy(x => x.Battle).ToList();
			}
		}
		_leadersIn = leadersIn;
		_leaders = leaders;
	}

	/// <summary>A commander's bouts, by when each battle began.</summary>
	public IReadOnlyList<CWikiBout> LeaderBouts(int leader)
	{
		BuildLeaders();
		return _leaders!.TryGetValue(leader, out var bouts) ? bouts : Array.Empty<CWikiBout>();
	}

	/// <summary>Every commander with a battle.</summary>
	public IEnumerable<int> Leaders()
	{
		BuildLeaders();
		return _leaders!.Keys;
	}

	/// <summary>The commanders of a battle, each with the camp he fought for.</summary>
	public IReadOnlyDictionary<int, int> LeadersIn(int battle)
	{
		BuildLeaders();
		return _leadersIn!.TryGetValue(battle, out var camps) ? camps : new Dictionary<int, int>();
	}

	/// <summary>A commander's service; an army's for one the game no longer holds.</summary>
	public ELeaderType ServiceOf(int leader) => R.State.Leaders.TryGetValue(leader, out CLeader? l) ? l.Type : ELeaderType.Land;

	// ---- Units --------------------------------------------------------------------------------------------------------

	private Dictionary<int, List<CWikiBout>>? _units;
	private Dictionary<int, Dictionary<int, int>>? _unitsIn;

	/// <summary>
	/// Every unit's bouts, as its page counts its battles: the battles its rows of <c>battle_unit</c> are in, its camp that of
	/// its first row, its strength lost in every kind, and dealt on land alone; and each battle's units by camp.
	/// </summary>
	private void BuildUnits()
	{
		if (_units is not null)
		{
			return;
		}
		CPlaythroughTable fought = R.T("battle_unit");
		var units = new Dictionary<int, Dictionary<int, CWikiBout>>();
		var unitsIn = new Dictionary<int, Dictionary<int, int>>();
		int battleColumn = CWikiRecord.C(fought, "battle"), unitColumn = CWikiRecord.C(fought, "unit");
		int dealtColumn = CWikiRecord.C(fought, "strength_dealt"), lostColumn = CWikiRecord.C(fought, "strength_lost");
		for (int row = 0; row < fought.Count; row++)
		{
			int engagement = fought[row, battleColumn];
			if (!R.IsEngagement(engagement))
			{
				continue;
			}
			int unit = fought[row, unitColumn];
			int battle = R.BattleOf(engagement);
			if (!units.TryGetValue(unit, out var mine))
			{
				units[unit] = mine = new Dictionary<int, CWikiBout>();
			}
			if (!mine.TryGetValue(battle, out CWikiBout? bout))
			{
				mine[battle] = bout = Bout(battle, R.UnitCamp(fought, row));
				if (!unitsIn.TryGetValue(battle, out var camps))
				{
					unitsIn[battle] = camps = new Dictionary<int, int>();
				}
				camps[unit] = bout.Camp;
			}
			bout.LostRaw += fought[row, lostColumn];
			if (R.Eng(engagement).Kind == ECombatKind.Land)
			{
				bout.DealtRaw += fought[row, dealtColumn];
			}
		}
		_unitsIn = unitsIn;
		_units = units.ToDictionary(p => p.Key, p => p.Value.Values.OrderBy(x => x.Start).ThenBy(x => x.Battle).ToList());
	}

	/// <summary>A unit's bouts, by when each battle began.</summary>
	public IReadOnlyList<CWikiBout> UnitBouts(int unit)
	{
		BuildUnits();
		return _units!.TryGetValue(unit, out var bouts) ? bouts : Array.Empty<CWikiBout>();
	}

	/// <summary>Every unit with a battle.</summary>
	public IEnumerable<int> Units()
	{
		BuildUnits();
		return _units!.Keys;
	}

	/// <summary>The units of a battle, each with the camp it fought for.</summary>
	public IReadOnlyDictionary<int, int> UnitsIn(int battle)
	{
		BuildUnits();
		return _unitsIn!.TryGetValue(battle, out var camps) ? camps : new Dictionary<int, int>();
	}

	/// <summary>The group a unit is compared within: <see cref="Fleets"/>, <see cref="AirUnits"/>, else <see cref="LandUnits"/>.</summary>
	public int GroupOf(int unit) => R.UnitKind(unit) switch { EUnitKind.Navy => Fleets, EUnitKind.Air => AirUnits, _ => LandUnits };

	// ---- Countries ----------------------------------------------------------------------------------------------------

	private Dictionary<string, List<CWikiBout>>? _countries;

	/// <summary>
	/// Every country's bouts: each battle it stood in one camp of (<see cref="CWikiRecord.CampCountries"/>), one in both
	/// left out as its enemies' table leaves it, with the men it lost and the men the other camp lost
	/// (<see cref="CWikiRecord.MenLostIn"/>), a battle still being fought counting what it has cost so far.
	/// </summary>
	private void BuildCountries()
	{
		if (_countries is not null)
		{
			return;
		}
		var countries = new Dictionary<string, List<CWikiBout>>();
		foreach (int battle in R.AllBattles())
		{
			List<string> one = R.CampCountries(battle, 1), two = R.CampCountries(battle, 2);
			IReadOnlyList<int> engagements = R.EngagementsOf(battle);
			// Strength summed exact over the battle's engagements and a camp's countries, rounded to men once.
			long Strength(string tag) => engagements.Sum(n => R.StrengthLostIn(n, tag));
			long strength1 = one.Sum(Strength), strength2 = two.Sum(Strength);
			foreach ((List<string> camp, List<string> other, int number) in new[] { (one, two, 1), (two, one, 2) })
			{
				foreach (string tag in camp)
				{
					if (other.Contains(tag))
					{
						continue;
					}
					CWikiBout bout = Bout(battle, number);
					bout.LostRaw = Strength(tag);
					bout.EnemyRaw = number == 1 ? strength2 : strength1;
					bout.MenLost = CWikiRecord.Men(bout.LostRaw);
					bout.EnemyMen = CWikiRecord.Men(bout.EnemyRaw);
					if (!countries.TryGetValue(tag, out var list))
					{
						countries[tag] = list = new List<CWikiBout>();
					}
					list.Add(bout);
				}
			}
		}
		foreach (var list in countries.Values)
		{
			list.Sort((x, y) => x.Start != y.Start ? x.Start.CompareTo(y.Start) : x.Battle.CompareTo(y.Battle));
		}
		_countries = countries;
	}

	/// <summary>A country's bouts, by when each battle began.</summary>
	public IReadOnlyList<CWikiBout> CountryBouts(string tag)
	{
		BuildCountries();
		return _countries!.TryGetValue(tag, out var bouts) ? bouts : Array.Empty<CWikiBout>();
	}

	/// <summary>Every country with a battle.</summary>
	public IEnumerable<string> Countries()
	{
		BuildCountries();
		return _countries!.Keys;
	}

	// ---- Careers year by year -----------------------------------------------------------------------------------------

	/// <summary>
	/// A commander's years: the battles begun in each, won and lost, and his camp's men lost and enemy's men lost in his
	/// land engagements - each year's figures summed exact and rounded once, as his page's sentence rounds its whole.
	/// </summary>
	public List<CWikiCareerYear> LeaderYears(int leader) => Years(LeaderBouts(leader),
		bouts => (CWikiRecord.Men(bouts.Sum(b => b.LostRaw)), CWikiRecord.Men(CWikiRecord.Dealt(bouts.Sum(b => b.DealtRaw)))));

	/// <summary>
	/// A unit's years: its battles, won and lost, the men it lost in them - an army's unit's alone - and the enemy's men lost
	/// to its fire on land, each battle's dealt taken as its page takes it (<see cref="CWikiRecord.InflictedByBattle"/>).
	/// </summary>
	public List<CWikiCareerYear> UnitYears(int unit)
	{
		bool men = GroupOf(unit) == LandUnits;
		return Years(UnitBouts(unit), bouts => men
			? (CWikiRecord.Men(bouts.Sum(b => b.LostRaw)), CWikiRecord.Men(bouts.Sum(b => CWikiRecord.Dealt(b.DealtRaw))))
			: (0, 0));
	}

	/// <summary>A country's years: its battles, won and lost, the men it lost in them and the men the other camp lost.</summary>
	public List<CWikiCareerYear> CountryYears(string tag) => Years(CountryBouts(tag),
		bouts => (CWikiRecord.Men(bouts.Sum(b => b.LostRaw)), CWikiRecord.Men(bouts.Sum(b => b.EnemyRaw))));

	private List<CWikiCareerYear> Years(IReadOnlyList<CWikiBout> bouts, Func<List<CWikiBout>, (long Lost, long Enemy)> men) =>
		bouts.GroupBy(b => YearOf(b.Battle)).OrderBy(g => g.Key).Select(g =>
		{
			List<CWikiBout> list = g.ToList();
			(long lost, long enemy) = men(list);
			return new CWikiCareerYear
			{
				Year = g.Key, Battles = list.Count, Won = list.Count(b => b.Result > 0), Lost = list.Count(b => b.Result < 0), MenLost = lost, EnemyMen = enemy,
			};
		}).ToList();

	/// <summary>The whole of a career's years, each figure summed exact and rounded once, as a page's total is.</summary>
	public CWikiCareerYear Whole(IReadOnlyList<CWikiBout> bouts, bool leader, bool men)
	{
		long lost = 0, enemy = 0;
		if (leader)
		{
			lost = CWikiRecord.Men(bouts.Sum(b => b.LostRaw));
			enemy = CWikiRecord.Men(CWikiRecord.Dealt(bouts.Sum(b => b.DealtRaw)));
		}
		else if (men)
		{
			lost = CWikiRecord.Men(bouts.Sum(b => b.LostRaw));
			enemy = CWikiRecord.Men(bouts.Sum(b => CWikiRecord.Dealt(b.DealtRaw)));
		}
		return new CWikiCareerYear { Year = 0, Battles = bouts.Count, Won = bouts.Count(b => b.Result > 0), Lost = bouts.Count(b => b.Result < 0), MenLost = lost, EnemyMen = enemy };
	}

	// ---- The year's leaders -------------------------------------------------------------------------------------------

	private readonly Dictionary<char, Dictionary<(int Group, int Year), List<(string Id, CWikiCareerYear Line)>>> _yearLines = new();

	/// <summary>
	/// Every career's line of a year, by kind - 'L' commanders, grouped by service; 'U' units, by <see cref="GroupOf"/>; 'C'
	/// countries, one group - each with its subject's id. A kind's lines are made the first time it is asked for.
	/// </summary>
	public IReadOnlyList<(string Id, CWikiCareerYear Line)> YearLines(char kind, int group, int year)
	{
		if (!_yearLines.TryGetValue(kind, out var lines))
		{
			lines = new Dictionary<(int, int), List<(string, CWikiCareerYear)>>();
			void Add(int g, string id, List<CWikiCareerYear> years)
			{
				foreach (CWikiCareerYear y in years)
				{
					if (!lines.TryGetValue((g, y.Year), out var list))
					{
						lines[(g, y.Year)] = list = new List<(string, CWikiCareerYear)>();
					}
					list.Add((id, y));
				}
			}
			switch (kind)
			{
				case 'L':
					foreach (int leader in Leaders())
					{
						Add((int)ServiceOf(leader), leader.ToString(), LeaderYears(leader));
					}
					break;
				case 'U':
					foreach (int unit in Units())
					{
						Add(GroupOf(unit), unit.ToString(), UnitYears(unit));
					}
					break;
				default:
					foreach (string tag in Countries())
					{
						Add(0, tag, CountryYears(tag));
					}
					break;
			}
			_yearLines[kind] = lines;
		}
		return lines.TryGetValue((group, year), out var found) ? found : new List<(string, CWikiCareerYear)>();
	}

	/// <summary>The most battles, battles won and enemy's men lost any one career of a kind and group had in a year: what bold marks.</summary>
	public (int Battles, int Won, long EnemyMen) Best(char kind, int group, int year)
	{
		var lines = YearLines(kind, group, year);
		return lines.Count == 0 ? (0, 0, 0)
			: (lines.Max(l => l.Line.Battles), lines.Max(l => l.Line.Won), lines.Max(l => l.Line.EnemyMen));
	}

	// ---- Streaks and milestones ---------------------------------------------------------------------------------------

	/// <summary>
	/// The runs of battles won and of battles lost one after another, among the battles over, in the order they ended - the
	/// same hour by when each began, then by number. A battle lost ends a winning run and one won a losing run; one
	/// undecided neither adds to a run nor ends it.
	/// </summary>
	public static List<CWikiStreak> Streaks(IEnumerable<CWikiBout> bouts)
	{
		var order = bouts.Where(b => b.Over).OrderBy(b => b.End).ThenBy(b => b.Start).ThenBy(b => b.Battle).ToList();
		var streaks = new List<CWikiStreak>();
		int sign = 0, length = 0, first = 0, last = 0;
		foreach (CWikiBout b in order)
		{
			if (b.Result == 0)
			{
				continue;
			}
			if (b.Result == sign)
			{
				length++;
				last = b.Battle;
				continue;
			}
			if (sign != 0)
			{
				streaks.Add(new CWikiStreak(sign > 0, length, first, last, b.Battle));
			}
			(sign, length, first, last) = (b.Result, 1, b.Battle, b.Battle);
		}
		if (sign != 0)
		{
			streaks.Add(new CWikiStreak(sign > 0, length, first, last, 0));
		}
		return streaks;
	}

	/// <summary>The counts a milestone is told at: the 25th and 50th, the 100th and each hundredth after.</summary>
	public static bool IsMilestone(int n) => n == 25 || n == 50 || n >= 100 && n % 100 == 0;

	/// <summary>A career's battles in the order they began, the same hour by number: the n-th is its n-th battle.</summary>
	public static List<CWikiBout> InOrderBegun(IEnumerable<CWikiBout> bouts) => bouts.OrderBy(b => b.Start).ThenBy(b => b.Battle).ToList();

	/// <summary>A career's victories in battles over, in the order they ended, as a streak takes them: the n-th is its n-th victory.</summary>
	public static List<CWikiBout> VictoriesInOrder(IEnumerable<CWikiBout> bouts) =>
		bouts.Where(b => b.Over && b.Result > 0).OrderBy(b => b.End).ThenBy(b => b.Start).ThenBy(b => b.Battle).ToList();

	private HashSet<int>? _foughtAt;

	/// <summary>The provinces a battle was fought at.</summary>
	public IReadOnlySet<int> FoughtAt() => _foughtAt ??= R.AllBattles().Select(b => R.Eng(b).Province).ToHashSet();

	// ---- One country against another ----------------------------------------------------------------------------------

	private Dictionary<(string, string), List<(int Battle, string Winner)>>? _pairs;

	/// <summary>
	/// The battles over and decided between two countries that led its camps - the first country of each - in the order they
	/// ended, each with the country that won: what "the first victory since" is read from.
	/// </summary>
	public IReadOnlyList<(int Battle, string Winner)> Decided(string one, string other)
	{
		if (_pairs is null)
		{
			var pairs = new Dictionary<(string, string), List<(int, string)>>();
			foreach (int battle in R.AllBattles().Where(R.BattleOver).OrderBy(R.BattleEnd).ThenBy(b => R.Eng(b).Start).ThenBy(b => b))
			{
				int victor = Victor(battle);
				List<string> a = R.CampCountries(battle, 1), b = R.CampCountries(battle, 2);
				if (victor == 0 || a.Count == 0 || b.Count == 0 || a[0] == b[0])
				{
					continue;
				}
				var key = string.CompareOrdinal(a[0], b[0]) < 0 ? (a[0], b[0]) : (b[0], a[0]);
				if (!pairs.TryGetValue(key, out var list))
				{
					pairs[key] = list = new List<(int, string)>();
				}
				list.Add((battle, victor == 1 ? a[0] : b[0]));
			}
			_pairs = pairs;
		}
		var asked = string.CompareOrdinal(one, other) < 0 ? (one, other) : (other, one);
		return _pairs.TryGetValue(asked, out var found) ? found : new List<(int, string)>();
	}

	/// <summary>Each battle's end and whether it is over, as its bouts take them.</summary>
	private readonly Dictionary<int, (long End, bool Over)> _ends = new();
}
