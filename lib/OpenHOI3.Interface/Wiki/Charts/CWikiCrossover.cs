using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A country's losses against its replacements, month by month (<c>wiki.md</c>, section 5b): the men its divisions lost
/// (<c>losses</c>, as the rose counts them) beside the men put back into them - strength regained by reinforcement and the
/// strength of the divisions and brigades its production delivered (<c>country_reinforced</c>, its divisions' rows) - a
/// point of strength a hundred men, each month's figure rounded down once. Its <b>crossover</b> is the first month of the
/// last run of months, three or more and reaching the last month recorded, in each of which it lost more than it put back,
/// after a month in which it did not: marked, and the run shaded. Its months end with its life, as its other charts do. Only months the record kept replacements in are drawn.
/// </summary>
public static class CWikiCrossover
{
	/// <summary>The fewest months in a row of losses outrunning replacements that make a crossover.</summary>
	public const int LeastRun = 3;

	private const int LostRgb = 0xC8665A, ReplacedRgb = 0x4F7CAC;

	/// <summary>A month's figures, in men: lost, and put back by reinforcement and in new units.</summary>
	public readonly record struct CMonth(int Month, long Lost, long Reinforced, long Delivered)
	{
		public long Replaced => Reinforced + Delivered;
	}

	/// <summary>
	/// The months the record kept replacements in, as month numbers (<see cref="CWikiRecord.MonthOf"/>): every month whose
	/// turn wrote rows - a month recorded always has its land-holding countries' rows, a nought among them.
	/// </summary>
	public static SortedSet<int> RecordedMonths(CWikiRecord r)
	{
		CPlaythroughTable reinforced = r.T("country_reinforced");
		var months = new SortedSet<int>();
		long last = -1;
		for (int row = 0; row < reinforced.Count; row++)
		{
			long hour = reinforced.Hours[row];
			if (hour != last)
			{
				months.Add(CWikiRecord.MonthOf(hour - 1));
				last = hour;
			}
		}
		return months;
	}

	/// <summary>
	/// A country's months, from the first recorded month it lost or put back anything to the last of its life: what
	/// its divisions lost, and what was put back into its divisions. Empty where the record kept no replacements.
	/// </summary>
	public static List<CMonth> Months(CWikiRecord r, string tag)
	{
		var result = new List<CMonth>();
		int code = r.Record.Texts.Find(tag);
		SortedSet<int> recorded = RecordedMonths(r);
		if (code == 0 || recorded.Count == 0)
		{
			return result;
		}
		CPlaythroughTable losses = r.T("losses"), reinforced = r.T("country_reinforced");
		var lost = new Dictionary<int, long>();
		foreach (int row in losses.Where(CWikiRecord.C(losses, "owner"), code))
		{
			if (r.IsDivision(losses[row, CWikiRecord.C(losses, "unit")]))
			{
				int month = CWikiRecord.MonthOf(losses.Hours[row] - 1);
				lost[month] = lost.GetValueOrDefault(month) + losses[row, CWikiRecord.C(losses, "strength")];
			}
		}
		var back = new Dictionary<int, (long Strength, long Delivered)>();
		foreach (int row in reinforced.Where(CWikiRecord.C(reinforced, "country"), code))
		{
			if ((EUnitKind)reinforced[row, CWikiRecord.C(reinforced, "kind")] != EUnitKind.Division)
			{
				continue;
			}
			int month = CWikiRecord.MonthOf(reinforced.Hours[row] - 1);
			var was = back.GetValueOrDefault(month);
			back[month] = (was.Strength + reinforced[row, CWikiRecord.C(reinforced, "strength")], was.Delivered + reinforced[row, CWikiRecord.C(reinforced, "delivered")]);
		}
		// Its months end with its life, as its other charts do: the last month the record wrote anything of its divisions - a
		// country holding land has a row every month, a nought among them, so one standing runs to the last month recorded
		// and one gone stops where it went - and never past its annexation.
		int last = back.Keys.Concat(lost.Keys).DefaultIfEmpty(int.MinValue).Max();
		long ended = CWikiLifetime.Ended(r, tag);
		if (ended >= 0)
		{
			last = Math.Min(last, CWikiRecord.MonthOf(ended));
		}
		bool begun = false;
		foreach (int month in recorded)
		{
			if (month > last)
			{
				break;
			}
			long l = CWikiRecord.Men(lost.GetValueOrDefault(month));
			var b = back.GetValueOrDefault(month);
			var figures = new CMonth(month, l, CWikiRecord.Men(b.Strength), CWikiRecord.Men(b.Delivered));
			begun |= figures.Lost > 0 || figures.Replaced > 0;
			if (begun)
			{
				result.Add(figures);
			}
		}
		return result;
	}

	/// <summary>
	/// The crossover's place in the months, or -1: the first of the last run of <see cref="LeastRun"/> or more months to
	/// the end in which losses outran replacements, a month before it in which they did not.
	/// </summary>
	public static int Crossover(IReadOnlyList<CMonth> months)
	{
		int first = months.Count;
		while (first > 0 && months[first - 1].Lost > months[first - 1].Replaced)
		{
			first--;
		}
		return first > 0 && months.Count - first >= LeastRun ? first : -1;
	}

	/// <summary>
	/// The chart, a section of the country's statistics, where it lost or put back men in two recorded months or more;
	/// where it lost men and the record kept no replacements at all, a line saying so.
	/// </summary>
	public static CWikiSection? Section(CWikiRecord r, string tag)
	{
		CWikiWords w = r.Words;
		List<CMonth> months = Months(r, tag);
		var section = new CWikiSection(w.Text("WIKI_STAT_REPLACEMENTS", "Losses and replacements"));
		if (months.Count == 0)
		{
			// Lost men in a record that kept no replacements: a save begun before they were kept.
			int code = r.Record.Texts.Find(tag);
			CPlaythroughTable losses = r.T("losses");
			if (code == 0 || r.T("country_reinforced").Count > 0 || !losses.Where(CWikiRecord.C(losses, "owner"), code).Any(row => r.IsDivision(losses[row, CWikiRecord.C(losses, "unit")])))
			{
				return null;
			}
			section.Blocks.Add(new CWikiBlock { Paragraph = CWikiLinks.Plain(w.Text("WIKI_REPLACEMENTS_NONE",
				"Its replacements are not recorded: this game's record was begun before it kept them.")) });
			return section;
		}
		if (months.Count < 2)
		{
			return null;
		}
		var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_MEN", "Men") };
		chart.Lines.Add((w.Text("WIKI_LINE_LOST", "Lost"), 0));
		chart.Lines.Add((w.Text("WIKI_LINE_REPLACED", "Replaced"), 1));
		chart.LineRgb[0] = LostRgb;
		chart.LineRgb[1] = ReplacedRgb;
		foreach (CMonth month in months)
		{
			long hour = CWikiRecord.MonthStart(month.Month);
			chart.Points.Add(((int)(hour / CGameState.HoursPerDay), new[] { month.Lost, month.Replaced }));
			chart.Tips.Add(w.Text("WIKI_TIP_REPLACEMENTS", "$MONTH$ / Lost: $LOST$ / Replaced: $REPLACED$ ($REINFORCED$ by reinforcement, $NEW$ in new units)",
				("MONTH", CWikiWords.MonthYear(w, hour)), ("LOST", CWikiWords.Figure(month.Lost)), ("REPLACED", CWikiWords.Figure(month.Replaced)),
				("REINFORCED", CWikiWords.Figure(month.Reinforced)), ("NEW", CWikiWords.Figure(month.Delivered))));
		}
		string note = w.Text("WIKI_NOTE_REPLACEMENTS",
			"The men its divisions lost each month, to every cause, against the men put back into them: strength regained by reinforcement and the strength of new divisions and brigades its factories delivered. A point of strength is a hundred men, each month's figures rounded down once; reinforcement is the paying country's.");
		int crossover = Crossover(months);
		if (crossover >= 0)
		{
			long hour = CWikiRecord.MonthStart(months[crossover].Month);
			string when = CWikiWords.MonthYear(w, hour);
			int day = (int)(hour / CGameState.HoursPerDay);
			int end = (int)(CWikiRecord.MonthStart(months[^1].Month) / CGameState.HoursPerDay);
			string tip = w.Text("WIKI_TIP_CROSSOVER", "From $MONTH$ its divisions lost more men than were put back into them, every month to $LAST$",
				("MONTH", when), ("LAST", CWikiWords.MonthYear(w, CWikiRecord.MonthStart(months[^1].Month))));
			chart.Marks.Add(new CWikiChartMark(day, EWikiMarkSymbol.Crossover, when, tip));
			chart.Spans.Add(new CWikiChartSpan(day, end, tip));
			note += " " + w.Text("WIKI_NOTE_CROSSOVER",
				"The crossover, marked, is the month from which losses outran replacements in every month after, for three months or more.");
		}
		var recorded = RecordedMonths(r);
		CPlaythroughTable lossRows = r.T("losses");
		// The rule behind a "[?]"; a chart cut short says so, printed.
		string? cut = null;
		if (lossRows.Count > 0 && CWikiRecord.MonthOf(lossRows.Hours[0] - 1) < recorded.Min)
		{
			cut = w.Text("WIKI_NOTE_REPLACEMENTS_FROM", "Replacements are recorded from $MONTH$ on; the months before are not drawn.",
				("MONTH", CWikiWords.MonthYear(w, CWikiRecord.MonthStart(recorded.Min))));
		}
		section.Blocks.Add(new CWikiBlock { Chart = chart, Hint = note, Note = cut });
		return section;
	}
}
