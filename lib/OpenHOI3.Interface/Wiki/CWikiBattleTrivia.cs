using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A battle's trivia (<c>docs/mechanics/wiki.md</c>, section 4, *The record book*): its box score - each unit's men
/// inflicted and lost on land, and the unit whose fire cost the enemy most, "man of the match" - and what it was in the
/// record book: a run of victories or defeats it ended, a milestone reached in it, and the first victory of one country
/// over another for a long while.
/// </summary>
public static class CWikiBattleTrivia
{
	/// <summary>The shortest run a battle is told to have ended.</summary>
	public const int StreakEnded = 5;

	/// <summary>The fewest defeats in a row against one country before a victory over it is told as the first since.</summary>
	public const int FirstSinceAfter = 5;

	public static void Add(CWikiRecord r, CWikiPage page, int battle, CWikiCamp a, CWikiCamp f)
	{
		if (!r.BattleOver(battle))
		{
			return;
		}
		// Each camp as a cell names it: its adjective, or its name where the page is phrased around names.
		bool nouns = CWikiCamp.Nouns(a, f);
		AddBoxScore(r, page, battle, a.Label(nouns), f.Label(nouns));
		AddRecordBook(r, page, battle);
	}

	/// <summary>
	/// The box score of a land battle: a table of its units, each with the men its fire cost the enemy and the men it lost,
	/// the most first, and the unit that cost the enemy most named above it.
	/// </summary>
	private static void AddBoxScore(CWikiRecord r, CWikiPage page, int battle, string a, string f)
	{
		if (r.Eng(battle).Kind != ECombatKind.Land)
		{
			return;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit");
		var score = new Dictionary<int, (int Camp, string Owner, long Dealt, long Men)>();
		foreach (int engagement in r.EngagementsOf(battle))
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), engagement))
			{
				int unit = units[row, CWikiRecord.C(units, "unit")];
				if (r.UnitKind(unit) is EUnitKind.Air or EUnitKind.Navy)
				{
					continue;
				}
				(int Camp, string Owner, long Dealt, long Men) was = score.GetValueOrDefault(unit, (r.Camp(engagement, units[row, CWikiRecord.C(units, "side")]), r.Text(units[row, CWikiRecord.C(units, "owner")]), 0L, 0L));
				score[unit] = (was.Camp, was.Owner, was.Dealt + units[row, CWikiRecord.C(units, "strength_dealt")],
					was.Men + CWikiRecord.Men(units[row, CWikiRecord.C(units, "strength_lost")]));
			}
		}
		var lines = score.Select(p => (Unit: p.Key, p.Value.Camp, p.Value.Owner, Inflicted: CWikiRecord.Men(CWikiRecord.Dealt(p.Value.Dealt)), p.Value.Men))
			.OrderByDescending(x => x.Inflicted).ThenBy(x => x.Men).ThenBy(x => x.Unit).ToList();
		if (lines.Count < 2 || lines[0].Inflicted == 0)
		{
			return;
		}
		var section = new CWikiSection(w.Text("WIKI_TRIVIA_BOX_SCORE", "Box score"));
		long most = lines[0].Inflicted;
		var best = lines.Where(x => x.Inflicted == most).ToList();
		if (best.Count <= CWikiRivals.TieNamed)
		{
			section.Text(w.Runs(best.Count == 1 ? "WIKI_MAN_OF_THE_MATCH" : "WIKI_MEN_OF_THE_MATCH",
				best.Count == 1 ? "Man of the match: the $UNITS$, whose fire cost the enemy $N$, the most of any unit in the battle."
					: "Men of the match: the $UNITS$, whose fire cost the enemy $N$ each, the most of any unit in the battle.",
				("UNITS", List(w, best.Select(x => Unit(r, x.Unit)))), ("N", Plain(w.Counted(most, "WIKI_N_MEN", "man", "men")))));
		}
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_UNIT", "Unit"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_SIDE", "Side"), false),
			(w.Text("WIKI_COL_INFLICTED", "Inflicted"), true), (w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) });
		foreach (var x in lines)
		{
			string side = x.Camp == 1 ? a : f;
			table.Rows.Add((new List<List<CWikiRun>>
			{
				Unit(r, x.Unit), CWikiWarPage.FlagCell(r, x.Owner), Plain(CWikiWords.Capital(side)),
				Plain(x.Inflicted > 0 ? CWikiWords.Figure(x.Inflicted) : "–"), Plain(x.Men > 0 ? CWikiWords.Figure(x.Men) : "–"),
			}, false));
			table.Keys.Add(new IComparable[] { r.UnitName(x.Unit), r.Country(x.Owner), side, x.Inflicted, x.Men });
		}
		section.Blocks.Add(new CWikiBlock { Table = table });
		section.Explain(w.Text("WIKI_NOTE_BOX_SCORE",
			"Inflicted: the men the enemy lost to the unit's fire, as the record shares out each hour's losses by the shots that caused them, rounded once - so a unit's may differ by a man or so from the enemy's losses rounded a row at a time; men lost: its own, as the order of battle counts them. A point of a brigade's strength is a hundred men. Man of the match: the unit that inflicted the most, ties named together."));
		CWikiTrivia.Add(page, section);
	}

	/// <summary>
	/// What the battle was in the record book, a list: the runs it ended, of commanders and units, of
	/// <see cref="StreakEnded"/> or more; the milestones reached in it; and the first victory of its victors' first country
	/// over the vanquished's after <see cref="FirstSinceAfter"/> defeats or more.
	/// </summary>
	private static void AddRecordBook(CWikiRecord r, CWikiPage page, int battle)
	{
		CWikiWords w = r.Words;
		CWikiRecordBook book = r.Book;
		var list = new CWikiList();
		var subjects = book.LeadersIn(battle).Keys.OrderBy(id => id).Select(id => ('L', id.ToString(CultureInfo.InvariantCulture)))
			.Concat(book.UnitsIn(battle).Keys.OrderBy(id => id).Select(id => ('U', id.ToString(CultureInfo.InvariantCulture)))).ToList();
		List<CWikiRun> Whose((char Kind, string Id) s) => s.Kind == 'L'
			? w.Runs("WIKI_POSSESSIVE_RUNS", "$NAME$'s", ("NAME", Leader(r, int.Parse(s.Id, CultureInfo.InvariantCulture))))
			: Join(Plain(w.Text("WIKI_THE", "the") + " "), w.Runs("WIKI_POSSESSIVE_RUNS", "$NAME$'s", ("NAME", Unit(r, int.Parse(s.Id, CultureInfo.InvariantCulture)))));
		void Item(List<CWikiRun> runs) => list.Items.Add(Capitalised(runs));

		// The runs it ended.
		foreach (var s in subjects)
		{
			var bouts = CWikiRivals.Bouts(book, s.Item1, s.Item2);
			foreach (CWikiStreak streak in CWikiRecordBook.Streaks(bouts).Where(x => x.EndedBy == battle && x.Length >= StreakEnded))
			{
				Item(w.Runs(streak.Winning ? "WIKI_BATTLE_ENDED_WINS" : "WIKI_BATTLE_ENDED_DEFEATS",
					streak.Winning ? "It ended $WHOSE$ run of $N$ victories, begun at the $FIRST$." : "It ended $WHOSE$ run of $N$ defeats, begun at the $FIRST$.",
					("WHOSE", Whose(s)), ("N", Plain(CWikiWords.Figure(streak.Length))), ("FIRST", Battle(r, streak.First))));
			}
		}
		// The milestones reached in it.
		foreach (var s in subjects)
		{
			var bouts = CWikiRivals.Bouts(book, s.Item1, s.Item2);
			int nth = CWikiRecordBook.InOrderBegun(bouts).FindIndex(b => b.Battle == battle) + 1;
			if (CWikiRecordBook.IsMilestone(nth))
			{
				Item(w.Runs("WIKI_BATTLE_MILESTONE", "It was $WHOSE$ $NTH$ battle.", ("WHOSE", Whose(s)), ("NTH", Plain(w.Ordinal(nth).ToLowerInvariant()))));
			}
			int won = CWikiRecordBook.VictoriesInOrder(bouts).FindIndex(b => b.Battle == battle) + 1;
			if (CWikiRecordBook.IsMilestone(won))
			{
				Item(w.Runs("WIKI_BATTLE_MILESTONE_VICTORY", "It was $WHOSE$ $NTH$ victory.", ("WHOSE", Whose(s)), ("NTH", Plain(w.Ordinal(won).ToLowerInvariant()))));
			}
		}
		// The first victory of one country over another since its last, or since the record began, after a run of defeats.
		List<string> one = r.CampCountries(battle, 1), two = r.CampCountries(battle, 2);
		int victor = r.Victor(battle);
		if (victor != 0 && one.Count > 0 && two.Count > 0 && one[0] != two[0])
		{
			(string winner, string loser) = victor == 1 ? (one[0], two[0]) : (two[0], one[0]);
			var decided = book.Decided(winner, loser);
			int at = decided.ToList().FindIndex(x => x.Battle == battle);
			int before = at - 1, defeats = 0;
			while (before >= 0 && decided[before].Winner == loser)
			{
				defeats++;
				before--;
			}
			if (at >= 0 && defeats >= FirstSinceAfter)
			{
				string adj = r.Adjective(winner);
				Item(before >= 0
					? w.Runs("WIKI_FIRST_SINCE", "It was the first $ADJ$ victory over $C$ since the $LAST$ on $DATE$, after $N$ defeats.",
						("ADJ", Plain(adj)), ("C", Prose(r, loser)), ("LAST", Battle(r, decided[before].Battle)),
						("DATE", Plain(w.Date(r.BattleEnd(decided[before].Battle)))), ("N", Plain(CWikiWords.Figure(defeats))))
					: w.Runs("WIKI_FIRST_EVER", "It was the first $ADJ$ victory over $C$ since the record began, after $N$ defeats.",
						("ADJ", Plain(adj)), ("C", Prose(r, loser)), ("N", Plain(CWikiWords.Figure(defeats)))));
			}
		}
		if (list.Items.Count == 0)
		{
			return;
		}
		var section = new CWikiSection(w.Text("WIKI_TRIVIA_RECORD_BOOK", "In the record book"));
		section.Blocks.Add(new CWikiBlock { List = list });
		section.Explain(w.Text("WIKI_NOTE_BATTLE_RECORD_BOOK",
			"Runs are counted among the battles over, in the order they ended, a battle not decided neither adding to a run nor ending it; those of five or more are told. Milestones: the 25th, 50th, 100th and each hundredth battle, in the order begun, and victory, in the order ended. A victory over a country is counted between the first countries of the two camps, and is told as the first since its last where that country had won the five or more battles between them since."));
		CWikiTrivia.Add(page, section);
	}

	/// <summary>
	/// The two leading commanders' head-to-head: how many battles the first named of each side in the infobox met in, as
	/// their list of battles counts them (<see cref="CWikiVersusPage"/>), the count a link to it. Told where they met in
	/// this battle and in another besides.
	/// </summary>
	public static void AddCommanders(CWikiRecord r, CWikiPage page, int battle, List<int> leaders1, List<int> leaders2)
	{
		if (leaders1.Count == 0 || leaders2.Count == 0 || leaders1[0] == leaders2[0])
		{
			return;
		}
		CWikiWords w = r.Words;
		string one = leaders1[0].ToString(CultureInfo.InvariantCulture), other = leaders2[0].ToString(CultureInfo.InvariantCulture);
		List<CWikiBout> met = CWikiRivals.Between(r.Book, 'L', one, other);
		if (met.Count < CWikiRivals.Told || !met.Any(b => b.Battle == battle))
		{
			return;
		}
		bool going = met.Any(b => !b.Over);
		var section = new CWikiSection(w.Text("WIKI_TRIVIA_HEAD_TO_HEAD", "Head-to-head"));
		section.Text(w.Runs(going ? "WIKI_BATTLE_COMMANDERS_MET_GOING" : "WIKI_BATTLE_COMMANDERS_MET",
			going ? "Its leading commanders, $A$ and $B$, have met in $N$ so far." : "Its leading commanders, $A$ and $B$, met in $N$ in all.",
			("A", Leader(r, leaders1[0])), ("B", Leader(r, leaders2[0])),
			("N", CWikiRivals.Versus(r, 'L', one, other, w.Counted(met.Count, "WIKI_N_BATTLES", "battle", "battles")))));
		section.Explain(w.Text("WIKI_NOTE_BATTLE_COMMANDERS_MET",
			"A side's leading commander is the one who led it in the most engagements, named first in the infobox. Two commanders met where they fought in opposing camps of one battle, each having led a side in it or a unit under each having fought there."));
		CWikiTrivia.Add(page, section);
	}
}
