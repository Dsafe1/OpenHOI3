using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A war's casualties by month, in its statistics (<c>wiki.md</c>, section 4, *War*): a line a side, a point a month from
/// the month it began - the record's first where it began before - to the month it ended, or to today's, a month at either
/// end it was fought less than a week of and lost nothing in left out; each point the
/// men the side lost in the land engagements of the war begun that month, counted as the page's casualties count them
/// (<see cref="CWikiRecord.WarLossesByMonth"/>): each of the side's countries while on it, its strength lost summed exact.
/// A month's men are the side's running total rounded down less the month before's, so that its months add up to the total
/// the infobox and the casualties table give, to the man - the strength of each month rounded alone would not. Its worst
/// month and its last are labelled with their figures; every month's on hover, with the running total.
/// Beside it, the same months to date (<see cref="ToDate"/>): each point the running total itself, made men once, so that
/// the last is the page's total; and a third line of both sides together, their strength made men once, its last the
/// casualties table's "Both sides".
/// </summary>
public static class CWikiWarLossChart
{
	/// <summary>
	/// The chart, or null where there is nothing to draw: no man lost on either side, or fewer than two months.
	/// <paramref name="from"/> and <paramref name="to"/> are the war's first and last hours, the last today's for one going on.
	/// </summary>
	public static CWikiChart? Chart(CWikiRecord r, int war, CWikiBelligerents sides, long from, long to) => Build(r, war, sides, from, to, toDate: false);

	/// <summary>
	/// The casualties to date: the same lines and months as <see cref="Chart"/>, and null where it is, each point the men the
	/// side had lost from the war's start to the month's end - its exact strength summed and made men once, never the
	/// months' men added, so the last point is the side's total under Casualties to the man. Each line's last point is
	/// labelled with its figure, its highest being the same.
	/// </summary>
	public static CWikiChart? ToDate(CWikiRecord r, int war, CWikiBelligerents sides, long from, long to) => Build(r, war, sides, from, to, toDate: true);

	private static CWikiChart? Build(CWikiRecord r, int war, CWikiBelligerents sides, long from, long to, bool toDate)
	{
		CWikiWords w = r.Words;
		var members = new[] { sides.Side1.ToHashSet(), sides.Side2.ToHashSet() };
		// Each side's exact strength lost a month, of its countries while on it, as the page's totals take them.
		var strength = new SortedDictionary<int, long[]>();
		foreach (var pair in r.WarLossesByMonth(war))
		{
			(string tag, int side, int month) = pair.Key;
			if (side is 1 or 2 && members[side - 1].Contains(tag) && pair.Value.LandStrength != 0)
			{
				long[] at = strength.TryGetValue(month, out var s) ? s : strength[month] = new long[2];
				at[side - 1] += pair.Value.LandStrength;
			}
		}
		if (strength.Values.All(s => s[0] == 0 && s[1] == 0))
		{
			return null;
		}
		// Every month from the war's first to its last, and any a loss fell in outside them, a month without a loss a nought.
		int First(long hour)
		{
			CDate d = CWikiRecord.DateOf(hour);
			return new CDate(d.Year, d.Month, 1).DayNumber;
		}
		// A month at either end that the war was fought less than a week of, with nothing lost in it, is left out: its nought
		// would read as a lull where the war had barely begun, was all but over, or the record is read days into the month.
		const long Week = 7 * CGameState.HoursPerDay;
		to = Math.Max(from, to);
		int first = First(from), last = First(to);
		int Step(int month, int by) => CDate.FromDayNumber(month).AddMonths(by).DayNumber;
		if (first < last && !strength.ContainsKey(first) && (long)Step(first, 1) * CGameState.HoursPerDay - from < Week)
		{
			first = Step(first, 1);
		}
		if (last > first && !strength.ContainsKey(last) && to - (long)last * CGameState.HoursPerDay < Week)
		{
			last = Step(last, -1);
		}
		int start = Math.Min(first, strength.Keys.First()), end = Math.Max(last, strength.Keys.Last());
		var months = new List<int>();
		for (var month = CDate.FromDayNumber(start); month.DayNumber <= end; month = month.AddMonths(1))
		{
			months.Add(month.DayNumber);
		}
		if (months.Count < 2)
		{
			return null;
		}
		var chart = new CWikiChart
		{
			Unit = toDate ? w.Text("WIKI_CHART_MEN_LOST_TO_DATE", "Men lost to date") : w.Text("WIKI_CHART_MEN_LOST", "Men lost"),
			Labelled = true,
		};
		chart.Lines.Add((sides.Label(1), 0));
		chart.Lines.Add((sides.Label(2), 1));
		if (toDate)
		{
			// To date, a third line of both sides together: their exact strength made men once, so its last point is the
			// casualties table's "Both sides" row.
			chart.Lines.Add((w.Text("WIKI_CHART_BOTH_SIDES", "Both sides"), 2));
		}
		var exact = new long[2];
		var shown = new long[2];
		long both = 0;
		foreach (int month in months)
		{
			long[] lost = strength.GetValueOrDefault(month) ?? new long[2];
			var men = new long[2];
			for (int side = 0; side < 2; side++)
			{
				exact[side] += lost[side];
				long running = CWikiRecord.Men(exact[side]);
				men[side] = running - shown[side];
				shown[side] = running;
			}
			// Both sides' exact strength made men once, as the casualties table's "Both sides" row is.
			long bothNow = CWikiRecord.Men(exact[0] + exact[1]), bothInMonth = bothNow - both;
			both = bothNow;
			// To date, the running total itself: the exact strength so far made men, as the page's total is.
			chart.Points.Add((month, toDate ? new[] { shown[0], shown[1], both } : men));
			string Told(int side) => toDate
				? w.Text("WIKI_TIP_WAR_LOSSES_TO_DATE", "$SIDE$: $ALL$ by the month's end ($N$ in the month)",
					("SIDE", chart.Lines[side].Label), ("ALL", CWikiWords.Figure(shown[side])), ("N", CWikiWords.Figure(men[side])))
				: w.Text("WIKI_TIP_WAR_LOSSES", "$SIDE$: $N$ ($ALL$ in all by the month's end)",
					("SIDE", chart.Lines[side].Label), ("N", CWikiWords.Figure(men[side])), ("ALL", CWikiWords.Figure(shown[side])));
			string tip = CWikiWords.MonthYear(w, (long)month * CGameState.HoursPerDay) + "\n" + Told(0) + "\n" + Told(1);
			if (toDate)
			{
				tip += "\n" + w.Text("WIKI_TIP_WAR_LOSSES_BOTH", "Both sides: $ALL$ by the month's end ($N$ in the month)",
					("ALL", CWikiWords.Figure(both)), ("N", CWikiWords.Figure(bothInMonth)));
			}
			chart.Tips.Add(tip);
		}
		return chart;
	}

	/// <summary>
	/// The two charts in sections of the statistics of their own, by month and to date, each with the rule of its figures
	/// behind a [?]; none where the war has no chart.
	/// </summary>
	public static List<CWikiSection> Sections(CWikiRecord r, int war, CWikiBelligerents sides, long from, long to)
	{
		var sections = new List<CWikiSection>();
		if (Chart(r, war, sides, from, to) is not { } chart || ToDate(r, war, sides, from, to) is not { } toDate)
		{
			return sections;
		}
		CWikiWords w = r.Words;
		var byMonth = new CWikiSection(w.Text("WIKI_STAT_WAR_LOSSES", "Casualties by month"));
		byMonth.Blocks.Add(new CWikiBlock { Chart = chart, Hint = w.Text("WIKI_NOTE_WAR_LOSSES",
			"The men each side lost in the war's land battles, by the month each engagement began: a point of a brigade's strength is a hundred men, the game's own rule. A country is counted on the side it was on as the engagement began. Each side's months add up to its total under Casualties; the figures by the lines are each side's worst month and its last, where there is room.") });
		sections.Add(byMonth);
		var soFar = new CWikiSection(w.Text("WIKI_STAT_WAR_LOSSES_TO_DATE", "Casualties to date"));
		soFar.Blocks.Add(new CWikiBlock { Chart = toDate, Hint = w.Text("WIKI_NOTE_WAR_LOSSES_TO_DATE",
			"The men each side had lost in the war's land battles from its start to the end of each month, counted as the casualties by month are, and both sides' together. Each side's last point, the figure by its line, is its total under Casualties; the last of both sides is the casualties table's Both sides.") });
		sections.Add(soFar);
		return sections;
	}
}
