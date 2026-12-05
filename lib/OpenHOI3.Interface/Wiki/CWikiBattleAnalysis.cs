using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A land battle's <b>Analysis</b> (<c>docs/mechanics/wiki.md</c>, section 4): why it went as it did, in the game's own
/// figures from the record's tallies (<see cref="CPlaythroughBattleAnalysis"/>). For each camp, the attack its units
/// brought, what each thing the hour multiplied in changed of it, in the order the game multiplies them, down to what
/// they fired - and the same for the shots their defence could meet; the shots fired, met, beyond the defence and
/// landed, set beside the dice's average; each day's tactics; and each camp's men and organisation at the start of each
/// day of fighting. A battle recorded before the tallies were kept, or none of whose engagements has one, has no section.
/// </summary>
public static class CWikiBattleAnalysis
{
	/// <summary>The things a land battle's hour multiplies in, in the order it does (<c>landcombat.md</c>, section 4).</summary>
	private static readonly string[] Order =
	{
		"BM_RIVER_PENALTY", "BM_PARATROOP_PENALTY", "BM_AMPH_PENALTY", "BM_FORT_MODIFIER", "BM_SHORE_BOMBARD", "BM_MULTIPLE",
		"BM_DIFFICULTY", "BM_EXPERIENCE", "BM_MISSION_EFFICIENCY", "BM_COMBINED_ARMS", "BM_DISSENT", "BM_LACK_OF_SUPPLIES",
		"BM_DUGIN_MODIFIER", "BM_DIVISION_PENALTY", "BM_TERRAIN", "BM_WEATHER", "BM_NIGHT_MODIFIER", "BM_LEADER_BONUS",
		"BM_ENVELOPMENT_PENALTY", "BM_ENCIRCLEMENT_PENALTY", "BM_TERRITORIAL_PRIDE",
	};

	/// <summary>A camp's sums over the battle's engagements, shot figures in hundredths of a shot, the dice's average in hundredths of a hit.</summary>
	private sealed class CCamp
	{
		public long UnitHours, Brought, Fired, Landing, StandBrought, StandHad, StandLanding, Shots, Met, Beyond, Hits, Expected;
		public readonly Dictionary<string, (long Hours, long Figure, long Attack, long Defence)> Factors = new();

		public void Factor(string key, long hours, long figure, long attack, long defence)
		{
			var was = Factors.GetValueOrDefault(key);
			Factors[key] = (was.Hours + hours, was.Figure + figure, was.Attack + attack, was.Defence + defence);
		}
	}

	/// <summary>Adds the section to a land battle's page, after its aftermath: one line in <see cref="CWikiBattlePage.Build"/>.</summary>
	public static void Add(CWikiRecord r, CWikiPage page, IReadOnlyList<int> engagements, CWikiCamp camp1, CWikiCamp camp2)
	{
		if (r.Record.TableNamed("battle_fire") is null || r.T("battle_fire") is not { } fire)
		{
			return;
		}
		CWikiWords w = r.Words;
		var camps = new[] { new CCamp(), new CCamp() };
		var tactics = new SortedDictionary<(long At, int Engagement), string?[]>();
		var days = new SortedDictionary<int, long[]>();
		var dayCounts = new SortedDictionary<int, (long Strength, long Organisation, long Brigades)[]>();
		CPlaythroughTable factor = r.T("battle_factor"), tactic = r.T("battle_tactic"), day = r.T("battle_day");
		int C(CPlaythroughTable t, string column) => CWikiRecord.C(t, column);
		bool any = false;
		foreach (int n in engagements)
		{
			int Camp(int side) => r.Camp(n, side) - 1;
			var rows = fire.Where(C(fire, "battle"), n);
			if (rows.Count > 0)
			{
				any = true;
				foreach (int row in rows)
				{
					CCamp c = camps[Camp(fire[row, C(fire, "side")])];
					long F(string column) => fire[row, C(fire, column)];
					Sum(c, F("unit_hours"), F("brought"), F("fired"), F("landing"), F("stand_brought"), F("stand_had"), F("stand_landing"),
						F("shots"), F("met"), F("beyond"), F("hits"), F("expected"));
				}
				foreach (int row in factor.Where(C(factor, "battle"), n))
				{
					long F(string column) => factor[row, C(factor, column)];
					camps[Camp(factor[row, C(factor, "side")])].Factor(r.Text(factor[row, C(factor, "factor")]), F("unit_hours"), F("figure"), F("attack"), F("defence"));
				}
				foreach (int row in tactic.Where(C(tactic, "battle"), n))
				{
					Tactic(tactics, n, tactic[row, C(tactic, "at")], Camp(tactic[row, C(tactic, "side")]), r.Text(tactic[row, C(tactic, "tactic")]),
						tactic[row, C(tactic, "countered")] != 0);
				}
				foreach (int row in day.Where(C(day, "battle"), n))
				{
					Day(dayCounts, day[row, C(day, "at")], Camp(day[row, C(day, "side")]), day[row, C(day, "strength")], day[row, C(day, "organisation")],
						day[row, C(day, "brigades")]);
				}
				continue;
			}
			if (r.Past || r.Record.OpenAnalysisOf(n) is not { } open)
			{
				continue;
			}
			any = true;
			for (int i = 0; i < 2; i++)
			{
				CPlaythroughBattleAnalysis.CSide s = open.Sides[i];
				CCamp c = camps[Camp(i + 1)];
				Sum(c, s.UnitHours, Shots(s.Brought), Shots(s.Fired), Shots(s.Landing), Shots(s.StandBrought), Shots(s.StandHad), Shots(s.StandLanding),
					s.Shots, s.Met, s.Beyond, s.Hits, CPlaythroughBattleAnalysis.Round(s.Expected, CPlaythroughBattleAnalysis.ChanceScale / CPlaythroughBattleAnalysis.Written));
				foreach ((var kind, CPlaythroughBattleAnalysis.CFactor f) in s.Factors)
				{
					c.Factor(CPlaythroughBattleAnalysis.KeyOf(kind), f.UnitHours, f.Figure, Shots(f.Attack), Shots(f.Defence));
				}
			}
			foreach (var t in open.Tactics)
			{
				Tactic(tactics, n, t.At, Camp(t.Side), t.Name, t.Countered);
			}
			foreach (var d in open.Days)
			{
				Day(dayCounts, d.At, Camp(d.Side), d.Strength, d.Organisation, d.Brigades);
			}
		}
		if (!any || camps.All(c => c.UnitHours == 0))
		{
			return;
		}
		// Each camp in a sentence by its adjective, or the sentence phrased around its name; in a heading, a column or a line by its label.
		CWikiCamp[] sides = { camp1, camp2 };
		bool nouns = CWikiCamp.Nouns(sides);
		var section = new CWikiSection(w.Text("WIKI_SECTION_ANALYSIS", "Analysis"));
		// As of a past day, an engagement still being fought is written only as it ends: the figures are those of the ones over.
		int stillFought = r.Past ? engagements.Count(n => r.Eng(n).Ongoing) : 0;
		if (stillFought > 0)
		{
			section.Blocks.Add(new CWikiBlock { Note = stillFought == 1
				? w.Text("WIKI_NOTE_ANALYSIS_OPEN", "As of this day, the figures are those of the engagements already over; the one still being fought is not in them.")
				: w.Text("WIKI_NOTE_ANALYSIS_OPEN_MANY", "As of this day, the figures are those of the engagements already over; the $N$ still being fought are not in them.",
					("N", w.Counted(stillFought, "WIKI_N_ENGAGEMENTS", "engagement", "engagements"))) });
		}
		Factors(w, section, camps, sides, nouns);
		Dice(w, section, camps, sides, nouns);
		Tactics(w, section, tactics, sides, nouns);
		Course(w, section, dayCounts, sides, nouns);
		page.Sections.Add(section);
	}

	private static long Shots(long fine) => CPlaythroughBattleAnalysis.Round(fine, CPlaythroughBattleAnalysis.Fine / CPlaythroughBattleAnalysis.Written);

	private static void Sum(CCamp c, long unitHours, long brought, long fired, long landing, long standBrought, long standHad, long standLanding,
		long shots, long met, long beyond, long hits, long expected)
	{
		c.UnitHours += unitHours;
		c.Brought += brought;
		c.Fired += fired;
		c.Landing += landing;
		c.StandBrought += standBrought;
		c.StandHad += standHad;
		c.StandLanding += standLanding;
		c.Shots += shots;
		c.Met += met;
		c.Beyond += beyond;
		c.Hits += hits;
		c.Expected += expected;
	}

	private static void Tactic(SortedDictionary<(long, int), string?[]> tactics, int engagement, long at, int camp, string name, bool countered)
	{
		if (!tactics.TryGetValue((at, engagement), out string?[]? pair))
		{
			pair = new string?[4];
			tactics[(at, engagement)] = pair;
		}
		pair[camp] = name;
		pair[camp + 2] = countered ? "1" : null;
	}

	private static void Day(SortedDictionary<int, (long, long, long)[]> days, long at, int camp, long strength, long organisation, long brigades)
	{
		int number = (int)(at / CGameState.HoursPerDay);
		if (!days.TryGetValue(number, out var both))
		{
			both = new (long, long, long)[2];
			days[number] = both;
		}
		// A later look on the same day stands for it: the end of a battle looked at on a day it had started.
		both[camp] = (strength, organisation, brigades);
	}

	// ---- The factors ----------------------------------------------------------------------------------------------------

	/// <summary>The words a thing multiplied in is told with in a sentence; the game's own name for one these do not know.</summary>
	private static string Prose(CWikiWords w, string key) => key switch
	{
		"BM_RIVER_PENALTY" => w.Text("WIKI_FACTOR_RIVER", "the river crossing"),
		"BM_PARATROOP_PENALTY" => w.Text("WIKI_FACTOR_PARADROP", "the drop from the air"),
		"BM_AMPH_PENALTY" => w.Text("WIKI_FACTOR_LANDING_PENALTY", "the landing from the sea"),
		"BM_FORT_MODIFIER" => w.Text("WIKI_FACTOR_FORT", "the forts"),
		"BM_SHORE_BOMBARD" => w.Text("WIKI_FACTOR_SHORE", "fire from ships offshore"),
		"BM_MULTIPLE" => w.Text("WIKI_FACTOR_MULTIPLE", "fighting other battles at once"),
		"BM_DIFFICULTY" => w.Text("WIKI_FACTOR_DIFFICULTY", "the difficulty"),
		"BM_EXPERIENCE" => w.Text("WIKI_FACTOR_EXPERIENCE", "experience"),
		"BM_MISSION_EFFICIENCY" => w.Text("WIKI_FACTOR_MISSION", "mission efficiency"),
		"BM_COMBINED_ARMS" => w.Text("WIKI_FACTOR_COMBINED_ARMS", "combined arms"),
		"BM_DISSENT" => w.Text("WIKI_FACTOR_DISSENT", "dissent at home"),
		"BM_LACK_OF_SUPPLIES" => w.Text("WIKI_FACTOR_SUPPLY", "the lack of supplies"),
		"BM_DUGIN_MODIFIER" => w.Text("WIKI_FACTOR_DUG_IN", "digging in"),
		"BM_DIVISION_PENALTY" => w.Text("WIKI_FACTOR_STACKING", "crowding"),
		"BM_TERRAIN" => w.Text("WIKI_FACTOR_TERRAIN", "the ground"),
		"BM_WEATHER" => w.Text("WIKI_FACTOR_WEATHER", "the weather"),
		"BM_NIGHT_MODIFIER" => w.Text("WIKI_FACTOR_NIGHT", "the night"),
		"BM_LEADER_BONUS" => w.Text("WIKI_FACTOR_LEADER", "their leaders"),
		"BM_ENVELOPMENT_PENALTY" => w.Text("WIKI_FACTOR_ENVELOPMENT", "envelopment"),
		"BM_ENCIRCLEMENT_PENALTY" => w.Text("WIKI_FACTOR_ENCIRCLEMENT", "encirclement"),
		"BM_TERRITORIAL_PRIDE" => w.Text("WIKI_FACTOR_PRIDE", "fighting on their own soil"),
		_ => w.Game(key),
	};

	private static int Place(string key)
	{
		int at = Array.IndexOf(Order, key);
		return at < 0 ? Order.Length : at;
	}

	/// <summary>A share of a whole, in whole per cent, rounded to the nearest.</summary>
	private static long Percent(long part, long whole) => whole == 0 ? 0 : CPlaythroughBattleAnalysis.Round(part * 100, whole);

	private static void Factors(CWikiWords w, CWikiSection section, CCamp[] camps, CWikiCamp[] sides, bool nouns)
	{
		section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_ANALYSIS_FACTORS", "Factors"), Hint = w.Text("WIKI_NOTE_FACTORS",
			"Attack: each unit's shots against the unit it drew, summed over every hour it fired. Defence: the shots each could meet at the better " +
			"chance to avoid a hit. Each factor's line is what it changed of them, in the order the game multiplies the factors in, so the lines add " +
			"up to the total, each rounded on its own. Average: the factor's figure over the unit-hours it was applied in.") });
		var sentences = new List<string>();
		for (int i = 0; i < 2; i++)
		{
			CCamp c = camps[i];
			if (c.UnitHours == 0 || c.Brought == 0)
			{
				continue;
			}
			// What took most of the attack, and what added most, by the shots each changed - a whole per cent of what was brought
			// or more - each told with its figure, an average over the hours it applied in.
			var told = c.Factors.Where(pair => Math.Abs(Percent(pair.Value.Attack, c.Brought)) >= 1)
				.Select(pair => (pair.Value.Attack, Words: Told(w, pair.Key, pair.Value.Figure, pair.Value.Hours, c.UnitHours))).ToList();
			var against = told.Where(t => t.Attack < 0).OrderBy(t => t.Attack).Take(3).Select(t => t.Words).ToList();
			var helped = told.Where(t => t.Attack > 0).OrderByDescending(t => t.Attack).Take(2).Select(t => t.Words).ToList();
			sentences.Add(Compose(w, sides[i].Word(nouns), nouns, c, against, helped));
		}
		if (sentences.Count > 0)
		{
			sentences.Add(w.Text("WIKI_ANALYSIS_AVERAGES", "Each figure is the factor's average over the hours it applied in."));
			section.Text(Plain(string.Join(" ", sentences)));
		}
		for (int i = 0; i < 2; i++)
		{
			CCamp c = camps[i];
			if (c.UnitHours == 0)
			{
				continue;
			}
			var table = new CWikiTable();
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_FACTOR", "Factor"), false), (w.Text("WIKI_COL_UNIT_HOURS", "Unit-hours"), true),
				(w.Text("WIKI_COL_AVERAGE", "Average"), true), (w.Text("WIKI_COL_ATTACK_SHOTS", "Attack"), true), (w.Text("WIKI_COL_DEFENCE_SHOTS", "Defence"), true) });
			table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_FACTOR_BROUGHT", "Brought by its units")), Plain(CWikiWords.Figure(c.UnitHours)),
				Plain("–"), Plain(Whole(c.Brought)), Plain(Whole(c.StandBrought)) }, false));
			foreach ((string key, var f) in c.Factors.OrderBy(pair => Place(pair.Key)))
			{
				table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Game(key)), Plain(CWikiWords.Figure(f.Hours)), Plain(Average(f.Figure, f.Hours)),
					Plain(Change(f.Attack)), Plain(Change(f.Defence)) }, false));
			}
			if (c.Landing != 0 || c.StandLanding != 0)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_FACTOR_COMING_ASHORE", "Coming ashore")), Plain("–"), Plain("–"),
					Plain(Change(c.Landing)), Plain(Change(c.StandLanding)) }, false));
			}
			table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_FACTOR_FIRED", "Fired, and could meet")), Plain(""), Plain(""),
				Plain(Whole(c.Fired)), Plain(Whole(c.StandHad)) }, true));
			section.Blocks.Add(new CWikiBlock { Subheading = sides[i].Label(nouns), Table = table });
		}
	}

	/// <summary>A factor as a sentence names it: "the night (−50%, in 31 of 72 unit-hours)", the hours only where it did not apply in all.</summary>
	private static string Told(CWikiWords w, string key, long figure, long hours, long all) => hours >= all
		? w.Text("WIKI_FACTOR_FIGURE", "$F$ ($N$)", ("F", Prose(w, key)), ("N", Average(figure, hours)))
		: w.Text("WIKI_FACTOR_FIGURE_HOURS", "$F$ ($N$, in $H$ of $ALL$ unit-hours)", ("F", Prose(w, key)), ("N", Average(figure, hours)),
			("H", CWikiWords.Figure(hours)), ("ALL", CWikiWords.Figure(all)));

	/// <summary>
	/// A camp's sentences: what share of the attack brought its units fired, the factors that cut it most and those that
	/// added most. "The Italian units fired 52% of the attack they brought. The largest cuts came from the ground (−38.5%),
	/// the lack of supplies (−30.1%, in 306 of 780 unit-hours) and the night (−50%, in 346 of 780 unit-hours), and the largest
	/// additions from experience (+17.2%) and their leaders (+12%, in 538 of 780 unit-hours)."
	/// </summary>
	private static string Compose(CWikiWords w, string adjective, bool nouns, CCamp c, List<string> against, List<string> helped)
	{
		string fired = CWikiCamp.Text(w, nouns, "WIKI_ANALYSIS_FIRED_SHARE", "The $ADJ$ units fired $P$% of the attack they brought.",
			"The units of $ADJ$ fired $P$% of the attack they brought.",
			("ADJ", adjective), ("P", Percent(c.Fired, c.Brought).ToString(CultureInfo.InvariantCulture)));
		string cuts = w.And(against), gains = w.And(helped);
		// "The largest cut came from the night (−50%)" where there is one, "cuts" where there are more.
		string cutWords = against.Count == 1 ? w.Text("WIKI_ANALYSIS_CUT_ONE", "The largest cut came from $CUTS$", ("CUTS", cuts))
			: w.Text("WIKI_ANALYSIS_CUT_MANY", "The largest cuts came from $CUTS$", ("CUTS", cuts));
		string gainWords = helped.Count == 1 ? w.Text("WIKI_ANALYSIS_GAIN_ONE", "the largest addition from $GAINS$", ("GAINS", gains))
			: w.Text("WIKI_ANALYSIS_GAIN_MANY", "the largest additions from $GAINS$", ("GAINS", gains));
		string then = against.Count > 0 && helped.Count > 0 ? cutWords + w.Text("WIKI_ANALYSIS_AND", ", and ") + gainWords + "."
			: against.Count > 0 ? cutWords + "."
			: helped.Count > 0 ? w.Text("WIKI_ANALYSIS_GAINS", "The largest $ADDITIONS$ came from $GAINS$.",
				("ADDITIONS", helped.Count == 1 ? w.Text("WIKI_ADDITION", "addition") : w.Text("WIKI_ADDITIONS", "additions")), ("GAINS", gains)) : "";
		return then.Length == 0 ? fired : fired + " " + then;
	}

	/// <summary>Hundredths of a shot as whole shots.</summary>
	private static string Whole(long hundredths) => CWikiWords.Figure(CPlaythroughBattleAnalysis.Round(hundredths, 100));

	/// <summary>A change in hundredths of a shot as whole shots with its sign; a dash for none at all.</summary>
	private static string Change(long hundredths)
	{
		if (hundredths == 0)
		{
			return "–";
		}
		long shots = CPlaythroughBattleAnalysis.Round(hundredths, 100);
		return shots > 0 ? "+" + CWikiWords.Figure(shots) : shots < 0 ? "−" + CWikiWords.Figure(-shots) : "0";
	}

	/// <summary>A figure summed in thousandths over some hours as their average in per cent, to a tenth where it is not whole.</summary>
	private static string Average(long figure, long hours)
	{
		if (hours == 0)
		{
			return "–";
		}
		long tenths = CPlaythroughBattleAnalysis.Round(figure, hours);
		string text = (Math.Abs(tenths) / 10).ToString(CultureInfo.InvariantCulture) + (tenths % 10 != 0 ? "." + Math.Abs(tenths % 10) : "");
		return (tenths > 0 ? "+" : tenths < 0 ? "−" : "") + text + "%";
	}

	// ---- The dice ------------------------------------------------------------------------------------------------------

	private static void Dice(CWikiWords w, CWikiSection section, CCamp[] camps, CWikiCamp[] sides, bool nouns)
	{
		if (camps.All(c => c.Shots == 0))
		{
			return;
		}
		section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_ANALYSIS_DICE", "Shots and the dice") });
		var sentences = new List<string>();
		var table = new CWikiTable { Fit = true };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_SIDE", "Side"), false), (w.Text("WIKI_COL_SHOTS", "Shots"), true),
			(w.Text("WIKI_COL_MET", "Met by defence"), true), (w.Text("WIKI_COL_BEYOND", "Beyond it"), true), (w.Text("WIKI_COL_HITS", "Hits"), true),
			(w.Text("WIKI_COL_DICE_AVERAGE", "Dice average"), true) });
		for (int i = 0; i < 2; i++)
		{
			CCamp c = camps[i];
			if (c.Shots == 0)
			{
				continue;
			}
			table.Rows.Add((new List<List<CWikiRun>> { Plain(sides[i].Label(nouns)), Plain(CWikiWords.Figure(c.Shots)), Plain(CWikiWords.Figure(c.Met)),
				Plain(CWikiWords.Figure(c.Beyond)), Plain(CWikiWords.Figure(c.Hits)), Plain(Whole(c.Expected)) }, false));
			// Hits against the dice's average, in whole per cent of it.
			long off = c.Expected == 0 ? 0 : CPlaythroughBattleAnalysis.Round((c.Hits * 100 - c.Expected) * 100, c.Expected);
			sentences.Add(off == 0
				? CWikiCamp.Text(w, nouns, "WIKI_DICE_EVEN", "The $ADJ$ units landed $H$ of their $S$ shots where the dice average $E$, within half a per cent of it.",
					"The units of $ADJ$ landed $H$ of their $S$ shots where the dice average $E$, within half a per cent of it.",
					("ADJ", sides[i].Word(nouns)), ("H", CWikiWords.Figure(c.Hits)), ("S", CWikiWords.Figure(c.Shots)), ("E", Whole(c.Expected)))
				: CWikiCamp.Text(w, nouns, off > 0 ? "WIKI_DICE_ABOVE" : "WIKI_DICE_BELOW",
					off > 0 ? "The $ADJ$ units landed $H$ of their $S$ shots where the dice average $E$, $N$% more."
						: "The $ADJ$ units landed $H$ of their $S$ shots where the dice average $E$, $N$% fewer.",
					off > 0 ? "The units of $ADJ$ landed $H$ of their $S$ shots where the dice average $E$, $N$% more."
						: "The units of $ADJ$ landed $H$ of their $S$ shots where the dice average $E$, $N$% fewer.",
					("ADJ", sides[i].Word(nouns)), ("H", CWikiWords.Figure(c.Hits)), ("S", CWikiWords.Figure(c.Shots)), ("E", Whole(c.Expected)),
					("N", Math.Abs(off).ToString(CultureInfo.InvariantCulture))));
		}
		section.Text(Plain(string.Join(" ", sentences)));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_DICE",
			"Met by defence: shots the unit fired on could still meet with its defence, avoided at the better chance; beyond it, the rest. " +
			"Dice average: each shot's chance of landing as it stood before its roll, summed - the hits the dice give on average. " +
			"It leaves out the roll that picks each unit's target and the dice for damage.") });
	}

	// ---- The tactics ---------------------------------------------------------------------------------------------------

	private static void Tactics(CWikiWords w, CWikiSection section, SortedDictionary<(long At, int Engagement), string?[]> tactics, CWikiCamp[] sides, bool nouns)
	{
		var picks = tactics.Where(pair => pair.Value[0] is not null || pair.Value[1] is not null).ToList();
		if (picks.Count == 0)
		{
			return;
		}
		section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_ANALYSIS_TACTICS", "Tactics") });
		int Countered(int camp) => picks.Count(pair => pair.Value[camp] is { Length: > 0 } && pair.Value[camp + 2] is not null);
		string Times(int n) => n == 0 ? w.Text("WIKI_NEVER", "never") : n == 1 ? w.Text("WIKI_ONCE", "once") : w.Text("WIKI_N_TIMES", "$N$ times", ("N", w.Count(n)));
		string lead = w.Text("WIKI_TACTICS_LEAD", "Each side chose a tactic as the fighting began and again at the start of each day, $N$ times in all.",
			("N", w.Count(picks.Count)));
		lead += " " + (Countered(0) + Countered(1) == 0
			? w.Text("WIKI_TACTICS_NONE_COUNTERED", "Neither side's choice ever countered the other's.")
			: CWikiCamp.Text(w, nouns, "WIKI_TACTICS_COUNTERED", "The $ADJ1$ tactic was countered $N1$ and the $ADJ2$ tactic $N2$; a countered tactic adds nothing to the battle.",
				"The tactic of $ADJ1$ was countered $N1$ and that of $ADJ2$ $N2$; a countered tactic adds nothing to the battle.",
				("ADJ1", sides[0].Word(nouns)), ("N1", Times(Countered(0))), ("ADJ2", sides[1].Word(nouns)), ("N2", Times(Countered(1)))));
		section.Text(Plain(lead));
		var table = new CWikiTable { Fit = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_DATE", "Date"), false), (sides[0].Label(nouns), false), (sides[1].Label(nouns), false) });
		foreach (var pair in picks)
		{
			string Cell(int camp) => pair.Value[camp] is not { Length: > 0 } name ? "–"
				: pair.Value[camp + 2] is null ? w.Game(name) : w.Text("WIKI_TACTIC_COUNTERED", "$T$ (countered)", ("T", w.Game(name)));
			table.Rows.Add((new List<List<CWikiRun>> { Plain(w.ShortDate(pair.Key.At)), Plain(Cell(0)), Plain(Cell(1)) }, false));
		}
		section.Blocks.Add(new CWikiBlock { Table = table });
	}

	// ---- The course ----------------------------------------------------------------------------------------------------

	private static void Course(CWikiWords w, CWikiSection section, SortedDictionary<int, (long Strength, long Organisation, long Brigades)[]> days, CWikiCamp[] sides, bool nouns)
	{
		if (days.Count < 3)
		{
			return;
		}
		var men = new CWikiChart { Unit = w.Text("WIKI_CHART_MEN", "Men") };
		var organisation = new CWikiChart { Unit = w.Text("WIKI_CHART_ORGANISATION", "Average organisation") };
		for (int i = 0; i < 2; i++)
		{
			men.Lines.Add((sides[i].Label(nouns), i));
			organisation.Lines.Add((sides[i].Label(nouns), i));
		}
		foreach ((int number, var both) in days)
		{
			men.Points.Add((number, both.Select(b => CWikiRecord.Men(b.Strength)).ToArray()));
			organisation.Points.Add((number, both.Select(b => b.Brigades == 0 ? 0 : CPlaythroughBattleAnalysis.Round(b.Organisation, b.Brigades * 1000L)).ToArray()));
		}
		section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_ANALYSIS_COURSE", "Strength by day") });
		section.Blocks.Add(new CWikiBlock { Chart = men, Hint = w.Text("WIKI_NOTE_DAY_MEN",
			"Each side's units in the fight, front and reserve, at the start of each day of fighting and at its end: a point of a brigade's strength is a hundred men.") });
		section.Blocks.Add(new CWikiBlock { Chart = organisation, Hint = w.Text("WIKI_NOTE_DAY_ORG",
			"The same days: the organisation of the side's brigades, averaged and rounded to a whole point.") });
	}
}
