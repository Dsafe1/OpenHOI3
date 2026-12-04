using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A commander's or a unit's career in the record book (<c>docs/mechanics/wiki.md</c>, section 4, *The record book*):
/// in the statistics, a line a year - a commander's rank and skill at its end, the battles begun in it, won and lost, the
/// men lost and the enemy's men lost - a figure that led its service or kind that year in bold; in the trivia, its longest
/// runs of victories and defeats and its milestones.
/// </summary>
public static class CWikiCareer
{
	/// <summary>The shortest run of battles the trivia tells.</summary>
	public const int StreakTold = 3;

	/// <summary>The first hour of a year.</summary>
	public static long YearStart(int year) => (long)new CDate(year, 1, 1).DayNumber * CGameState.HoursPerDay;

	/// <summary>A commander's figure in a table: his own key, or "–" muted where the record has none.</summary>
	private static List<CWikiRun> Muted() => new() { new CWikiRun("–", Muted: true) };

	/// <summary>
	/// The value a leader's rank or skill had at an hour, from <c>leader_rank</c> or <c>leader_skill</c>: the last change
	/// before it, else the value before the first change after it, else his value now.
	/// </summary>
	public static int ValueAt(CPlaythroughTable table, int leader, long hour, int now)
	{
		var rows = table.Where(CWikiRecord.C(table, "leader"), leader);
		int before = rows.LastOrDefault(row => table.Hours[row] < hour, -1);
		if (before >= 0)
		{
			return table[before, CWikiRecord.C(table, "to")];
		}
		return rows.Count > 0 ? table[rows[0], CWikiRecord.C(table, "from")] : now;
	}

	/// <summary>A rank of a service by its number, as the game names it.</summary>
	public static string RankName(CWikiWords w, ELeaderType type, int number) =>
		w.Game((type switch { ELeaderType.Sea => "SEA_RANK", ELeaderType.Air => "AIR_RANK", _ => "LAND_RANK" }) + number);

	/// <summary>A commander's career, a line a year, in his page's statistics; and his streaks and milestones in its trivia.</summary>
	public static void AddLeader(CWikiRecord r, CWikiPage page, int id)
	{
		CWikiRecordBook book = r.Book;
		IReadOnlyList<CWikiBout> bouts = book.LeaderBouts(id);
		if (bouts.Count == 0 || !r.State.Leaders.TryGetValue(id, out CLeader? leader))
		{
			return;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable left = r.T("leader_left"), ranks = r.T("leader_rank"), skills = r.T("leader_skill");
		int gone = left.Where(CWikiRecord.C(left, "leader"), id).LastOrDefault(-1);
		int last = gone >= 0 ? CWikiRecord.DateOf(left.Hours[gone]).Year : r.Today.Year;
		ELeaderType service = leader.Type;
		string group = service switch
		{
			ELeaderType.Sea => w.Text("WIKI_CAREER_NAVY", "naval commander"),
			ELeaderType.Air => w.Text("WIKI_CAREER_AIR", "air commander"),
			_ => w.Text("WIKI_CAREER_ARMY", "army commander"),
		};
		var years = book.LeaderYears(id);
		bool men = years.Any(y => y.MenLost > 0 || y.EnemyMen > 0);
		var table = Table(w, rank: true, men);
		// Where the record read holds no change of them: his now, or as of a past day what the first change after it changed.
		int rankNow = r.Past ? CWikiAsOf.Held(r, "leader_rank", "leader", id, "to", "from") ?? leader.Rank : leader.Rank;
		int skillNow = r.Past ? CWikiAsOf.Held(r, "leader_skill", "leader", id, "to", "from") ?? leader.Skill : leader.Skill;
		foreach (CWikiCareerYear y in Fill(years, last))
		{
			// His enemy men are his whole side's: never bold, as no board ranks commanders by them.
			var best = book.Best('L', (int)service, y.Year) with { EnemyMen = -1 };
			long end = Math.Min(YearStart(y.Year + 1), r.Now + 1);
			int rank = ValueAt(ranks, id, end, rankNow), skill = ValueAt(skills, id, end, skillNow);
			var cells = new List<List<CWikiRun>>
			{
				YearCell(r, y.Year),
				rank > 0 ? Plain(RankName(w, service, rank)) : Muted(),
				Plain(skill.ToString(CultureInfo.InvariantCulture)),
			};
			Figures(cells, y, best, men);
			table.Rows.Add((cells, false));
		}
		CWikiCareerYear whole = book.Whole(bouts, leader: true, men);
		table.Rows.Add((Total(w, whole, 2, men), true));
		AddTable(r, page, table, men
			? w.Text("WIKI_NOTE_CAREER_LEADER", "A battle is counted in the year it began; rank and skill as at the year's end. Men lost and enemy men lost: those of every unit of the side the commander fought on, over the whole of each land engagement the commander was in, not only while the commander was there; a unit refitted and sent in again counts its losses each time. A point of a brigade's strength is a hundred men; each year is rounded once and the total taken from the exact figures. Bold: the most battles, or battles won, of any $GROUP$ that year; a tie is bold for each.", ("GROUP", group))
			: w.Text("WIKI_NOTE_CAREER_LEADER_SHORT", "A battle is counted in the year it began; rank and skill as at the year's end. Bold: the most of any $GROUP$ that year; a tie is bold for each.", ("GROUP", group)));
		AddStreaks(r, page, bouts, r.Leader(id), person: true, gone: gone >= 0);
	}

	/// <summary>A unit's career, a line a year, in its page's statistics; and its streaks and milestones in its trivia.</summary>
	public static void AddUnit(CWikiRecord r, CWikiPage page, int id)
	{
		CWikiRecordBook book = r.Book;
		IReadOnlyList<CWikiBout> bouts = book.UnitBouts(id);
		if (bouts.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable removed = r.T("unit_removed");
		int gone = removed.Where(CWikiRecord.C(removed, "unit"), id).FirstOrDefault(-1);
		int last = gone >= 0 ? CWikiRecord.DateOf(removed.Hours[gone]).Year : r.Today.Year;
		int unitGroup = book.GroupOf(id);
		bool men = unitGroup == CWikiRecordBook.LandUnits;
		string group = unitGroup switch
		{
			CWikiRecordBook.Fleets => w.Text("WIKI_CAREER_FLEET", "fleet"),
			CWikiRecordBook.AirUnits => w.Text("WIKI_CAREER_AIR_UNIT", "air unit"),
			_ => w.Text("WIKI_CAREER_LAND_UNIT", "army unit"),
		};
		var table = Table(w, rank: false, men);
		foreach (CWikiCareerYear y in Fill(book.UnitYears(id), last))
		{
			var cells = new List<List<CWikiRun>> { YearCell(r, y.Year) };
			Figures(cells, y, book.Best('U', unitGroup, y.Year), men);
			table.Rows.Add((cells, false));
		}
		table.Rows.Add((Total(w, book.Whole(bouts, leader: false, men), 0, men), true));
		AddTable(r, page, table, men
			? w.Text("WIKI_NOTE_CAREER_UNIT", "A battle is counted in the year it began. Men lost: in its battles of every kind; enemy men lost: the men the enemy lost to its fire, in land battles alone - a point of a brigade's strength is a hundred men - each year rounded once and the total from the exact figures. Bold: the most of any $GROUP$ that year; a tie is bold for each.", ("GROUP", group))
			: w.Text("WIKI_NOTE_CAREER_UNIT_SHORT", "A battle is counted in the year it began. Bold: the most of any $GROUP$ that year; a tie is bold for each.", ("GROUP", group)));
		AddStreaks(r, page, bouts, r.UnitName(id), person: false, gone: gone >= 0);
	}

	/// <summary>The years from the first with a battle to the last, those with none filled with a line of nothing.</summary>
	private static List<CWikiCareerYear> Fill(List<CWikiCareerYear> years, int last)
	{
		var all = new List<CWikiCareerYear>();
		int to = Math.Max(last, years[^1].Year);
		for (int year = years[0].Year; year <= to; year++)
		{
			all.Add(years.FirstOrDefault(y => y.Year == year) ?? new CWikiCareerYear { Year = year });
		}
		return all;
	}

	private static List<CWikiRun> YearCell(CWikiRecord r, int year) =>
		new() { new CWikiRun(year.ToString(CultureInfo.InvariantCulture), CWikiRecordsPage.Address(year.ToString(CultureInfo.InvariantCulture))) };

	private static CWikiTable Table(CWikiWords w, bool rank, bool men)
	{
		var table = new CWikiTable { Fit = true };
		table.Columns.Add((w.Text("WIKI_COL_YEAR", "Year"), false));
		if (rank)
		{
			table.Columns.Add((w.Text("WIKI_COL_RANK", "Rank"), false));
			table.Columns.Add((w.Text("WIKI_COL_SKILL", "Skill"), true));
		}
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLES", "Battles"), true), (w.Text("WIKI_COL_WON", "Won"), true), (w.Text("WIKI_COL_LOST", "Lost"), true) });
		if (men)
		{
			table.Columns.Add((w.Text("WIKI_COL_MEN_LOST", "Men lost"), true));
			table.Columns.Add((w.Text("WIKI_COL_ENEMY_MEN_LOST", "Enemy men lost"), true));
		}
		return table;
	}

	/// <summary>A figure's cell: "–" for nothing, bold where it is the year's most and more than nothing.</summary>
	public static List<CWikiRun> Cell(long value, long best) =>
		value == 0 ? Plain("–") : new() { new CWikiRun(CWikiWords.Figure(value), Bold: value == best) };

	private static void Figures(List<List<CWikiRun>> cells, CWikiCareerYear y, (int Battles, int Won, long EnemyMen) best, bool men)
	{
		cells.Add(Cell(y.Battles, best.Battles));
		cells.Add(Cell(y.Won, best.Won));
		cells.Add(Cell(y.Lost, -1));
		if (men)
		{
			cells.Add(Cell(y.MenLost, -1));
			cells.Add(Cell(y.EnemyMen, best.EnemyMen));
		}
	}

	private static List<List<CWikiRun>> Total(CWikiWords w, CWikiCareerYear whole, int blanks, bool men)
	{
		var cells = new List<List<CWikiRun>> { Plain(w.Text("WIKI_TOTAL", "Total")) };
		for (int i = 0; i < blanks; i++)
		{
			cells.Add(Plain(""));
		}
		Figures(cells, whole, (0, 0, 0), men);
		return cells;
	}

	private static void AddTable(CWikiRecord r, CWikiPage page, CWikiTable table, string note)
	{
		var section = new CWikiSection(r.Words.Text("WIKI_STAT_YEAR_BY_YEAR", "Year by year"));
		section.Blocks.Add(new CWikiBlock { Table = table, Note = note });
		page.Statistics.Add(section);
	}

	/// <summary>
	/// The trivia's streaks and milestones: the longest run of victories and of defeats where one reached
	/// <see cref="StreakTold"/>, how each ended or that it goes on - or, for a subject <paramref name="gone"/> (a unit lost,
	/// a commander out of service), that it lasted to its last battle; then the milestones, a list.
	/// </summary>
	private static void AddStreaks(CWikiRecord r, CWikiPage page, IReadOnlyList<CWikiBout> bouts, string name, bool person, bool gone)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_TRIVIA_STREAKS", "Streaks and milestones"));
		// A commander is named where English would say "his" or "her": the record does not know which.
		string whose = person ? w.Text("WIKI_POSSESSIVE", "$NAME$'s", ("NAME", name)) : w.Text("WIKI_ITS", "its");
		var streaks = CWikiRecordBook.Streaks(bouts);
		var told = new List<CWikiRun>();
		foreach (bool winning in new[] { true, false })
		{
			var mine = streaks.Where(s => s.Winning == winning).ToList();
			if (mine.Count == 0 || mine.Max(s => s.Length) < StreakTold)
			{
				continue;
			}
			int longest = mine.Max(s => s.Length);
			CWikiStreak s = mine.First(x => x.Length == longest);
			int again = mine.Count(x => x.Length == longest) - 1;
			string n = w.Counted(longest, "WIKI_N_BATTLES", "battle", "battles");
			var first = Join(Battle(r, s.First), Plain(" (" + w.Date(r.Eng(s.First).Start) + ")"));
			var lastBattle = Join(Battle(r, s.Last), Plain(" (" + w.Date(r.BattleEnd(s.Last)) + ")"));
			if (s.EndedBy == 0 && gone)
			{
				// A unit lost or a commander out of service: the run went on to the last battle there was, not to today.
				told.AddRange(w.Runs(winning ? "WIKI_STREAK_WON_LAST" : "WIKI_STREAK_LOST_LAST",
					winning ? "The longest run of victories in $WHOSE$ career was $N$, from the $FIRST$ to the $LAST$, $WHOSE$ last battle. "
						: "The longest run of defeats in $WHOSE$ career was $N$, from the $FIRST$ to the $LAST$, $WHOSE$ last battle. ",
					("WHOSE", Plain(whose)), ("N", Plain(n)), ("FIRST", first), ("LAST", lastBattle)));
			}
			else if (s.EndedBy == 0)
			{
				told.AddRange(w.Runs(winning ? "WIKI_STREAK_WON_GOING" : "WIKI_STREAK_LOST_GOING",
					winning ? "The longest run of victories in $WHOSE$ career is the present one: $N$ won in a row since the $FIRST$. "
						: "The longest run of defeats in $WHOSE$ career is the present one: $N$ lost in a row since the $FIRST$. ",
					("WHOSE", Plain(whose)), ("N", Plain(n)), ("FIRST", first)));
			}
			else
			{
				var ended = Join(Battle(r, s.EndedBy), Plain(" " + w.Text("WIKI_ON_DATE", "on $DATE$", ("DATE", w.Date(r.BattleEnd(s.EndedBy))))));
				told.AddRange(w.Runs(winning ? "WIKI_STREAK_WON" : "WIKI_STREAK_LOST",
					winning ? "The longest run of victories in $WHOSE$ career was $N$, from the $FIRST$ to the $LAST$; it ended in defeat at the $ENDED$. "
						: "The longest run of defeats in $WHOSE$ career was $N$, from the $FIRST$ to the $LAST$; it ended in victory at the $ENDED$. ",
					("WHOSE", Plain(whose)), ("N", Plain(n)), ("FIRST", first), ("LAST", lastBattle), ("ENDED", ended)));
			}
			if (again > 0)
			{
				told.AddRange(Plain(w.Text("WIKI_STREAK_AGAIN", "A run as long came $TIMES$ more. ", ("TIMES", w.Times(again)))));
			}
		}
		if (told.Count > 0)
		{
			section.Text(told);
		}
		var milestones = Milestones(r, bouts);
		if (milestones.Items.Count > 0)
		{
			section.Blocks.Add(new CWikiBlock { List = milestones });
		}
		if (section.Blocks.Count == 0)
		{
			return;
		}
		section.Blocks.Add(new CWikiBlock { Note = w.Text("WIKI_NOTE_STREAKS",
			"A run is counted among the battles over, in the order they ended: a battle lost ends a run of victories, one won a run of defeats, and one not decided neither adds to a run nor ends it. Milestones: the 25th, 50th, 100th and each hundredth battle in the order the battles began, and victory in the order they ended.") });
		CWikiTrivia.Add(page, section);
	}

	/// <summary>The milestones of a career, in the order reached: "50th battle: Battle of X (3 May 1941)".</summary>
	private static CWikiList Milestones(CWikiRecord r, IReadOnlyList<CWikiBout> bouts)
	{
		CWikiWords w = r.Words;
		var marks = new List<(long Hour, List<CWikiRun> Runs)>();
		var begun = CWikiRecordBook.InOrderBegun(bouts);
		for (int i = 0; i < begun.Count; i++)
		{
			if (CWikiRecordBook.IsMilestone(i + 1))
			{
				marks.Add((begun[i].Start, Join(Plain(w.Text("WIKI_MILESTONE_BATTLE", "$NTH$ battle: ", ("NTH", w.Ordinal(i + 1).ToLowerInvariant()))),
					Battle(r, begun[i].Battle), Plain(" (" + w.Date(begun[i].Start) + ")"))));
			}
		}
		var won = CWikiRecordBook.VictoriesInOrder(bouts);
		for (int i = 0; i < won.Count; i++)
		{
			if (CWikiRecordBook.IsMilestone(i + 1))
			{
				marks.Add((won[i].End, Join(Plain(w.Text("WIKI_MILESTONE_VICTORY", "$NTH$ victory: ", ("NTH", w.Ordinal(i + 1).ToLowerInvariant()))),
					Battle(r, won[i].Battle), Plain(" (" + w.Date(won[i].End) + ")"))));
			}
		}
		var list = new CWikiList();
		foreach (var mark in marks.OrderBy(m => m.Hour))
		{
			var runs = mark.Runs;
			runs[0] = runs[0] with { Text = CWikiWords.Capital(runs[0].Text) };
			list.Items.Add(runs);
		}
		return list;
	}
}
