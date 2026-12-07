using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Paper;

/// <summary>
/// The words of a country's paper (<c>docs/mechanics/wiki.md</c>, section 4.2): each story's headline, its body under a
/// dateline, the line "In brief" gives it, and the page it is the story of. Each kind of story has several ways of being
/// told; which is chosen by a hash of the story's own facts - never the game's generator, never the clock - so an issue
/// reads the same each time it is opened. Two stories of a kind in one issue are told different ways where there are ways
/// enough. Every figure is the record's, exact for what its words claim; the paper's own side's losses are left out,
/// never made smaller.
/// </summary>
public sealed class CWikiPaperWriter
{
	private readonly CWikiRecord _r;
	private readonly CWikiWords _w;
	private readonly CWikiPaperSlant _slant;
	private readonly CWikiPaperIssue _issue;
	private readonly Dictionary<string, HashSet<int>> _used = new();

	public CWikiPaperWriter(CWikiRecord r, CWikiPaperSlant slant, CWikiPaperIssue issue)
	{
		_r = r;
		_w = r.Words;
		_slant = slant;
		_issue = issue;
	}

	// ---- Choosing a way to tell it ------------------------------------------------------------------------------------

	/// <summary>
	/// One of <paramref name="count"/> ways to tell a story, by a hash of its facts (FNV-1a over them); the next unused
	/// one where an earlier story of the issue took it, until every way is used.
	/// </summary>
	private int Pick(string family, int count, params long[] facts)
	{
		uint hash = 2166136261;
		foreach (long fact in facts)
		{
			for (int b = 0; b < 8; b++)
			{
				hash ^= (byte)(fact >> (8 * b));
				hash *= 16777619;
			}
		}
		int first = (int)(hash % (uint)count);
		if (!_used.TryGetValue(family, out var used))
		{
			_used[family] = used = new HashSet<int>();
		}
		for (int i = 0; i < count; i++)
		{
			int way = (first + i) % count;
			if (used.Add(way))
			{
				return way;
			}
		}
		return first;
	}

	/// <summary>A phrase of a family, its way chosen: <c>WIKI_PAPER_family_N</c>, else the English given.</summary>
	private List<CWikiRun> Say(string family, string[] ways, int way, params (string Name, IReadOnlyList<CWikiRun> Runs)[] values) =>
		_w.Runs($"WIKI_PAPER_{family}_{way + 1}", ways[way], values);

	// ---- Words ---------------------------------------------------------------------------------------------------------

	/// <summary>A day as a story names it: "14 September", with its year where the issue's is another.</summary>
	private string Day(long hour)
	{
		CDate d = CWikiRecord.DateOf(hour);
		return d.Year == _issue.Date.Year ? CWikiWords.DayMonth(_w, hour) : _w.Date(hour);
	}

	/// <summary>A story's dateline, its place in capitals where it has one: "KUTNO, 14 September — ".</summary>
	private List<CWikiRun> Dateline(string place, long hour) => new()
	{
		new CWikiRun(place.Length > 0
			? _w.Text("WIKI_PAPER_DATELINE", "$PLACE$, $DATE$ — ", ("PLACE", place.ToUpperInvariant()), ("DATE", Day(hour)))
			: _w.Text("WIKI_PAPER_DATELINE_DAY", "$DATE$ — ", ("DATE", Day(hour))), Bold: true),
	};

	/// <summary>A country's capital at a story's hour, for its dateline: none where it had none, or the record does not know it.</summary>
	private string CapitalOf(string tag, long hour) => CWikiCapitals.At(_r, tag, hour) is > 0 and int capital ? _r.Province(capital) : "";

	/// <summary>
	/// A battle's camp - 1 its attackers', 2 its defenders' - named as its page names it (<see cref="CWikiCampName.OfBattle"/>):
	/// "German", "German and Slovak", "Axis" where every country of it was in that faction as the battle began and none of the
	/// other camp's, "German and allied"; a faction with no adjective by its name, a sentence about it phrased around it
	/// ("the forces of the Allies"); the two told apart by their countries' names where they would come out alike.
	/// </summary>
	private CWikiCamp Camp(int battle, int camp)
	{
		(CWikiCamp one, CWikiCamp other) = CWikiCampName.OfBattle(_r, battle);
		return camp == 2 ? other : one;
	}

	/// <summary>
	/// The owners of the ships a story tells sunk in a battle, by the same rule at its start (<see cref="CWikiCampName.Of"/>),
	/// against the whole other camp: "the British ships" where the British alone lost ships in a British and French camp.
	/// </summary>
	private CWikiCamp Owners(CWikiPaperStory s) => CWikiCampName.Of(_r, s.Losers, _r.Eng(s.Id).Start, s.Winners);

	/// <summary>A side with no adjective as the owner of what it lost, to begin a sentence: "The Allies'".</summary>
	private string Owner(CWikiCamp side) => CWikiWords.Capital(side.Possessive(_w));

	/// <summary>The first country's adjective alone, as a headline has room for.</summary>
	private string Lead(IEnumerable<string> tags) => tags.Select(_r.Adjective).FirstOrDefault(a => a.Length > 0) ?? "";

	private static List<CWikiRun> P(string text) => Plain(text);

	/// <summary>A count in a headline: a word up to ten, capitalised - "Three" - then figures.</summary>
	private string HeadCount(long n) => CWikiWords.Capital(_w.Count(n));

	private string Men(long men) => _w.Counted(men, "WIKI_PAPER_N_MEN", "man", "men", none: true);

	private string Divisions(long n, string adjective) => n == 1
		? _w.Text("WIKI_PAPER_ONE_DIVISION", "one $ADJ$ division", ("ADJ", adjective))
		: _w.Text("WIKI_PAPER_N_DIVISIONS", "$N$ $ADJ$ divisions", ("N", _w.Count(n)), ("ADJ", adjective));

	/// <summary>How long a battle lasted, as its dates give it: "a battle of nine days", "a siege of 16 days".</summary>
	private string Length(long days, bool siege) => siege
		? _w.Text(days == 1 ? "WIKI_PAPER_SIEGE_OF_DAY" : "WIKI_PAPER_SIEGE_OF_DAYS", days == 1 ? "a siege of one day" : "a siege of $N$ days", ("N", _w.Count(days)))
		: _w.Text(days == 1 ? "WIKI_PAPER_BATTLE_OF_DAY" : "WIKI_PAPER_BATTLE_OF_DAYS", days == 1 ? "a battle of one day" : "a battle of $N$ days", ("N", _w.Count(days)));

	private string DaysText(long days) => _w.Counted(days, "WIKI_N_DAYS", "day", "days");

	/// <summary>A sea zone as running text names it - "the North Sea", but "The Narrows" - or a land province with "at".</summary>
	private string Waters(int province)
	{
		string place = _r.Province(province);
		bool sea = province > 0 && province < _r.State.Provinces.Count && _r.State.Province(province).IsSea;
		if (!sea)
		{
			return _w.Text("WIKI_PAPER_AT_PLACE", "at $PLACE$", ("PLACE", place));
		}
		string named = place.StartsWith("The ", StringComparison.Ordinal) || place.StartsWith("Cape ", StringComparison.Ordinal)
			? place : _w.Text("WIKI_THE_SEA", "the $PLACE$", ("PLACE", place));
		return _w.Text("WIKI_PAPER_IN_WATERS", "in $SEA$", ("SEA", named));
	}

	/// <summary>Whether a country's figures may be printed: not the paper's own side's at the hour.</summary>
	private bool Shown(IEnumerable<string> camp, long hour) => !camp.Any(t => _slant.Friend(t, hour));

	// ---- A story --------------------------------------------------------------------------------------------------------

	/// <summary>A story's headline, its body under its dateline, and the page it is the story of.</summary>
	public (List<CWikiRun> Headline, List<CWikiRun> Body, List<CWikiRun> Main) Write(CWikiPaperStory s) => s.Kind switch
	{
		EWikiPaperStory.Battle => TellBattle(s),
		EWikiPaperStory.PocketFormed => TellPocketFormed(s),
		EWikiPaperStory.PocketEnded => TellPocketEnded(s),
		EWikiPaperStory.WarBegun => TellWarBegun(s),
		EWikiPaperStory.WarJoined => TellWarJoined(s),
		EWikiPaperStory.Peace or EWikiPaperStory.WarOver => TellWarEnded(s),
		EWikiPaperStory.Surrender => TellSurrender(s),
		EWikiPaperStory.Annexed => TellAnnexed(s),
		EWikiPaperStory.Puppet => TellPuppet(s),
		EWikiPaperStory.Alliance => TellAlliance(s),
		EWikiPaperStory.ShipsSunk => TellShipsSunk(s),
		EWikiPaperStory.Pact => TellPact(s),
		_ => TellConvoys(s),
	};

	/// <summary>The muted line under a story naming its page: "Main article: Fall of Warsaw".</summary>
	private List<CWikiRun> MainLine(List<CWikiRun> link) => link.Count == 0 ? new()
		: Join(new List<CWikiRun> { new(_w.Text("WIKI_PAPER_MAIN", "Main article: "), Muted: true) }, link);

	// ---- Battles ------------------------------------------------------------------------------------------------------

	/// <summary>Men a camp lost in a battle on land - its army's units, rounded once - as the battle's page counts them.</summary>
	public static long CampMen(CWikiRecord r, int battle, int camp) => CWikiRecord.Men(CampStrength(r, battle, camp));

	/// <summary>The strength in thousandths <see cref="CampMen"/> rounds, for a sum over battles to round once.</summary>
	public static long CampStrength(CWikiRecord r, int battle, int camp)
	{
		CPlaythroughTable units = r.T("battle_unit");
		long men = 0;
		foreach (int engagement in r.EngagementsOf(battle))
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), engagement))
			{
				int unit = units[row, CWikiRecord.C(units, "unit")];
				if (r.UnitCamp(units, row) == camp &&r.UnitKind(unit) is not (EUnitKind.Air or EUnitKind.Navy))
				{
					men += units[row, CWikiRecord.C(units, "strength_lost")];
				}
			}
		}
		return men;
	}

	/// <summary>The commander a camp was led by most often in a battle, of the army; 0 for none.</summary>
	private int Commander(int battle, int camp) => _r.EngagementsOf(battle).Select(_r.Eng)
		.Select(e => _r.Camp(e.Number, 1) == camp ? e.AttackerLeader : e.DefenderLeader)
		.Where(l => l != 0 && _r.LeaderFits(l, ECombatKind.Land)).GroupBy(l => l).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();

	/// <summary>The engagements of a battle a camp won.</summary>
	private int Won(int battle, int camp) => _r.EngagementsOf(battle).Count(n => _r.Eng(n).Winner != 0 && _r.Camp(n, _r.Eng(n).Winner) == camp);

	private static readonly string[] TakenHeads = { "$W$ Troops Take $PLACE$", "$PLACE$ Taken by $W$ Forces", "$L$ Troops Driven From $PLACE$", "$W$ Forces Capture $PLACE$" };
	private static readonly string[] FallHeads = { "$PLACE$ Falls", "$W$ Troops Enter $PLACE$", "$PLACE$ in $W$ Hands" };
	private static readonly string[] FreedHeads = { "$PLACE$ Liberated", "$W$ Troops Enter $PLACE$", "$PLACE$ Freed by $W$ Forces" };
	private static readonly string[] HeldHeads = { "$W$ Troops Hold $PLACE$", "Attack on $PLACE$ Fails", "$L$ Attack Thrown Back at $PLACE$", "$PLACE$ Holds" };
	private static readonly string[] WonHeads = { "$W$ Troops Win at $PLACE$", "$W$ Success at $PLACE$" };
	private static readonly string[] DrawnHeads = { "No Decision at $PLACE$", "Fighting at $PLACE$ Ends", "Stalemate at $PLACE$" };

	private static readonly string[] TakenBodies =
	{
		"$FORCES$$UNDER$ took $PLACE$ on $DATE$ after $LENGTH$.",
		"$PLACE$ fell to $FORCES$$UNDER$ on $DATE$, after $LENGTH$.",
		"After $LENGTH$, $FORCES$$UNDER$ entered $PLACE$ on $DATE$.",
	};
	private static readonly string[] FreedBodies =
	{
		"$FORCES$$UNDER$ liberated $PLACE$ on $DATE$ after $LENGTH$.",
		"$PLACE$ was liberated by $FORCES$$UNDER$ on $DATE$, after $LENGTH$.",
	};
	private static readonly string[] HeldBodies =
	{
		"$FORCES$$UNDER$ held $PLACE$ against $A$ $ENEMY$ attack that lasted $DAYS$ and ended on $DATE$.",
		"$A$ $ENEMY$ attack on $PLACE$ was thrown back on $DATE$ after $DAYS$.$LED$",
		"The $ENEMY$ attack on $PLACE$ ended on $DATE$ after $DAYS$, and $FORCES$$UNDER$ held their ground.",
	};
	private static readonly string[] WonBodies =
	{
		"$FORCES$$UNDER$ had the better of the fighting at $PLACE$, which ended on $DATE$ after $DAYS$, but did not take the place.",
		"The fighting at $PLACE$ ended on $DATE$ after $DAYS$. $FORCES$$UNDER$ won it, but $PLACE$ remained in $ENEMY$ hands.",
	};
	private static readonly string[] DrawnBodies =
	{
		"The fighting at $PLACE$ between $A$ and $D$ forces ended on $DATE$ after $DAYS$, with neither side the victor.",
		"Neither side won at $PLACE$, where $A$ forces attacked $D$ positions for $DAYS$ until $DATE$.",
	};

	// The same where a side has no adjective, phrased around its name: "an attack by the Allies".
	private static readonly string[] HeldBodiesNoun =
	{
		"$FORCES$$UNDER$ held $PLACE$ against an attack by $ENEMY$ that lasted $DAYS$ and ended on $DATE$.",
		"An attack by $ENEMY$ on $PLACE$ was thrown back on $DATE$ after $DAYS$.$LED$",
		"The attack by $ENEMY$ on $PLACE$ ended on $DATE$ after $DAYS$, and $FORCES$$UNDER$ held their ground.",
	};
	private static readonly string[] WonBodiesNoun =
	{
		"$FORCES$$UNDER$ had the better of the fighting at $PLACE$, which ended on $DATE$ after $DAYS$, but did not take the place.",
		"The fighting at $PLACE$ ended on $DATE$ after $DAYS$. $FORCES$$UNDER$ won it, but $PLACE$ remained in the hands of $ENEMY$.",
	};
	private static readonly string[] DrawnBodiesNoun =
	{
		"The fighting at $PLACE$ between the forces of $A$ and those of $D$ ended on $DATE$ after $DAYS$, with neither side the victor.",
		"Neither side won at $PLACE$, where the forces of $A$ attacked the positions of $D$ for $DAYS$ until $DATE$.",
	};

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellBattle(CWikiPaperStory s)
	{
		int b = s.Id;
		var first = _r.Eng(b);
		int victor = _r.Victor(b);
		List<string> camp1 = _r.CampCountries(b, 1), camp2 = _r.CampCountries(b, 2);
		List<string> win = victor == 2 ? camp2 : camp1, lose = victor == 2 ? camp1 : camp2;
		string place = _r.Province(first.Province);
		long end = _r.BattleEnd(b);
		bool taken = victor == 1 && _r.ControlOf(first.Province).Any(c => c.Hour >= first.Start && c.Hour <= end + 48 && camp1.Contains(c.To));
		bool city = CWikiPaperDesk.CityTakenIn(_r, b, out bool liberated);
		bool siege = CWikiPaperDesk.PlainName(_r, b) == _w.Text("WIKI_SIEGE_OF", "Siege of $PLACE$", ("PLACE", place));
		int leader = victor == 0 ? 0 : Commander(b, victor);
		List<CWikiRun> under = leader != 0 ? Join(P(_w.Text("WIKI_PAPER_UNDER", " under ")), Leader(_r, leader)) : new();
		// "German troops", or for a side with no adjective "the troops of the Allies".
		(CWikiCamp attackers, CWikiCamp defenders) = CWikiCampName.OfBattle(_r, b);
		CWikiCamp winner = victor == 2 ? defenders : attackers, loser = victor == 2 ? attackers : defenders;
		string forces = CWikiCamp.Text(_w, winner.NounOnly, "WIKI_PAPER_TROOPS", "$ADJ$ troops", "the troops of $ADJ$", ("ADJ", winner.Word(winner.NounOnly)));
		// The place, with what it was where it was the losers' capital: "Warsaw, the Polish capital,".
		// Its capital as the battle began, by the record; said of none where the record does not know.
		string capitalOf = lose.FirstOrDefault(t => CWikiCapitals.At(_r, t, first.Start) == first.Province) ?? "";
		List<CWikiRun> placeRuns = victor == 1 && taken && capitalOf.Length > 0
			? P(_w.Text("WIKI_PAPER_PLACE_CAPITAL", "$PLACE$, the $ADJ$ capital,", ("PLACE", place), ("ADJ", _r.Adjective(capitalOf))))
			: P(place);
		(string Name, IReadOnlyList<CWikiRun> Runs)[] values =
		{
			("W", P(Lead(win))), ("L", P(Lead(lose))), ("PLACE", P(place)), ("DATE", P(Day(end))), ("LENGTH", P(Length(_r.BattleDays(b), siege))),
			("UNDER", under), ("ENEMY", P(loser.Word(loser.NounOnly))), ("A", P(_w.A(loser.Adjective))),
		};
		string family;
		string[] heads, bodies;
		if (victor == 1 && taken)
		{
			family = city && liberated ? "FREED" : city ? "FALL" : "TAKEN";
			heads = city && liberated ? FreedHeads : city ? FallHeads : TakenHeads;
			bodies = liberated ? FreedBodies : TakenBodies;
		}
		else if (victor == 2)
		{
			(family, heads, bodies) = ("HELD", HeldHeads, HeldBodies);
		}
		else if (victor == 1)
		{
			(family, heads, bodies) = ("WON", WonHeads, WonBodies);
		}
		else
		{
			(family, heads, bodies) = ("DRAWN", DrawnHeads, DrawnBodies);
		}
		int head = Pick(family + "_HEAD", heads.Length, b, first.Province);
		var headline = Say(family + "_HEAD", heads, head, values);
		int way = Pick(family + "_BODY", bodies.Length, b, end);
		var body = Dateline(place, end);
		long days = _r.BattleDays(b);
		bool took = family is "TAKEN" or "FALL" or "FREED";
		// A side with no adjective has the sentences that name it as an adjective phrased around its name.
		bool nouns = family == "DRAWN" ? CWikiCamp.Nouns(attackers, defenders) : family is "HELD" or "WON" && loser.NounOnly;
		if (nouns)
		{
			bodies = family switch { "HELD" => HeldBodiesNoun, "WON" => WonBodiesNoun, _ => DrawnBodiesNoun };
		}
		string bodyFamily = family + (nouns ? "_BODY_NOUN" : "_BODY");
		List<CWikiRun> sentence = family == "DRAWN"
			? Say(bodyFamily, bodies, way, ("PLACE", P(place)), ("A", P(attackers.Word(nouns))), ("D", P(defenders.Word(nouns))), ("DATE", P(Day(end))),
				("DAYS", P(DaysText(days))))
			: Say(bodyFamily, bodies, way, ("FORCES", P(forces)), ("UNDER", under), ("PLACE", took ? placeRuns : P(place)),
				("DATE", P(Day(end))), ("LENGTH", P(Length(days, siege))), ("DAYS", P(DaysText(days))), ("ENEMY", P(loser.Word(nouns))),
				("A", P(_w.A(loser.Adjective))),
				// The one way whose sentence has no room for the commander names him in one of his own.
				("LED", leader != 0 ? Join(P(_w.Text("WIKI_PAPER_DEFENCE_LED", " The defence was led by ")), Leader(_r, leader), P(".")) : new()));
		body.AddRange(Capitalised(sentence));

		// How many engagements each side won, where there were several and it is not plain from the outcome.
		int engagements = _r.EngagementsOf(b).Count;
		if (engagements >= 2 && victor != 0 && !(victor == 1 && taken))
		{
			int won = Won(b, victor);
			var side = P(victor == 2 ? _w.Text("WIKI_PAPER_THE_DEFENDERS", "The defenders") : _w.Text("WIKI_PAPER_THE_ATTACKERS", "The attackers"));
			body.AddRange(won < engagements
				? _w.Runs("WIKI_PAPER_ENGAGEMENTS", " $SIDE$ won $K$ of the $N$ engagements.", ("SIDE", side), ("K", P(_w.Count(won))), ("N", P(_w.Count(engagements))))
				: engagements == 2
					? _w.Runs("WIKI_PAPER_ENGAGEMENTS_BOTH", " $SIDE$ won both engagements.", ("SIDE", side))
					: _w.Runs("WIKI_PAPER_ENGAGEMENTS_ALL", " $SIDE$ won all $N$ engagements.", ("SIDE", side), ("N", P(_w.Count(engagements)))));
		}

		// The losses: both sides' where the paper's side fought on neither; else only the side it did not fight on.
		long hour = s.Hour;
		bool showWin = Shown(victor == 0 ? camp1 : win, hour), showLose = Shown(victor == 0 ? camp2 : lose, hour);
		long menWin = CampMen(_r, b, victor == 2 ? 2 : 1), menLose = CampMen(_r, b, victor == 2 ? 1 : 2);
		if (showWin && showLose && menWin == 0 && menLose == 0)
		{
			body.AddRange(P(_w.Text("WIKI_PAPER_LOSSES_NONE", " Neither side lost a man.")));
		}
		else if (victor == 0)
		{
			if (showWin && showLose)
			{
				body.AddRange(_w.Runs("WIKI_PAPER_LOSSES_SIDES", " The attackers lost $A$ and the defenders $D$.", ("A", P(Men(menWin))), ("D", P(Men(menLose)))));
			}
			else if (showWin || showLose)
			{
				CWikiCamp one = showWin ? attackers : defenders;
				body.AddRange(CWikiCamp.Runs(_w, one.NounOnly, "WIKI_PAPER_LOSSES_ONE", " The $ADJ$ forces lost $M$.", " The forces of $ADJ$ lost $M$.",
					("ADJ", P(one.Word(one.NounOnly))), ("M", P(Men(showWin ? menWin : menLose)))));
			}
		}
		else if (showLose && (menLose == 0 || (showWin && menWin == 0)))
		{
			bool both = CWikiCamp.Nouns(winner, loser);
			// "losses came to no men" will not do: a side that lost none is said so plainly.
			body.AddRange(showWin
				? CWikiCamp.Runs(_w, both, "WIKI_PAPER_LOSSES_BOTH_ZERO", " The $W$ side lost $MW$ and the $L$ side $ML$.", " $W$ side lost $MW$ and $L$ side $ML$.",
					("W", P(both ? CWikiWords.Capital(winner.Possessive(_w)) : winner.Adjective)), ("L", P(both ? loser.Possessive(_w) : loser.Adjective)),
					("MW", P(Men(menWin))), ("ML", P(Men(menLose))))
				: CWikiCamp.Runs(_w, loser.NounOnly, "WIKI_PAPER_LOSSES_THEIRS_ZERO", " The $L$ forces lost $ML$.", " The forces of $L$ lost $ML$.",
					("L", P(loser.Word(loser.NounOnly))), ("ML", P(Men(menLose)))));
		}
		else if (showWin && showLose && winner.Adjective == loser.Adjective)
		{
			// Two sides named alike - a civil war's, "Spanish" both - are told apart by their countries' names.
			body.AddRange(_w.Runs("WIKI_PAPER_LOSSES_NAMED", " $W$ lost $MW$ and $L$ $ML$.", ("W", P(CWikiWords.Capital(Names(win)))), ("L", P(Names(lose))),
				("MW", P(Men(menWin))), ("ML", P(Men(menLose)))));
		}
		else if (showWin && showLose)
		{
			int l = Pick("LOSSES_BOTH", 2, b);
			bool both = CWikiCamp.Nouns(winner, loser);
			(string w1, string l1) = !both ? (l == 0 ? CWikiWords.Capital(winner.Adjective) : winner.Adjective, loser.Adjective)
				: l == 0 ? (winner.Noun, loser.Noun) : (CWikiWords.Capital(winner.Possessive(_w)), loser.Possessive(_w));
			body.AddRange(both
				? Say("LOSSES_BOTH_NOUN", new[] { " Losses of $W$ were $MW$, those of $L$ $ML$.", " $W$ side lost $MW$ and $L$ side $ML$." }, l,
					("W", P(w1)), ("L", P(l1)), ("MW", P(Men(menWin))), ("ML", P(Men(menLose))))
				: Say("LOSSES_BOTH", new[] { " $W$ losses were $MW$, $L$ losses $ML$.", " The $W$ side lost $MW$ and the $L$ side $ML$." }, l,
					("W", P(w1)), ("L", P(l1)), ("MW", P(Men(menWin))), ("ML", P(Men(menLose)))));
		}
		else if (showLose)
		{
			int l = Pick("LOSSES_THEIRS", 2, b);
			body.AddRange(loser.NounOnly
				? Say("LOSSES_THEIRS_NOUN", new[] { " Losses of $L$ came to $ML$.", " The forces of $L$ lost $ML$." }, l, ("L", P(loser.Noun)), ("ML", P(Men(menLose))))
				: Say("LOSSES_THEIRS", new[] { " $L$ losses came to $ML$.", " The $L$ forces lost $ML$." }, l,
					("L", P(l == 0 ? CWikiWords.Capital(loser.Adjective) : loser.Adjective)), ("ML", P(Men(menLose)))));
		}

		// Where it was part of a campaign, which.
		if (_r.CampaignOf(b) is { } campaign)
		{
			int c = Pick("CAMPAIGN", 2, b, campaign.Id);
			body.AddRange(Say("CAMPAIGN", new[] { " The battle was part of the $C$.", " It was fought in the $C$." }, c,
				("C", CWikiBattlesPage.CampaignLink(_r, campaign))));
		}
		return (headline, body, MainLine(Battle(_r, b)));
	}

	// ---- Encirclements ------------------------------------------------------------------------------------------------

	private int PocketColumn(string column) => CWikiRecord.C(_r.T("pocket_started"), column);

	private static readonly string[] FormedHeads = { "$N$ $T$ Divisions Cut Off at $PLACE$", "$T$ Forces Trapped Near $PLACE$", "$T$ Troops Encircled at $PLACE$" };
	private static readonly string[] FormedHeadsOne = { "$T$ Division Cut Off at $PLACE$", "$T$ Forces Trapped Near $PLACE$", "$T$ Troops Encircled at $PLACE$" };
	private static readonly string[] FormedBodies =
	{
		"$E$ forces have encircled $T$ troops around $PLACE$. When the ring closed on $FORMED$ it held $DIVISIONS$, $MEN$ in all.",
		"$DIVISIONS$, $MEN$ in all, were cut off around $PLACE$ on $FORMED$, and the ring has held since.",
		"$E$ forces closed a ring around $PLACE$ on $FORMED$, trapping $DIVISIONS$ with $MEN$.",
	};

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellPocketFormed(CWikiPaperStory s)
	{
		CPlaythroughTable started = _r.T("pocket_started");
		int row = s.Row;
		string trapped = _r.Text(started[row, PocketColumn("country")]), encircler = _r.Text(started[row, PocketColumn("encircler")]);
		string place = _r.Province(s.Province), t = _r.Adjective(trapped), e = encircler.Length > 0 ? _r.Adjective(encircler) : "";
		long divisions = started[row, PocketColumn("divisions")], men = started[row, PocketColumn("men")], formed = started[row, PocketColumn("formed")];
		bool bySea = started[row, PocketColumn("by_sea")] == 1;
		string[] heads = divisions == 1 ? FormedHeadsOne : FormedHeads;
		int head = Pick("POCKET_HEAD", heads.Length, s.Id, s.Province);
		var headline = Say(divisions == 1 ? "POCKET_HEAD_ONE" : "POCKET_HEAD", heads, head, ("N", P(HeadCount(divisions))), ("T", P(t)), ("PLACE", P(place)));
		// With no encircler named, the ways that name one are not taken.
		int way = e.Length > 0 ? Pick("POCKET_BODY", FormedBodies.Length, s.Id, formed) : 1;
		var body = Dateline(place, s.Hour);
		body.AddRange(Capitalised(Say("POCKET_BODY", FormedBodies, way, ("E", P(CWikiWords.Capital(e))), ("T", P(t)), ("PLACE", P(place)), ("FORMED", P(Day(formed))),
			("DIVISIONS", P(Divisions(divisions, t))), ("MEN", P(Men(men))))));
		if (bySea)
		{
			body.AddRange(P(_w.Text("WIKI_PAPER_POCKET_BY_SEA", " As the ring closed, a port still supplied the pocket by sea.")));
		}
		return (headline, body, MainLine(PocketLink(s.Id, row)));
	}

	private List<CWikiRun> PocketLink(int pocket, int row) => new() { new CWikiRun(CWikiPocketPage.Name(_r, row), new CWikiAddress(EWikiKind.Pocket, pocket.ToString())) };

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellPocketEnded(CWikiPaperStory s)
	{
		CPlaythroughTable started = _r.T("pocket_started"), lost = _r.T("pocket_unit");
		int row = s.Row;
		var outcome = (EPocketEnd)s.Detail;
		string trapped = _r.Text(started[row, PocketColumn("country")]), encircler = _r.Text(started[row, PocketColumn("encircler")]);
		string place = _r.Province(s.Province), t = _r.Adjective(trapped), e = encircler.Length > 0 ? _r.Adjective(encircler) : "";
		long formed = started[row, PocketColumn("formed")], men = started[row, PocketColumn("men")];
		int divisionsLost = lost.Where(CWikiRecord.C(lost, "pocket"), s.Id).Count;
		long days = CWikiRecord.Days(formed, s.Hour);
		(string Name, IReadOnlyList<CWikiRun> Runs)[] values =
		{
			("T", P(t)), ("E", P(e.Length > 0 ? e : t)), ("PLACE", P(place)), ("FORMED", P(Day(formed))), ("DATE", P(Day(s.Hour))), ("DAYS", P(DaysText(days))),
		};
		(string family, string[] heads, string[] bodies) = outcome switch
		{
			EPocketEnd.Destroyed => ("POCKET_DESTROYED", new[] { "$PLACE$ Pocket Destroyed", "End of the $PLACE$ Pocket", "$T$ Troops at $PLACE$ Destroyed" }, new[]
			{
				"The $T$ troops cut off around $PLACE$ since $FORMED$ have been destroyed.",
				"The pocket around $PLACE$ is gone: the last $T$ troops in it were destroyed on $DATE$, $DAYS$ after the ring closed.",
			}),
			EPocketEnd.Overrun => ("POCKET_OVERRUN", new[] { "$PLACE$ Pocket Overrun", "$E$ Troops Overrun $PLACE$ Pocket" }, new[]
			{
				"$E$ forces overran the pocket around $PLACE$ on $DATE$, $DAYS$ after the ring closed.",
				"The pocket around $PLACE$, held by $T$ troops since $FORMED$, was overrun on $DATE$.",
			}),
			EPocketEnd.Relieved => ("POCKET_RELIEVED", new[] { "$T$ Troops at $PLACE$ Relieved", "Pocket at $PLACE$ Relieved" }, new[]
			{
				"The $T$ troops cut off around $PLACE$ since $FORMED$ were relieved on $DATE$.",
				"The ring around $PLACE$ was broken on $DATE$, and the $T$ troops inside, cut off since $FORMED$, are free again.",
			}),
			_ => ("POCKET_BROKE_OUT", new[] { "$T$ Troops Break Out at $PLACE$", "Break-Out at $PLACE$" }, new[]
			{
				"The $T$ troops trapped around $PLACE$ broke out on $DATE$, $DAYS$ after the ring closed.",
				"$T$ troops cut off around $PLACE$ since $FORMED$ fought their way out on $DATE$.",
			}),
		};
		var headline = Say(family + "_HEAD", heads, Pick(family + "_HEAD", heads.Length, s.Id), values);
		int way = outcome == EPocketEnd.Overrun && e.Length == 0 ? 1 : Pick(family + "_BODY", bodies.Length, s.Id, s.Hour);
		var body = Dateline(place, s.Hour);
		body.AddRange(Capitalised(Say(family + "_BODY", bodies, way, values)));
		// What the trapped side lost: printed where it is not the paper's own side's.
		if (divisionsLost > 0 && !_slant.Friend(trapped, s.Hour))
		{
			body.AddRange(divisionsLost == 1
				? P(_w.Text("WIKI_PAPER_POCKET_LOST_ONE", " One division was lost in it."))
				: P(_w.Text("WIKI_PAPER_POCKET_LOST", " $N$ divisions were lost in it.", ("N", CWikiWords.Capital(_w.Count(divisionsLost))))));
		}
		if (outcome is EPocketEnd.Destroyed or EPocketEnd.Overrun)
		{
			body.AddRange(P(_w.Text("WIKI_PAPER_POCKET_HELD", " When it formed it held $MEN$.", ("MEN", Men(men)))));
		}
		return (headline, body, MainLine(PocketLink(s.Id, row)));
	}

	// ---- Wars ---------------------------------------------------------------------------------------------------------

	private static readonly string[] WarHeads = { "$A$ Declares War on $B$", "$A$ and $B$ at War", "War Between $A$ and $B$" };
	private static readonly string[] WarBodies =
	{
		"$A$ declared war on $B$ on $DATE$.",
		"War broke out between $A$ and $B$ on $DATE$, when the $ADJ$ government declared war.",
	};

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellWarBegun(CWikiPaperStory s)
	{
		CPlaythroughTable started = _r.T("war_started"), sides = _r.T("war_side");
		(string a, string b) = Parties(s);
		var headline = Say("WAR_HEAD", WarHeads, Pick("WAR_HEAD", WarHeads.Length, s.Id), ("A", P(_r.Country(a))), ("B", P(_r.Country(b))));
		int way = Pick("WAR_BODY", WarBodies.Length, s.Id, s.Hour);
		var body = Dateline(CapitalOf(a, s.Hour), s.Hour);
		body.AddRange(Capitalised(Say("WAR_BODY", WarBodies, way, ("A", Prose(_r, a)), ("B", Prose(_r, b)), ("DATE", P(Day(s.Hour))), ("ADJ", P(_r.Adjective(a))))));
		// Those who came in with each side as it was declared.
		var joined = sides.Where(CWikiRecord.C(sides, "war"), s.Id).Where(row => sides.Hours[row] == s.Hour && sides[row, CWikiRecord.C(sides, "joined")] == 1)
			.Select(row => (Tag: _r.Text(sides[row, CWikiRecord.C(sides, "country")]), Side: sides[row, CWikiRecord.C(sides, "attacking")] == 1 ? 1 : 2))
			.Where(x => x.Tag != a && x.Tag != b).Distinct().ToList();
		List<List<CWikiRun>> with1 = joined.Where(x => x.Side == 1).Select(x => Prose(_r, x.Tag)).ToList(), with2 = joined.Where(x => x.Side == 2).Select(x => Prose(_r, x.Tag)).ToList();
		// Each side as it stood that hour (CWikiWarSide), as the war's map, its course and the day's page name it: its leader's
		// faction - "the Allies' side" - else its leader's, "Germany's side".
		var joiners = joined.Select(x => x.Tag).ToList();
		List<CWikiRun> On(int side) => CWikiWarSide.Possessive(_r, CWikiWarSide.At(_r, s.Id, side, s.Hour, joiners) is { Leader.Length: > 0 } then
			? then : (side == 1 ? a : b, ""));
		if (with1.Count > 0 && with2.Count > 0)
		{
			body.AddRange(Capitalised(_w.Runs("WIKI_PAPER_WAR_JOINED_BOTH_ON", " $X$ entered the war on $A$ the same day, and $Y$ on $B$.",
				("X", List(_w, with1)), ("A", On(1)), ("Y", List(_w, with2)), ("B", On(2)))));
		}
		else if (with1.Count > 0 || with2.Count > 0)
		{
			body.AddRange(_w.Runs("WIKI_PAPER_WAR_JOINED_ONE_ON", " $X$ entered the war on $A$ the same day.",
				("X", Capitalised(List(_w, with1.Count > 0 ? with1 : with2))), ("A", On(with1.Count > 0 ? 1 : 2))));
		}
		return (headline, body, MainLine(War(_r, s.Id)));
	}

	/// <summary>A declaration's two parties: its row's, or for one the record lacks, the leaders of the war's sides.</summary>
	private (string A, string B) Parties(CWikiPaperStory s)
	{
		CPlaythroughTable started = _r.T("war_started");
		return s.Row >= 0
			? (_r.Text(started[s.Row, CWikiRecord.C(started, "attacker")]), _r.Text(started[s.Row, CWikiRecord.C(started, "defender")]))
			: (Leading(s.Id, 1), Leading(s.Id, 2));
	}

	/// <summary>The country that leads a side of a war: the one that declared it, or the one declared on.</summary>
	private string Leading(int war, int side)
	{
		CPlaythroughTable started = _r.T("war_started");
		int row = started.Where(CWikiRecord.C(started, "war"), war).FirstOrDefault(-1);
		if (row >= 0)
		{
			return _r.Text(started[row, CWikiRecord.C(started, side == 1 ? "attacker" : "defender")]);
		}
		return war >= 1 && war <= _r.State.Wars.Count && (side == 1 ? _r.State.Wars[war - 1].Attackers : _r.State.Wars[war - 1].Defenders) is { Count: > 0 } list
			? list[0].Value : "";
	}

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellWarJoined(CWikiPaperStory s)
	{
		List<string> joiners = s.Concerns;
		// The sides as they stood at the hour it joined (CWikiWarSide): by their leaders' factions, else by who began the war
		// on them while still in it, else by the first of them still in it - not by a country that had already gone.
		var leadSide = CWikiWarSide.At(_r, s.Id, s.Detail, s.Hour, joiners);
		var enemySide = CWikiWarSide.At(_r, s.Id, 3 - s.Detail, s.Hour);
		string lead = leadSide.Leader, enemy = enemySide.Leader;
		// A headline names a country bare, and a faction with its article: "Turkey Joins the Allies in the War".
		string Headed((string Leader, string Faction) side) => side.Faction.Length > 0 ? CWikiWarSide.Name(_r, side) : _r.Country(side.Leader);
		List<CWikiRun> headline;
		if (joiners.Count == 1)
		{
			string[] heads = enemy.Length > 0 ? new[] { "$J$ Enters the War", "$J$ at War With $E$", "$J$ Joins $L$ in the War" } : new[] { "$J$ Enters the War" };
			headline = Say("JOINED_HEAD", heads, Pick("JOINED_HEAD", heads.Length, s.Id, s.Hour), ("J", P(_r.Country(joiners[0]))), ("E", P(Headed(enemySide))),
				("L", P(Headed(leadSide))));
		}
		else
		{
			headline = joiners.Count == 2
				? P(_w.Text("WIKI_PAPER_JOINED_HEAD_TWO", "$J$ and $K$ Enter the War", ("J", _r.Country(joiners[0])), ("K", _r.Country(joiners[1]))))
				: P(_w.Text("WIKI_PAPER_JOINED_HEAD_MANY", "$N$ Countries Enter the War", ("N", CWikiWords.Capital(_w.Count(joiners.Count)))));
		}
		var who = List(_w, joiners.Select(t => Prose(_r, t)));
		string[] bodies = lead.Length > 0
			? new[] { "$J$ entered the $WAR$ on $DATE$ on the side of $L$.", "$J$ joined $L$ in the $WAR$ on $DATE$." }
			: new[] { "$J$ entered the $WAR$ on $DATE$." };
		var body = Dateline(joiners.Count == 1 ? CapitalOf(joiners[0], s.Hour) : "", s.Hour);
		body.AddRange(Capitalised(Say("JOINED_BODY", bodies, Pick("JOINED_BODY", bodies.Length, s.Id, s.Hour), ("J", who), ("WAR", War(_r, s.Id)), ("DATE", P(Day(s.Hour))),
			("L", CWikiWarSide.NameRuns(_r, leadSide)))));
		if (enemy.Length > 0 && !joiners.Contains(enemy))
		{
			body.AddRange(_w.Runs(joiners.Count == 1 ? "WIKI_PAPER_JOINED_AGAINST_ONE" : "WIKI_PAPER_JOINED_AGAINST", joiners.Count == 1
				? " It is now at war with $E$." : " They are now at war with $E$.", ("E", CWikiWarSide.NameRuns(_r, enemySide))));
		}
		return (headline, body, MainLine(War(_r, s.Id)));
	}

	/// <summary>How long a war had lasted when it ended, from its declaration where the record has it.</summary>
	private List<CWikiRun> Lasted(int war, long end)
	{
		CPlaythroughTable started = _r.T("war_started");
		int row = started.Where(CWikiRecord.C(started, "war"), war).FirstOrDefault(-1);
		return row < 0 ? new() : P(_w.Text("WIKI_PAPER_WAR_LASTED", " The war had lasted $N$.", ("N", DaysText(CWikiRecord.Days(started.Hours[row], end)))));
	}

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellWarEnded(CWikiPaperStory s)
	{
		CPlaythroughTable ended = _r.T("war_ended"), owners = _r.T("province_owner");
		string a = _r.Text(ended[s.Row, CWikiRecord.C(ended, "country")]), b = _r.Text(ended[s.Row, CWikiRecord.C(ended, "by")]);
		List<CWikiRun> headline, body;
		if (s.Kind == EWikiPaperStory.Peace && a.Length > 0 && b.Length > 0)
		{
			string[] heads = { "Peace Between $A$ and $B$", "$A$ and $B$ Make Peace", "War Between $A$ and $B$ Ends" };
			headline = Say("PEACE_HEAD", heads, Pick("PEACE_HEAD", heads.Length, s.Id), ("A", P(_r.Country(a))), ("B", P(_r.Country(b))));
			string[] bodies = { "The war between $A$ and $B$ ended on $DATE$ with a peace.", "$A$ and $B$ made peace on $DATE$, ending the $WAR$." };
			body = Dateline(CapitalOf(b, s.Hour), s.Hour);
			body.AddRange(Capitalised(Say("PEACE_BODY", bodies, Pick("PEACE_BODY", bodies.Length, s.Id, s.Hour), ("A", Prose(_r, a)), ("B", Prose(_r, b)), ("DATE", P(Day(s.Hour))),
				("WAR", War(_r, s.Id)))));
			// What the peace moved: the provinces whose owner changed by it in its hour.
			(int from, int to) = owners.Between(s.Hour, s.Hour + 1);
			int moved = Enumerable.Range(from, to - from).Count(row => owners[row, CWikiRecord.C(owners, "how")] == (int)ESettlement.Peace);
			body.AddRange(moved == 0 ? P(_w.Text("WIKI_PAPER_PEACE_NO_LAND", " No province changed hands."))
				: P(_w.Text("WIKI_PAPER_PEACE_LAND", " $N$ changed hands under its terms.", ("N", CWikiWords.Capital(_w.Counted(moved, "WIKI_N_PROVINCES", "province", "provinces"))))));
		}
		else
		{
			headline = P(_w.Text("WIKI_PAPER_WAR_OVER_HEAD", "$WAR$ Over", ("WAR", _r.WarName(s.Id))));
			body = Dateline("", s.Hour);
			body.AddRange(_w.Runs("WIKI_PAPER_WAR_OVER_BODY", "The $WAR$ ended on $DATE$.", ("WAR", War(_r, s.Id)), ("DATE", P(Day(s.Hour)))));
		}
		body.AddRange(Lasted(s.Id, s.Hour));
		return (headline, body, MainLine(War(_r, s.Id)));
	}

	/// <summary>" The surrender ended the War of X." where the war ended within a day of it.</summary>
	private List<CWikiRun> EndedTheWar(string country, long hour, string key, string english)
	{
		CPlaythroughTable ended = _r.T("war_ended");
		int code = _r.Record.Texts.Find(country);
		int row = code == 0 ? -1 : ended.Where(CWikiRecord.C(ended, "country"), code).FirstOrDefault(x => Math.Abs(ended.Hours[x] - hour) <= CGameState.HoursPerDay, -1);
		return row < 0 ? new() : _w.Runs(key, english, ("WAR", War(_r, ended[row, CWikiRecord.C(ended, "war")])));
	}

	/// <summary>
	/// The surrender a country made in the issue's days up to an hour, which its annexation or its being made a puppet then
	/// tells in one sentence with it: its hour and to whom, or none.
	/// </summary>
	private (long Hour, string To)? Surrendered(string country, long hour)
	{
		CPlaythroughTable surrenders = _r.T("surrender");
		int code = _r.Record.Texts.Find(country);
		int row = code == 0 ? -1 : surrenders.Where(CWikiRecord.C(surrenders, "country"), code, _issue.From, hour + 1).LastOrDefault(-1);
		return row < 0 ? null : (surrenders.Hours[row], _r.Text(surrenders[row, CWikiRecord.C(surrenders, "to")]));
	}

	/// <summary>"the same day", or "on 3 October": the second of two things told in one sentence.</summary>
	private string Then(long first, long hour) => first / CGameState.HoursPerDay == hour / CGameState.HoursPerDay
		? _w.Text("WIKI_PAPER_SAME_DAY", "the same day") : _w.Text("WIKI_PAPER_ON_DAY", "on $DATE$", ("DATE", Day(hour)));

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellSurrender(CWikiPaperStory s)
	{
		CPlaythroughTable surrenders = _r.T("surrender");
		string c = _r.Text(surrenders[s.Row, CWikiRecord.C(surrenders, "country")]), to = _r.Text(surrenders[s.Row, CWikiRecord.C(surrenders, "to")]);
		long occupied = surrenders[s.Row, CWikiRecord.C(surrenders, "occupied")];
		string share = occupied >= 1000 ? _w.Text("WIKI_PAPER_ALL", "all") : occupied <= 0 ? _w.Text("WIKI_PAPER_NONE", "none")
			: _w.Text("WIKI_PAPER_PER_CENT", "$N$ per cent", ("N", occupied % 10 == 0 ? (occupied / 10).ToString() : $"{occupied / 10}.{occupied % 10}"));
		string[] heads = { "$C$ Surrenders", "$C$ Capitulates", "$C$ Lays Down Its Arms" };
		var headline = Say("SURRENDER_HEAD", heads, Pick("SURRENDER_HEAD", heads.Length, s.Row), ("C", P(_r.Country(c))));
		string[] bodies = to.Length > 0
			? new[] { "$C$ surrendered to $TO$ on $DATE$, with $SHARE$ of its victory points in enemy hands.",
				"$C$ capitulated to $TO$ on $DATE$, when the enemy held $SHARE$ of its victory points." }
			: new[] { "$C$ surrendered on $DATE$, with $SHARE$ of its victory points in enemy hands." };
		var body = Dateline(CapitalOf(c, s.Hour), s.Hour);
		body.AddRange(Capitalised(Say("SURRENDER_BODY", bodies, Pick("SURRENDER_BODY", bodies.Length, s.Row, s.Hour), ("C", Prose(_r, c)), ("TO", Prose(_r, to)), ("DATE", P(Day(s.Hour))),
			("SHARE", P(share)))));
		body.AddRange(EndedTheWar(c, s.Hour, "WIKI_PAPER_SURRENDER_ENDED", " The surrender ended the $WAR$."));
		return (headline, body, MainLine(s.War != 0 ? War(_r, s.War) : CountryName(_r, c)));
	}


	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellAnnexed(CWikiPaperStory s)
	{
		CPlaythroughTable annexed = _r.T("annexed"), owners = _r.T("province_owner");
		string c = _r.Text(annexed[s.Row, CWikiRecord.C(annexed, "country")]), by = _r.Text(annexed[s.Row, CWikiRecord.C(annexed, "by")]);
		string[] heads = { "$BY$ Annexes $C$", "$C$ Annexed by $BY$", "$C$ Passes to $BY$" };
		var headline = Say("ANNEXED_HEAD", heads, Pick("ANNEXED_HEAD", heads.Length, s.Row), ("C", P(_r.Country(c))), ("BY", P(_r.Country(by))));
		string[] bodies = { "$C$ was annexed by $BY$ on $DATE$.", "$BY$ annexed $C$ on $DATE$." };
		var body = Dateline(CapitalOf(by, s.Hour), s.Hour);
		var surrendered = Surrendered(c, s.Hour);
		body.AddRange(Capitalised(surrendered is { } gave
			? _w.Runs("WIKI_PAPER_SURRENDERED_ANNEXED", "$C$ surrendered to $TO$ on $SDATE$ and was annexed by $BY$ $THEN$.", ("C", Prose(_r, c)), ("TO", Prose(_r, gave.To)),
				("SDATE", P(Day(gave.Hour))), ("BY", Prose(_r, by)), ("THEN", P(Then(gave.Hour, s.Hour))))
			: Say("ANNEXED_BODY", bodies, Pick("ANNEXED_BODY", bodies.Length, s.Row, s.Hour), ("C", Prose(_r, c)), ("BY", Prose(_r, by)), ("DATE", P(Day(s.Hour))))));
		// Its land as it passed: the provinces it owned that changed owner in that hour.
		int code = _r.Record.Texts.Find(c);
		int moved = code == 0 ? 0 : owners.Where(CWikiRecord.C(owners, "from"), code, s.Hour, s.Hour + 1).Count;
		if (moved > 0)
		{
			body.AddRange(_w.Runs("WIKI_PAPER_ANNEXED_LAND", " $N$ passed to $BY$.", ("N", P(CWikiWords.Capital(_w.Counted(moved, "WIKI_N_PROVINCES", "province", "provinces")))),
				("BY", Prose(_r, by))));
		}
		body.AddRange(EndedTheWar(c, s.Hour, "WIKI_PAPER_ANNEXED_ENDED", " The annexation ended the $WAR$."));		return (headline, body, MainLine(CountryName(_r, c)));
	}

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellPuppet(CWikiPaperStory s)
	{
		CPlaythroughTable overlords = _r.T("overlord");
		string c = _r.Text(overlords[s.Row, CWikiRecord.C(overlords, "country")]), by = _r.Text(overlords[s.Row, CWikiRecord.C(overlords, "to")]);
		string[] heads = { "$C$ Becomes a Puppet of $BY$", "$C$ Under $ADJ$ Control" };
		var headline = Say("PUPPET_HEAD", heads, Pick("PUPPET_HEAD", heads.Length, s.Row), ("C", P(_r.Country(c))), ("BY", P(_r.Country(by))), ("ADJ", P(_r.Adjective(by))));
		var body = Dateline(CapitalOf(c, s.Hour), s.Hour);
		var surrendered = Surrendered(c, s.Hour);
		body.AddRange(Capitalised(surrendered is { } gave
			? gave.To == by
				? _w.Runs("WIKI_PAPER_SURRENDERED_PUPPET_SAME", "$C$ surrendered to $BY$ on $SDATE$ and was made its puppet $THEN$.", ("C", Prose(_r, c)), ("BY", Prose(_r, by)),
					("SDATE", P(Day(gave.Hour))), ("THEN", P(Then(gave.Hour, s.Hour))))
				: _w.Runs("WIKI_PAPER_SURRENDERED_PUPPET", "$C$ surrendered to $TO$ on $SDATE$ and was made a puppet of $BY$ $THEN$.", ("C", Prose(_r, c)), ("TO", Prose(_r, gave.To)),
					("SDATE", P(Day(gave.Hour))), ("BY", Prose(_r, by)), ("THEN", P(Then(gave.Hour, s.Hour))))
			: _w.Runs("WIKI_PAPER_PUPPET_BODY", "$C$ became a puppet of $BY$ on $DATE$.", ("C", Prose(_r, c)), ("BY", Prose(_r, by)), ("DATE", P(Day(s.Hour))))));
		body.AddRange(surrendered is not null
			? EndedTheWar(c, s.Hour, "WIKI_PAPER_SURRENDER_ENDED_ITS", " Its surrender ended the $WAR$.")
			: EndedTheWar(c, s.Hour, "WIKI_PAPER_PUPPET_ENDED", " It has left the $WAR$."));
		return (headline, body, MainLine(CountryName(_r, c)));
	}

	/// <summary>A pact made or a non-aggression pact ended (<see cref="CWikiPacts"/>): its headline, and its sentence under the first country's capital.</summary>
	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellPact(CWikiPaperStory s)
	{
		CPlaythroughTable pact = _r.T("pact");
		var kind = (EPact)pact[s.Row, CWikiRecord.C(pact, "pact")];
		bool made = pact[s.Row, CWikiRecord.C(pact, "made")] == 1;
		string a = _r.Text(pact[s.Row, CWikiRecord.C(pact, "country")]), b = _r.Text(pact[s.Row, CWikiRecord.C(pact, "other")]);
		string[] heads = (kind, made) switch
		{
			(EPact.Alliance, _) => new[] { "$A$ and $B$ in Alliance", "Alliance Between $A$ and $B$" },
			(EPact.NonAggression, true) => new[] { "$A$ and $B$ Sign Non-Aggression Pact", "Pact of Non-Aggression Between $A$ and $B$" },
			(EPact.NonAggression, false) => new[] { "Pact Between $A$ and $B$ at an End", "$A$ and $B$: Non-Aggression Pact Ends" },
			(EPact.Guarantee, _) => new[] { "$A$ Guarantees $B$", "$A$ Pledges to Defend $B$" },
			_ => new[] { "$A$ to Send Lend-Lease to $B$", "Lend-Lease for $B$" },
		};
		string family = "PACT_HEAD_" + kind.ToString().ToUpperInvariant() + (made ? "" : "_ENDED");
		var headline = Say(family, heads, Pick(family, heads.Length, s.Row), ("A", P(_r.Country(a))), ("B", P(_r.Country(b))));
		var body = Dateline(CapitalOf(a, s.Hour), s.Hour);
		body.AddRange(CWikiPacts.Sentence(_r, kind, a, b, made));
		body.AddRange(PactSecond(kind, a, b, made, s.Hour));
		return (headline, body, MainLine(CountryName(_r, a)));
	}

	/// <summary>
	/// A pact story's second sentence, where the record gives its figure: for a pact made, the two countries' industry
	/// together as both were last counted on one month's first; for a pact ended, the day it was made, where the record
	/// knows it - none for one standing as the record began with no date of its own.
	/// </summary>
	private List<CWikiRun> PactSecond(EPact kind, string a, string b, bool made, long hour)
	{
		if (made)
		{
			CPlaythroughTable months = _r.T("country_month");
			(long Ic, long Hour)? Counted(string tag)
			{
				int code = _r.Record.Texts.Find(tag);
				List<int> rows = code == 0 ? new() : months.Where(CWikiRecord.C(months, "country"), code, 0, hour + 1);
				return rows.Count == 0 ? null : (months[rows[^1], CWikiRecord.C(months, "ic")], months.Hours[rows[^1]]);
			}
			if (Counted(a) is { } ca && Counted(b) is { } cb && ca.Hour == cb.Hour)
			{
				return Plain(" " + _w.Text("WIKI_PAPER_PACT_IC", "Between them the two countries had $N$ IC on $DATE$.",
					("N", CWikiWords.Figure(ca.Ic + cb.Ic)), ("DATE", Day(ca.Hour))));
			}
			return new List<CWikiRun>();
		}
		CWikiPacts.CSpan? span = CWikiPacts.Spans(_r, a).LastOrDefault(p => p.Kind == kind && p.Country == a && p.Other == b && p.To == hour);
		long began = span is null ? 0 : !span.Standing ? span.From : span.Since;
		return began > 0 ? Plain(" " + _w.Text("WIKI_PAPER_PACT_STOOD", "It had been in force since $DATE$.", ("DATE", _w.Date(began)))) : new List<CWikiRun>();
	}

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellAlliance(CWikiPaperStory s)
	{
		CPlaythroughTable factions = _r.T("faction");
		string c = _r.Text(factions[s.Row, CWikiRecord.C(factions, "country")]), f = _w.Game(_r.Text(factions[s.Row, CWikiRecord.C(factions, "to")]));
		string[] heads = { "$C$ Joins the $F$", "$C$ in the $F$" };
		var headline = Say("ALLIANCE_HEAD", heads, Pick("ALLIANCE_HEAD", heads.Length, s.Row), ("C", P(_r.Country(c))), ("F", P(f)));
		string[] bodies = { "$C$ joined the $F$ on $DATE$.", "$C$ became a member of the $F$ on $DATE$." };
		var body = Dateline(CapitalOf(c, s.Hour), s.Hour);
		body.AddRange(Capitalised(Say("ALLIANCE_BODY", bodies, Pick("ALLIANCE_BODY", bodies.Length, s.Row, s.Hour), ("C", Prose(_r, c)), ("F", P(f)), ("DATE", P(Day(s.Hour))))));
		return (headline, body, MainLine(CountryName(_r, c)));
	}

	// ---- At sea -------------------------------------------------------------------------------------------------------

	/// <summary>
	/// A ship by its type and name, as a story tells it. Where the game's word for the type is the common noun its key
	/// spells, or the key's first words - <c>heavy_cruiser</c> "Heavy Cruiser", BlackICE's <c>destroyer_actual</c>
	/// "Destroyer" - it goes before the name in lower case: "the heavy cruiser Blücher". Any other word - a class's name
	/// ("RM Giulio Cesare"), a plural ("Destroyers"), a short form ("SH Battleship"), a key the localisation lacks - is
	/// never bent: it stands after the name in brackets as the game words it, as the stories give it
	/// (<see cref="Stories.CWikiGiantKillerPattern.Typed"/>), "RN Giulio Cesare (BB) (RM Giulio Cesare)". With
	/// <paramref name="article"/>, "the" before it, but not before a name that carries its navy's prefix ("HMS Hood").
	/// A ship the record has no name for is "a heavy cruiser", or "a ship (Destroyers)".
	/// </summary>
	public static List<CWikiRun> TypedShip(CWikiRecord r, int ship, string type, bool link, bool article)
	{
		CWikiWords w = r.Words;
		string word = type.Length == 0 ? w.Text("WIKI_SHIP_LOWER", "ship") : w.Has(type) ? w.Game(type) : type;
		string[] said = word.ToLowerInvariant().Split(' '), keyed = type.ToLowerInvariant().Split('_');
		bool common = type.Length == 0 || said.Length <= keyed.Length && said.Select((x, i) => x == keyed[i]).All(x => x);
		string name = r.Brigade(ship).Name;
		if (name.Length == 0)
		{
			string lower = common ? word.ToLowerInvariant() : w.Text("WIKI_SHIP_LOWER", "ship");
			string a = w.Text("WIKI_PAPER_A_SHIP", "$A$ $TYPE$", ("A", w.A(lower)), ("TYPE", lower));
			return P(common ? a : $"{a} ({word})");
		}
		List<CWikiRun> named = link ? Ship(r, ship) : P(name);
		if (common)
		{
			return Join(P((article ? w.Text("WIKI_THE", "the") + " " : "") + word.ToLowerInvariant() + " "), named);
		}
		string the = article ? Stories.CWikiGiantKillerPattern.TheShip(w, name, capital: false) : name;
		return the.Length > name.Length ? Join(P(the[..^name.Length]), named, P($" ({word})")) : Join(named, P($" ({word})"));
	}

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellShipsSunk(CWikiPaperStory s)
	{
		CPlaythroughTable sunk = _r.T("ship_sunk");
		var ships = s.Rows.Select(row => (Ship: sunk[row, CWikiRecord.C(sunk, "brigade")], Type: _r.Text(sunk[row, CWikiRecord.C(sunk, "type")]),
			By: sunk[row, CWikiRecord.C(sunk, "by")], Hour: (long)sunk.Hours[row])).ToList();
		CWikiCamp owner = Owners(s);
		string waters = Waters(s.Province);
		string TypeName(string type) => type.Length > 0 ? _w.Game(type) : _w.Text("WIKI_SHIP_LOWER", "ship");
		List<CWikiRun> Named((int Ship, string Type, int By, long Hour) x, bool link) => TypedShip(_r, x.Ship, x.Type, link, article: false);
		List<CWikiRun> headline, body = Dateline("", s.Hour);
		if (ships.Count == 1)
		{
			var x = ships[0];
			string name = _r.Brigade(x.Ship).Name, type = TypeName(x.Type);
			string[] heads = name.Length > 0 ? new[] { "$O$ $TYPE$ $NAME$ Sunk", "$NAME$ Sunk", "$O$ $TYPE$ Sunk $WATERS$" } : new[] { "$O$ $TYPE$ Sunk $WATERS$" };
			headline = Say(name.Length > 0 ? "SHIP_HEAD" : "SHIP_HEAD_UNNAMED", heads, Pick("SHIP_HEAD", heads.Length, x.Ship),
				("O", P(Lead(s.Losers))), ("TYPE", P(type)), ("NAME", P(name)), ("WATERS", P(waters)));
			// "The German Hood", or for a side with no adjective "The Allies' Hood".
			string[] bodies = owner.NounOnly ? new[] { "$O$ $SHIP$ was sunk $WATERS$ on $DATE$.", "$O$ $SHIP$ went down $WATERS$ on $DATE$." }
				: new[] { "The $O$ $SHIP$ was sunk $WATERS$ on $DATE$.", "The $O$ $SHIP$ went down $WATERS$ on $DATE$." };
			body.AddRange(Say(owner.NounOnly ? "SHIP_BODY_NOUN" : "SHIP_BODY", bodies, Pick("SHIP_BODY", bodies.Length, x.Ship, x.Hour),
				("O", P(owner.NounOnly ? Owner(owner) : owner.Adjective)), ("SHIP", Named(x, link: false)), ("WATERS", P(waters)), ("DATE", P(Day(x.Hour)))));
			if (x.By != 0)
			{
				body.AddRange(Join(P(name.Length > 0 ? _w.Text("WIKI_PAPER_SHE_WAS_SUNK_BY", " She was sunk by ") : _w.Text("WIKI_PAPER_IT_WAS_SUNK_BY", " It was sunk by ")),
					CWikiShipPage.Firer(_r, x.By, x.Hour), P(".")));
			}
			return (headline, body, MainLine(name.Length > 0 ? Ship(_r, x.Ship) : Battle(_r, s.Id)));
		}
		string[] manyHeads = { "$N$ $O$ Ships Sunk $WATERS$", "$N$ $O$ Warships Sunk", "$O$ Navy Loses $N$ Ships" };
		headline = Say("SHIPS_HEAD", manyHeads, Pick("SHIPS_HEAD", manyHeads.Length, s.Id, s.Detail), ("N", P(HeadCount(ships.Count))), ("O", P(Lead(s.Losers))),
			("WATERS", P(waters)));
		long first = ships.Min(x => x.Hour), last = ships.Max(x => x.Hour);
		string when = first / CGameState.HoursPerDay == last / CGameState.HoursPerDay ? _w.Text("WIKI_PAPER_ON_DAY", "on $DATE$", ("DATE", Day(last)))
			: _w.Text("WIKI_PAPER_BETWEEN_DAYS", "between $A$ and $B$", ("A", Day(first)), ("B", Day(last)));
		// The ships by name, the capital ships first, at most five; the rest counted.
		var named = ships.OrderBy(x => CWikiPaperDesk.IsCapitalShip(_r, x.Type) ? 0 : 1).ThenBy(x => x.Hour).ThenBy(x => x.Ship).ToList();
		var listed = named.Take(5).Select(x => TypedShip(_r, x.Ship, x.Type, link: true, article: true)).ToList();
		if (named.Count > 5)
		{
			listed.Add(P(_w.Counted(named.Count - 5, "WIKI_PAPER_N_OTHERS", "other", "others")));
		}
		body.AddRange(CWikiCamp.Runs(_w, owner.NounOnly, "WIKI_PAPER_SHIPS_BODY", "$N$ $O$ ships were sunk $WATERS$ $WHEN$: $LIST$.",
			"$N$ ships of $O$ were sunk $WATERS$ $WHEN$: $LIST$.", ("N", P(CWikiWords.Capital(_w.Count(ships.Count)))), ("O", P(owner.Word(owner.NounOnly))),
			("WATERS", P(waters)), ("WHEN", P(when)), ("LIST", List(_w, listed))));
		return (headline, body, MainLine(Battle(_r, s.Id)));
	}

	private (List<CWikiRun>, List<CWikiRun>, List<CWikiRun>) TellConvoys(CWikiPaperStory s)
	{
		CPlaythroughTable raids = _r.T("convoy_raid");
		int C(string column) => CWikiRecord.C(raids, column);
		string raider = s.Winners[0], convoy = s.Losers[0];
		long escorts = s.Rows.Sum(row => (long)raids[row, C("escorts_before")] - raids[row, C("escorts_after")]);
		long transports = s.Rows.Sum(row => (long)raids[row, C("transports_before")] - raids[row, C("transports_after")]);
		long total = escorts + transports;
		string[] heads = total == 1 ? new[] { "$C$ Convoy Ship Sunk", "$R$ Raiders Sink a Convoy Ship" } : new[] { "$N$ $C$ Convoy Ships Sunk", "$R$ Raiders Sink $N$ Ships" };
		var headline = Say(total == 1 ? "CONVOY_HEAD_ONE" : "CONVOY_HEAD", heads, Pick("CONVOY_HEAD", heads.Length, s.Id, total), ("C", P(_r.Adjective(convoy))),
			("R", P(_r.Adjective(raider))), ("N", P(HeadCount(total))));
		var parts = new List<string>();
		if (escorts > 0)
		{
			parts.Add(_w.Counted(escorts, "WIKI_PAPER_N_ESCORTS", "escort", "escorts"));
		}
		if (transports > 0)
		{
			parts.Add(_w.Counted(transports, "WIKI_PAPER_N_TRANSPORTS", "transport", "transports"));
		}
		var body = Dateline("", s.Hour);
		body.AddRange(P(_w.Text("WIKI_PAPER_CONVOY_BODY", "$R$ raiders sank $SHIPS$ of $C$ convoys in the week to $DATE$.", ("R", CWikiWords.Capital(_r.Adjective(raider))),
			("SHIPS", _w.And(parts)), ("C", _r.Adjective(convoy)), ("DATE", Day(_issue.To - 1)))));
		// Who sank them: the one raider that did, or the one that sank most where several did.
		var byUnit = s.Rows.GroupBy(row => raids[row, C("unit")]).Select(g => (Unit: g.Key, Sunk: g.Sum(row => (long)CWikiPaperDesk.SunkIn(raids, row))))
			.Where(x => x.Sunk > 0).OrderByDescending(x => x.Sunk).ThenBy(x => x.Unit).ToList();
		if (byUnit.Count == 1)
		{
			body.AddRange(total == 1
				? _w.Runs("WIKI_PAPER_CONVOY_BY_ONE", " It was sunk by $UNIT$.", ("UNIT", Unit(_r, byUnit[0].Unit)))
				: _w.Runs("WIKI_PAPER_CONVOY_BY", " All were sunk by $UNIT$.", ("UNIT", Unit(_r, byUnit[0].Unit))));
		}
		else if (byUnit.Count > 1 && byUnit[0].Sunk > byUnit[1].Sunk)
		{
			body.AddRange(_w.Runs("WIKI_PAPER_CONVOY_TOP", " $UNIT$ sank $N$ of them.", ("UNIT", Unit(_r, byUnit[0].Unit)), ("N", P(_w.Count(byUnit[0].Sunk)))));
		}
		int beaten = s.Rows.Count(row => raids[row, C("beaten_off")] == 1);
		if (beaten > 0 && Shown(new[] { raider }, s.Hour))
		{
			body.AddRange(P(_w.Text(beaten == 1 ? "WIKI_PAPER_CONVOY_BEATEN_ONE" : "WIKI_PAPER_CONVOY_BEATEN", beaten == 1 ? " One attack was beaten off." : " $N$ attacks were beaten off.",
				("N", CWikiWords.Capital(_w.Count(beaten))))));
		}
		return (headline, body, MainLine(Unit(_r, byUnit[0].Unit)));
	}

	// ---- In brief -----------------------------------------------------------------------------------------------------

	/// <summary>
	/// One country's raiders' week against several countries' convoys, in one line: "Italian raiders sank five convoy
	/// ships: two French, two Polish and one British."
	/// </summary>
	private List<CWikiRun> BriefConvoys(List<CWikiPaperStory> group)
	{
		var each = group.OrderByDescending(s => s.Size).ThenBy(s => s.Losers[0], StringComparer.Ordinal)
			.Select(s => P(_w.Text("WIKI_PAPER_N_OF_THEM", "$N$ $ADJ$", ("N", _w.Count(s.Size)), ("ADJ", _r.Adjective(s.Losers[0]))))).ToList();
		return _w.Runs("WIKI_PAPER_BRIEF_CONVOYS_MANY", "$R$ raiders sank $N$: $LIST$.", ("R", P(CWikiWords.Capital(_r.Adjective(group[0].Winners[0])))),
			("N", P(_w.Counted(group.Sum(s => s.Size), "WIKI_PAPER_N_CONVOY_SHIPS", "convoy ship", "convoy ships"))), ("LIST", List(_w, each)));
	}

	/// <summary>The places of a line of battles before the rest are counted.</summary>
	public const int PlacesALine = 6;

	/// <summary>
	/// Which battles "In brief" tells in one line: those one side won, or held, that took no capital or great city - the
	/// winners' adjectives and whether they held. Null for a story told alone.
	/// </summary>
	public string? BriefGroup(CWikiPaperStory s)
	{
		if (s.Kind == EWikiPaperStory.Convoys)
		{
			return "convoys:" + s.Winners[0];
		}
		if (s.Kind != EWikiPaperStory.Battle || s.Winners.Count == 0 || CWikiPaperDesk.CityTakenIn(_r, s.Id, out _))
		{
			return null;
		}
		return (_r.Victor(s.Id) == 2 ? "held:" : "won:") + Camp(s.Id, _r.Victor(s.Id)).Adjective;
	}

	/// <summary>
	/// Several battles one side won, or held, in one line, each place a link to its battle: "German forces won at Tczew,
	/// Gniezno and Mlawa." - past <see cref="PlacesALine"/>, the rest counted.
	/// </summary>
	public List<CWikiRun> BriefBattles(List<CWikiPaperStory> group)
	{
		if (group[0].Kind == EWikiPaperStory.Convoys)
		{
			return BriefConvoys(group);
		}
		bool held = _r.Victor(group[0].Id) == 2;
		var places = group.OrderBy(s => s.Hour).ThenBy(s => s.Id).Take(PlacesALine)
			.Select(s => new List<CWikiRun> { new(_r.Province(s.Province), new CWikiAddress(EWikiKind.Battle, s.Id.ToString())) }).ToList();
		if (group.Count > PlacesALine)
		{
			places.Add(P(_w.Counted(group.Count - PlacesALine, "WIKI_PAPER_N_OTHER_PLACES", "other place", "other places")));
		}
		CWikiCamp side = Camp(group[0].Id, held ? 2 : 1);
		string who = CWikiWords.Capital(side.Adjective);
		string[] ways = side.NounOnly
			? held
				? new[] { "The forces of $W$ held their ground at $LIST$.", "The forces of $W$ threw back attacks at $LIST$." }
				: new[] { "The forces of $W$ won at $LIST$.", "There were successes for $W$ at $LIST$." }
			: held
				? new[] { "$W$ forces held their ground at $LIST$.", "$W$ forces threw back attacks at $LIST$." }
				: new[] { "$W$ forces won at $LIST$.", "There were $W$ successes at $LIST$." };
		int way = Pick(held ? "BRIEF_GROUP_HELD" : "BRIEF_GROUP_WON", ways.Length, group[0].Id, group.Count);
		return Say((held ? "BRIEF_GROUP_HELD" : "BRIEF_GROUP_WON") + (side.NounOnly ? "_NOUN" : ""), ways, way,
			("W", P(side.NounOnly ? side.Noun : way == 1 && !held ? side.Adjective : who)), ("LIST", List(_w, places)));
	}

	/// <summary>A story in one sentence, for the column "In brief": its subject a link.</summary>
	public List<CWikiRun> Brief(CWikiPaperStory s)
	{
		switch (s.Kind)
		{
			case EWikiPaperStory.Battle:
			{
				int b = s.Id, victor = _r.Victor(b);
				string place = _r.Province(_r.Eng(b).Province);
				var link = new List<CWikiRun> { new(place, new CWikiAddress(EWikiKind.Battle, b.ToString())) };
				CWikiCamp side = Camp(b, victor == 0 ? 1 : victor);
				string winners = CWikiWords.Capital(side.Adjective);
				if (CWikiPaperDesk.CityTakenIn(_r, b, out bool liberated))
				{
					CWikiCamp freer = Camp(b, victor == 2 ? 2 : 1);
					return liberated
						? CWikiCamp.Runs(_w, freer.NounOnly, "WIKI_PAPER_BRIEF_FREED", "$PLACE$ was liberated by $W$ forces.", "$PLACE$ was liberated by the forces of $W$.",
							("PLACE", link), ("W", P(freer.Word(freer.NounOnly))))
						: CWikiCamp.Runs(_w, freer.NounOnly, "WIKI_PAPER_BRIEF_FALL", "$PLACE$ fell to $W$ forces.", "$PLACE$ fell to the forces of $W$.",
							("PLACE", link), ("W", P(freer.Word(freer.NounOnly))));
				}
				// The victory graded as the battle's infobox grades it: "The Battle of Kiev ended in a decisive Axis victory."
				string victory = CWikiBattleGrade.Phrase(_r, b, side);
				CWikiCamp attackers = Camp(b, 1);
				bool nouns = victor == 2 ? CWikiCamp.Nouns(side, attackers) : side.NounOnly;
				string[] won = nouns ? new[] { "The forces of $W$ won the $B$.", "The $B$ ended in $A$ $RESULT$." } : new[] { "$W$ forces won the $B$.", "The $B$ ended in $A$ $RESULT$." };
				string[] held = nouns ? new[] { "The forces of $W$ held their ground in the $B$.", "The $B$ ended with the attack by $L$ thrown back." }
					: new[] { "$W$ forces held their ground in the $B$.", "The $B$ ended with the $L$ attack thrown back." };
				string suffix = nouns ? "_NOUN" : "";
				return victor switch
				{
					0 => _w.Runs("WIKI_PAPER_BRIEF_DRAWN", "The $B$ ended without a decision.", ("B", Battle(_r, b))),
					2 => Say("BRIEF_HELD" + suffix, held, Pick("BRIEF_HELD", held.Length, b), ("W", P(nouns ? side.Noun : winners)), ("B", Battle(_r, b)),
						("L", P(attackers.Word(nouns)))),
					_ => Capitalised(Say("BRIEF_WON" + suffix, won, Pick("BRIEF_WON", won.Length, b), ("W", P(nouns ? side.Noun : winners)), ("B", Battle(_r, b)),
						("A", P(_w.A(victory))), ("ADJ", P(side.Adjective)), ("RESULT", P(victory)))),
				};
			}
			case EWikiPaperStory.PocketFormed:
			{
				CPlaythroughTable started = _r.T("pocket_started");
				long divisions = started[s.Row, PocketColumn("divisions")];
				string t = _r.Adjective(_r.Text(started[s.Row, PocketColumn("country")]));
				return _w.Runs(divisions == 1 ? "WIKI_PAPER_BRIEF_POCKET_ONE" : "WIKI_PAPER_BRIEF_POCKET", divisions == 1 ? "$D$ was cut off in the $P$." : "$D$ were cut off in the $P$.",
					("D", P(CWikiWords.Capital(Divisions(divisions, t)))), ("P", PocketLink(s.Id, s.Row)));
			}
			case EWikiPaperStory.PocketEnded:
				return (EPocketEnd)s.Detail switch
				{
					EPocketEnd.Destroyed => _w.Runs("WIKI_PAPER_BRIEF_POCKET_DESTROYED", "The $P$ was destroyed.", ("P", PocketLink(s.Id, s.Row))),
					EPocketEnd.Overrun => _w.Runs("WIKI_PAPER_BRIEF_POCKET_OVERRUN", "The $P$ was overrun.", ("P", PocketLink(s.Id, s.Row))),
					EPocketEnd.Relieved => _w.Runs("WIKI_PAPER_BRIEF_POCKET_RELIEVED", "The $P$ was relieved.", ("P", PocketLink(s.Id, s.Row))),
					_ => _w.Runs("WIKI_PAPER_BRIEF_POCKET_BROKE_OUT", "The troops in the $P$ broke out.", ("P", PocketLink(s.Id, s.Row))),
				};
			case EWikiPaperStory.WarBegun:
			{
				(string a, string b) = Parties(s);
				return Capitalised(_w.Runs("WIKI_PAPER_BRIEF_WAR", "$A$ declared war on $B$.", ("A", Prose(_r, a)), ("B", Prose(_r, b))));
			}
			case EWikiPaperStory.WarJoined:
				return Capitalised(_w.Runs("WIKI_PAPER_BRIEF_JOINED", "$J$ entered the $WAR$.", ("J", List(_w, s.Concerns.Select(t => Prose(_r, t)))), ("WAR", War(_r, s.Id))));
			case EWikiPaperStory.Peace:
				return _w.Runs("WIKI_PAPER_BRIEF_PEACE", "The $WAR$ ended in a peace.", ("WAR", War(_r, s.Id)));
			case EWikiPaperStory.WarOver:
				return _w.Runs("WIKI_PAPER_BRIEF_WAR_OVER", "The $WAR$ ended.", ("WAR", War(_r, s.Id)));
			case EWikiPaperStory.Surrender:
				return Capitalised(_w.Runs("WIKI_PAPER_BRIEF_SURRENDER", "$C$ surrendered.", ("C", Prose(_r, s.Losers[0]))));
			case EWikiPaperStory.Annexed:
				return Capitalised(_w.Runs("WIKI_PAPER_BRIEF_ANNEXED", "$C$ was annexed by $BY$.", ("C", Prose(_r, s.Losers[0])), ("BY", Prose(_r, s.Winners[0]))));
			case EWikiPaperStory.Puppet:
				return Capitalised(_w.Runs("WIKI_PAPER_BRIEF_PUPPET", "$C$ became a puppet of $BY$.", ("C", Prose(_r, s.Losers[0])), ("BY", Prose(_r, s.Winners[0]))));
			case EWikiPaperStory.Alliance:
			{
				CPlaythroughTable factions = _r.T("faction");
				return Capitalised(_w.Runs("WIKI_PAPER_BRIEF_ALLIANCE", "$C$ joined the $F$.", ("C", Prose(_r, s.Concerns[0])),
					("F", P(_w.Game(_r.Text(factions[s.Row, CWikiRecord.C(factions, "to")]))))));
			}
			case EWikiPaperStory.Pact:
			{
				CPlaythroughTable pact = _r.T("pact");
				return CWikiPacts.Sentence(_r, (EPact)pact[s.Row, CWikiRecord.C(pact, "pact")], _r.Text(pact[s.Row, CWikiRecord.C(pact, "country")]),
					_r.Text(pact[s.Row, CWikiRecord.C(pact, "other")]), pact[s.Row, CWikiRecord.C(pact, "made")] == 1);
			}
			case EWikiPaperStory.ShipsSunk:
			{
				CPlaythroughTable sunk = _r.T("ship_sunk");
				int ship = sunk[s.Rows[0], CWikiRecord.C(sunk, "brigade")];
				string type = _r.Text(sunk[s.Rows[0], CWikiRecord.C(sunk, "type")]);
				CWikiCamp lost = Owners(s);
				if (s.Rows.Count == 1 && _r.Brigade(ship).Name.Length > 0)
				{
					// The type in brackets, as the game names it: a plural one ("Destroyers") would not agree with the verb.
					return type.Length > 0
						? CWikiCamp.Runs(_w, lost.NounOnly, "WIKI_PAPER_BRIEF_SHIP_TYPED", "The $O$ $SHIP$ ($TYPE$) was sunk.", "$O$ $SHIP$ ($TYPE$) was sunk.",
							("O", P(lost.NounOnly ? Owner(lost) : lost.Adjective)), ("TYPE", P(_w.Game(type))), ("SHIP", Ship(_r, ship)))
						: CWikiCamp.Runs(_w, lost.NounOnly, "WIKI_PAPER_BRIEF_SHIP_UNTYPED", "The $O$ ship $SHIP$ was sunk.", "$O$ ship $SHIP$ was sunk.",
							("O", P(lost.NounOnly ? Owner(lost) : lost.Adjective)), ("SHIP", Ship(_r, ship)));
				}
				return CWikiCamp.Runs(_w, lost.NounOnly, "WIKI_PAPER_BRIEF_SHIPS", "$N$ lost $SHIPS$ in the $B$.", "$N$ lost $SHIPS$ in the $B$.",
					("N", P(lost.NounOnly ? CWikiWords.Capital(lost.Noun) : CWikiWords.Capital(lost.Adjective) + " " + _w.Text("WIKI_PAPER_FORCES", "forces"))),
					("SHIPS", P(_w.Counted(s.Rows.Count, "WIKI_N_SHIPS", "ship", "ships"))), ("B", Battle(_r, s.Id)));
			}
			default:
				return _w.Runs("WIKI_PAPER_BRIEF_CONVOYS", "$R$ raiders sank $N$ of $C$ convoys.", ("R", P(CWikiWords.Capital(_r.Adjective(s.Winners[0])))),
					("N", P(_w.Counted(s.Size, "WIKI_N_SHIPS", "ship", "ships"))), ("C", P(_r.Adjective(s.Losers[0]))));
		}
	}

	/// <summary>A side named by its countries' names, each once, for two sides whose adjectives are alike: "Nationalist Spain", "Republican Spain and allies".</summary>
	private string Names(IEnumerable<string> tags)
	{
		List<string> names = tags.Select(t => (_r.TakesThe(t) ? _w.Text("WIKI_THE", "the") + " " : "") + _r.Country(t)).Distinct().ToList();
		return names.Count == 0 ? "" : names.Count <= 2 ? string.Join(_w.Text("WIKI_LIST_AND", " and "), names)
			: _w.Text("WIKI_NAME_AND_ALLIES", "$NAME$ and allies", ("NAME", names[0]));
	}
}
