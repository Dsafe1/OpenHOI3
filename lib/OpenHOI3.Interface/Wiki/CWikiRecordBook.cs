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
		// Every battle not settled as the book is made, whoever has a bout of it: what a book grown from this one looks at
		// again (Grown). Asked now, of the record this book is of - a record read later takes that one's battles over, and
		// it could not be asked then. Not for a past day's record, which is never grown.
		if (!r.Past)
		{
			_unsettled = Unsettled(r, r.AllBattles());
		}
	}

	/// <summary>A book grown from another (<see cref="Grown"/>), which says itself which battles are not settled.</summary>
	private CWikiRecordBook(CWikiRecord r, object grownFrom)
	{
		R = r;
		GrownFrom = grownFrom;
	}

	/// <summary>
	/// Every battle not settled as this book was made (<see cref="Settled"/>), with a bout in it or none: a battle that no
	/// part of the book made so far has a bout of is among them too, where <see cref="_ends"/> holds only the battles met.
	/// Null for a book of a past day's record.
	/// </summary>
	private HashSet<int>? _unsettled;

	/// <summary>Those of some numbers that are battles not settled at the record's hour: not over, or not two days past their end.</summary>
	private static HashSet<int> Unsettled(CWikiRecord r, IEnumerable<int> battles)
	{
		var open = new HashSet<int>();
		long hour = r.Now;
		foreach (int battle in battles)
		{
			if (r.IsBattle(battle) && !Settled((r.BattleEnd(battle), r.BattleOverAt(battle) <= hour), hour))
			{
				open.Add(battle);
			}
		}
		return open;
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
		(_leaderIds, _leaderIdsEnded, _leaderIdsFought, _leaderServices) = (ids, ended.Count, fought.Count, LeaderServices(R.State));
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
		_unitsRows = fought.Count;
	}

	/// <summary>The rows of <c>battle_unit</c> the units' bouts were counted from.</summary>
	private int _unitsRows;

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
		var first = new Dictionary<string, int>();
		foreach (int battle in R.AllBattles())
		{
			foreach ((string tag, CWikiBout bout) in CountryBoutsOf(battle))
			{
				if (!countries.TryGetValue(tag, out var list))
				{
					countries[tag] = list = new List<CWikiBout>();
					first[tag] = battle;
				}
				list.Add(bout);
			}
		}
		foreach (var list in countries.Values)
		{
			list.Sort(ByBegun);
		}
		(_countries, _countryFirst) = (countries, first);
	}

	/// <summary>Bouts by when each battle began, then by the battle: a country, a commander or a unit has one bout a battle.</summary>
	private static int ByBegun(CWikiBout x, CWikiBout y) => x.Start != y.Start ? x.Start.CompareTo(y.Start) : x.Battle.CompareTo(y.Battle);

	/// <summary>A battle's bouts of each country that stood in one of its camps, in the order of its camps' countries.</summary>
	private List<(string Tag, CWikiBout Bout)> CountryBoutsOf(int battle)
	{
		var bouts = new List<(string, CWikiBout)>();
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
				bouts.Add((tag, bout));
			}
		}
		return bouts;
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
	private Dictionary<int, (long End, bool Over)> _ends = new();

	// ---- Grown with the record (docs/mechanics/wiki.md, section 5, The indexes grown with the record) -----------------

	/// <summary>The battles a book grown made again (<see cref="Grown"/>): those touched and those not settled before; null for a book made whole.</summary>
	internal HashSet<int>? Again { get; private set; }

	/// <summary>The earliest a bout of a battle a grown book made again began (<see cref="Grown"/>).</summary>
	private long _since = long.MinValue;

	/// <summary>What tells this book from another, and the book it was grown from: what is kept of a book is grown with the book it was kept of.</summary>
	internal object Token { get; } = new();
	internal object? GrownFrom { get; private init; }

	/// <summary>The commanders whose bouts a grown book made again (<see cref="Grown"/>); null for a book whose commanders were counted whole.</summary>
	internal HashSet<int>? ChangedLeaders { get; private set; }

	/// <summary>The part of this book a record read later could not grow it by, for the tools' look; null where none failed.</summary>
	internal string? NotGrown { get; private set; }

	/// <summary>Whether a grown book kept a battle as it was: settled as the book before was made, and untouched since.</summary>
	internal bool Kept(int battle) => Again is { } again && !again.Contains(battle) && _ends.ContainsKey(battle);

	/// <summary>The commanders named in the rows of <c>battle_ended</c> and <c>battle_unit</c>, and how many of each were read.</summary>
	private HashSet<int>? _leaderIds;
	private int _leaderIdsEnded, _leaderIdsFought;

	/// <summary>The battle each country was first met in, as the battles are taken in order: what puts the countries in order.</summary>
	private Dictionary<string, int>? _countryFirst;

	/// <summary>
	/// Whether a battle's bouts hold for good as they stood at an hour: it was over, and two days had passed since it ended -
	/// the ground taken in them is the attackers' victory (<see cref="CWikiRecord.Victor"/>). Its rows, camps and countries
	/// stay as they were unless rows are added for it, which a record read later tells (<see cref="Grown"/>).
	/// </summary>
	private static bool Settled((long End, bool Over) end, long hour) => end.Over && end.End + 48 < hour;

	/// <summary>
	/// The book of a record read later, from this one's: every bout of a battle settled as this one was made
	/// (<see cref="Settled"/>) and untouched since - none of its engagements placed again, no row of a unit added to it -
	/// taken over as it is; every other battle's bouts made again from the record as it stands, as the whole book would
	/// make them, and each commander's, unit's and country's bouts put in order again. What is made of the bouts - the
	/// year's leaders, the rivals, the pairs of countries - is made again as it is asked for. Null where it cannot be told
	/// so: a country or a commander's service the bouts were counted by has changed, or a country is first met in a battle
	/// made again, whose place among the countries would move.
	/// </summary>
	/// <param name="touched">The battles whose engagements were placed again or begun since, or whose units' rows grew.</param>
	/// <param name="placedFrom">The hour the first engagement placed again began: every battle no longer one began then or after.</param>
	internal CWikiRecordBook? Grown(CWikiRecord r, IReadOnlySet<int> touched, long hour, long placedFrom = long.MinValue)
	{
		var book = new CWikiRecordBook(r, Token);
		// The battles whose bouts are made again: those touched, and those not settled as this book was made.
		var again = new HashSet<int>(touched);
		book.Again = again;
		foreach ((int battle, var end) in _ends)
		{
			if (!Settled(end, hour))
			{
				again.Add(battle);
			}
		}
		// And those not settled then that no part of the book made so far had a bout of - a battle with no commander while
		// the commanders alone were counted: its being over or its victor may have changed as any other's, and what reads
		// that by this set - the stories' units found again - would not look.
		if (_unsettled is { } open)
		{
			again.UnionWith(open);
		}
		// Not settled now: among those made again alone - a battle untouched and settled then is settled still.
		book._unsettled = Unsettled(r, again);
		// What is kept of each battle settled: its end and its victor.
		foreach ((int battle, var end) in _ends)
		{
			if (!again.Contains(battle))
			{
				book._ends[battle] = end;
			}
		}
		if (_victors is { } victors)
		{
			book._victors = new Dictionary<int, int>();
			foreach ((int battle, int victor) in victors)
			{
				if (!again.Contains(battle))
				{
					book._victors[battle] = victor;
				}
			}
		}
		if (_leaders is not null && !book.GrowLeaders(this, again))
		{
			NotGrown = "commanders";
			return null;
		}
		if (_units is not null)
		{
			book.GrowUnits(this, again);
		}
		// The earliest a bout of a battle made again can have begun: a country's are looked for from there on alone.
		book._since = again.Select(b => r.IsEngagement(b) ? r.Eng(b).Start : placedFrom).DefaultIfEmpty(long.MaxValue).Min();
		if (_countries is not null && !book.GrowCountries(this, again))
		{
			NotGrown = "countries";
			return null;
		}
		return book;
	}

	/// <summary>The bouts of a battle made again for everyone who has one, and those of the battles made again let go.</summary>
	/// <param name="holders">Those who may hold a bout of a battle made again; null for anyone.</param>
	/// <param name="since">The earliest a bout of a battle made again began: a list in order is looked through from there on.</param>
	private static HashSet<TKey> Replace<TKey>(Dictionary<TKey, List<CWikiBout>> all, IEnumerable<(TKey Key, CWikiBout Bout)> made, HashSet<int> again,
		IEnumerable<TKey>? holders, long since = long.MinValue) where TKey : notnull
	{
		var changed = new HashSet<TKey>();
		foreach (TKey key in holders ?? all.Keys)
		{
			if (!all.TryGetValue(key, out var bouts) || changed.Contains(key))
			{
				continue;
			}
			// The bouts are in the order their battles began: those begun before the earliest made again are kept as they are.
			int from = 0, to = bouts.Count;
			while (from < to)
			{
				int middle = (from + to) >>> 1;
				if (bouts[middle].Start < since)
				{
					from = middle + 1;
				}
				else
				{
					to = middle;
				}
			}
			int at = from;
			for (int i = from; i < bouts.Count; i++)
			{
				if (!again.Contains(bouts[i].Battle))
				{
					bouts[at++] = bouts[i];
				}
			}
			if (at < bouts.Count)
			{
				bouts.RemoveRange(at, bouts.Count - at);
				changed.Add(key);
			}
		}
		foreach ((TKey key, CWikiBout bout) in made)
		{
			if (!all.TryGetValue(key, out var list))
			{
				all[key] = list = new List<CWikiBout>();
			}
			list.Add(bout);
			changed.Add(key);
		}
		foreach (TKey key in changed)
		{
			all[key].Sort(ByBegun);
		}
		return changed;
	}

	/// <summary>
	/// The commanders' bouts grown: the commanders named in the rows added since gathered; each battle made again counted as
	/// <see cref="CWikiRecord.LeaderBattles"/> counts a commander's (<see cref="LeadersOf"/>); then the commanders with a
	/// bout taken in the order of their ids, as the whole book takes them. False where a commander's service, which says
	/// whose battles he fought, has changed.
	/// </summary>
	private bool GrowLeaders(CWikiRecordBook was, HashSet<int> again)
	{
		if (was._leaderIds is not { } ids || was._leaderServices != LeaderServices(R.State))
		{
			return false;
		}
		CPlaythroughTable ended = R.T("battle_ended"), fought = R.T("battle_unit");
		if (ended.Count < was._leaderIdsEnded || fought.Count < was._leaderIdsFought)
		{
			return false;
		}
		foreach (string column in new[] { "attacker_leader", "defender_leader" })
		{
			int c = CWikiRecord.C(ended, column);
			for (int row = was._leaderIdsEnded; row < ended.Count; row++)
			{
				if (ended[row, c] != 0)
				{
					ids.Add(ended[row, c]);
				}
			}
		}
		int leaderColumn = CWikiRecord.C(fought, "leader");
		for (int row = was._leaderIdsFought; row < fought.Count; row++)
		{
			if (fought[row, leaderColumn] != 0)
			{
				ids.Add(fought[row, leaderColumn]);
			}
		}
		(_leaderIds, _leaderIdsEnded, _leaderIdsFought, _leaderServices) = (ids, ended.Count, fought.Count, was._leaderServices);

		Dictionary<int, List<CWikiBout>> leaders = was._leaders!;
		Dictionary<int, Dictionary<int, int>> leadersIn = was._leadersIn!;
		var made = new List<(int, CWikiBout)>();
		var holders = new List<int>();
		foreach (int battle in again)
		{
			if (leadersIn.Remove(battle, out var held))
			{
				holders.AddRange(held.Keys);
			}
			if (!R.IsBattle(battle))
			{
				continue;
			}
			var camps = new SortedDictionary<int, int>();
			foreach ((int id, CWikiBout bout) in LeadersOf(battle, ids))
			{
				made.Add((id, bout));
				camps[id] = bout.Camp;
			}
			if (camps.Count > 0)
			{
				leadersIn[battle] = new Dictionary<int, int>(camps);
			}
		}
		ChangedLeaders = Replace(leaders, made, again, holders);
		// The commanders with a bout, in the order of their ids.
		var before = leaders.Keys.ToList();
		var now = leaders.Where(p => p.Value.Count > 0).Select(p => p.Key).Order().ToList();
		if (!before.SequenceEqual(now))
		{
			var ordered = new Dictionary<int, List<CWikiBout>>(now.Count);
			foreach (int id in now)
			{
				ordered[id] = leaders[id];
			}
			leaders = ordered;
		}
		(_leaders, _leadersIn) = (leaders, leadersIn);
		return true;
	}

	/// <summary>A figure of each commander's service, which says which battles are his (<see cref="CWikiRecord.LeaderFits"/>).</summary>
	private static long LeaderServices(OpenHOI3.Sim.CGameState state)
	{
		long figure = state.Leaders.Count;
		foreach ((int id, CLeader leader) in state.Leaders)
		{
			figure += (long)id * 2_654_435_761L ^ (long)leader.Type;
		}
		return figure;
	}

	/// <summary>The figure of the commanders' services as the commanders' bouts were counted (<see cref="LeaderServices"/>).</summary>
	private long _leaderServices;

	/// <summary>
	/// A battle's commanders, each with his bout, in the order of their ids: as <see cref="CWikiRecord.LeaderBattles"/> finds
	/// the battle among each one's - a side led, by <c>battle_ended</c>'s rows as attacker then as defender, then a unit of
	/// his fighting, by <c>battle_unit</c>'s, then an engagement still being fought, by its number, each where he fits its
	/// kind, his camp the first of these - and as <see cref="BuildLeaders"/> sums his camp's strength dealt and lost in the
	/// land engagements he was in. One named only in an engagement still being fought counts only where the record names
	/// him somewhere.
	/// </summary>
	private List<(int Id, CWikiBout Bout)> LeadersOf(int battle, HashSet<int> ids)
	{
		CPlaythroughTable ended = R.T("battle_ended"), fought = R.T("battle_unit");
		int endedBattle = CWikiRecord.C(ended, "battle"), foughtBattle = CWikiRecord.C(fought, "battle"), foughtLeader = CWikiRecord.C(fought, "leader"),
			foughtUnit = CWikiRecord.C(fought, "unit");
		var found = new Dictionary<int, (int Camp, HashSet<int> Engagements)>();
		void Count(int leader, int engagement, int camp)
		{
			if (!found.TryGetValue(leader, out var was))
			{
				found[leader] = was = (camp, new HashSet<int>());
			}
			was.Engagements.Add(engagement);
		}
		IReadOnlyList<int> engagements = R.EngagementsOf(battle);
		var endedRows = engagements.SelectMany(n => ended.Where(endedBattle, n)).Order().ToList();
		foreach ((string column, int side) in new[] { ("attacker_leader", 1), ("defender_leader", 2) })
		{
			int c = CWikiRecord.C(ended, column);
			foreach (int row in endedRows)
			{
				int leader = ended[row, c];
				CWikiRecord.CEngagement e = R.Eng(ended[row, endedBattle]);
				if (leader != 0 && R.LeaderFits(leader, e.Kind))
				{
					Count(leader, e.Number, R.Camp(e.Number, side));
				}
			}
		}
		var foughtRows = engagements.SelectMany(n => fought.Where(foughtBattle, n)).Order().ToList();
		foreach (int row in foughtRows)
		{
			int leader = fought[row, foughtLeader], engagement = fought[row, foughtBattle];
			if (leader != 0 && R.LeaderFits(leader, R.Eng(engagement).Kind))
			{
				Count(leader, engagement, R.UnitCamp(fought, row));
			}
		}
		foreach (int n in engagements.Order())
		{
			CWikiRecord.CEngagement e = R.Eng(n);
			if (!e.Ongoing)
			{
				continue;
			}
			foreach ((int named, int side) in new[] { (e.AttackerLeader, 1), (e.DefenderLeader, 2) })
			{
				if (named != 0 && ids.Contains(named) && R.LeaderFits(named, e.Kind))
				{
					Count(named, n, R.Camp(n, side));
				}
			}
		}
		// Each land engagement's camps' strength dealt and lost.
		var sums = new Dictionary<(int Engagement, int Camp), (long Dealt, long Lost)>();
		int dealtColumn = CWikiRecord.C(fought, "strength_dealt"), lostColumn = CWikiRecord.C(fought, "strength_lost");
		foreach (int row in foughtRows)
		{
			int engagement = fought[row, foughtBattle];
			if (R.Eng(engagement).Kind != ECombatKind.Land)
			{
				continue;
			}
			var key = (engagement, R.UnitCamp(fought, row));
			(long dealt, long lost) = sums.GetValueOrDefault(key);
			sums[key] = (dealt + fought[row, dealtColumn], lost + fought[row, lostColumn]);
		}
		var bouts = new List<(int, CWikiBout)>();
		foreach (int id in found.Keys.Order())
		{
			(int camp, HashSet<int> those) = found[id];
			CWikiBout bout = Bout(battle, camp);
			foreach (int engagement in those)
			{
				if (sums.TryGetValue((engagement, camp), out var s))
				{
					bout.DealtRaw += s.Dealt;
					bout.LostRaw += s.Lost;
				}
			}
			bouts.Add((id, bout));
		}
		return bouts;
	}

	/// <summary>
	/// The units' bouts grown: each battle made again counted from its units' rows in the order they were recorded, a
	/// unit's camp its first row's, as <see cref="BuildUnits"/> counts them; a unit met first in the rows added since put
	/// after the others, where the whole book, taking every row in order, puts it.
	/// </summary>
	private void GrowUnits(CWikiRecordBook was, HashSet<int> again)
	{
		Dictionary<int, List<CWikiBout>> units = was._units!;
		Dictionary<int, Dictionary<int, int>> unitsIn = was._unitsIn!;
		CPlaythroughTable fought = R.T("battle_unit");
		int battleColumn = CWikiRecord.C(fought, "battle"), unitColumn = CWikiRecord.C(fought, "unit");
		int dealtColumn = CWikiRecord.C(fought, "strength_dealt"), lostColumn = CWikiRecord.C(fought, "strength_lost");
		// The units met first since, in the order of their first rows.
		for (int row = was._unitsRows; row < fought.Count; row++)
		{
			if (R.IsEngagement(fought[row, battleColumn]))
			{
				units.TryAdd(fought[row, unitColumn], new List<CWikiBout>());
			}
		}
		var made = new List<(int, CWikiBout)>();
		var holders = new List<int>();
		foreach (int battle in again)
		{
			if (unitsIn.Remove(battle, out var held))
			{
				holders.AddRange(held.Keys);
			}
			if (!R.IsBattle(battle))
			{
				continue;
			}
			var mine = new Dictionary<int, CWikiBout>();
			var camps = new Dictionary<int, int>();
			foreach (int row in R.EngagementsOf(battle).SelectMany(n => fought.Where(battleColumn, n)).Order())
			{
				int engagement = fought[row, battleColumn], unit = fought[row, unitColumn];
				if (!mine.TryGetValue(unit, out CWikiBout? bout))
				{
					mine[unit] = bout = Bout(battle, R.UnitCamp(fought, row));
					camps[unit] = bout.Camp;
					made.Add((unit, bout));
				}
				bout.LostRaw += fought[row, lostColumn];
				if (R.Eng(engagement).Kind == ECombatKind.Land)
				{
					bout.DealtRaw += fought[row, dealtColumn];
				}
			}
			if (camps.Count > 0)
			{
				unitsIn[battle] = camps;
			}
		}
		Replace(units, made, again, holders);
		(_units, _unitsIn, _unitsRows) = (units, unitsIn, fought.Count);
	}

	/// <summary>
	/// The countries' bouts grown: each battle made again counted as <see cref="BuildCountries"/> counts it. Where a country
	/// is now met first in another battle - new to the book, met in a battle made again before its first, or its first among
	/// those made again - the countries are put in order again as the whole book puts them, by the battle each is first met
	/// in, the battles taken in the order they began on the record, and within one battle in the order of its camps'.
	/// </summary>
	private bool GrowCountries(CWikiRecordBook was, HashSet<int> again)
	{
		Dictionary<string, List<CWikiBout>> countries = was._countries!;
		Dictionary<string, int> first = was._countryFirst!;
		var made = new List<(string, CWikiBout)>();
		var met = new Dictionary<string, int>();
		foreach (int battle in again)
		{
			if (!R.IsBattle(battle))
			{
				continue;
			}
			foreach ((string tag, CWikiBout bout) in CountryBoutsOf(battle))
			{
				made.Add((tag, bout));
				if (!met.TryGetValue(tag, out int was1) || R.BattleRow(battle) < R.BattleRow(was1))
				{
					met[tag] = battle;
				}
			}
		}
		Replace(countries, made, again, null, _since);
		// Each country's first battle where it may have moved: a battle made again, or before its first.
		bool moved = false;
		foreach (string tag in countries.Keys)
		{
			bool lost = first.TryGetValue(tag, out int known) && again.Contains(known);
			if (!lost && !met.ContainsKey(tag) && first.ContainsKey(tag) || countries[tag].Count == 0)
			{
				continue;
			}
			int now = lost || !first.ContainsKey(tag)
				? countries[tag].Select(b => b.Battle).MinBy(R.BattleRow)
				: R.BattleRow(met[tag]) < R.BattleRow(known) ? met[tag] : known;
			if (!first.TryGetValue(tag, out int had) || had != now)
			{
				first[tag] = now;
				moved = true;
			}
		}
		if (moved || countries.Values.Any(list => list.Count == 0))
		{
			// In the order the whole book meets them.
			var ordered = new Dictionary<string, List<CWikiBout>>();
			var firsts = new Dictionary<string, int>();
			foreach (string tag in countries.Where(p => p.Value.Count > 0).Select(p => p.Key)
				.OrderBy(t => R.BattleRow(first[t])).ThenBy(t => CountryBoutsOf(first[t]).FindIndex(b => b.Tag == t)))
			{
				ordered[tag] = countries[tag];
				firsts[tag] = first[tag];
			}
			(countries, first) = (ordered, firsts);
		}
		(_countries, _countryFirst) = (countries, first);
		return true;
	}
}
