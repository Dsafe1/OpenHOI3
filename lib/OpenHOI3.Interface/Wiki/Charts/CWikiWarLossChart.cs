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
/// </summary>
public static class CWikiWarLossChart
{
	/// <summary>
	/// The chart, or null where there is nothing to draw: no man lost on either side, or fewer than two months.
	/// <paramref name="from"/> and <paramref name="to"/> are the war's first and last hours, the last today's for one going on.
	/// </summary>
	public static CWikiChart? Chart(CWikiRecord r, int war, CWikiBelligerents sides, long from, long to)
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
		var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_MEN_LOST", "Men lost"), Labelled = true };
		chart.Lines.Add((sides.Label(1), 0));
		chart.Lines.Add((sides.Label(2), 1));
		var exact = new long[2];
		var shown = new long[2];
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
			chart.Points.Add((month, men));
			string Told(int side) => w.Text("WIKI_TIP_WAR_LOSSES", "$SIDE$: $N$ ($ALL$ in all by the month's end)",
				("SIDE", chart.Lines[side].Label), ("N", CWikiWords.Figure(men[side])), ("ALL", CWikiWords.Figure(shown[side])));
			chart.Tips.Add(CWikiWords.MonthYear(w, (long)month * CGameState.HoursPerDay) + "\n" + Told(0) + "\n" + Told(1));
		}
		return chart;
	}

	/// <summary>The chart in a section of the statistics of its own, with the rule of its figures behind a [?]; null where it has none.</summary>
	public static CWikiSection? Section(CWikiRecord r, int war, CWikiBelligerents sides, long from, long to)
	{
		if (Chart(r, war, sides, from, to) is not { } chart)
		{
			return null;
		}
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_STAT_WAR_LOSSES", "Casualties by month"));
		section.Blocks.Add(new CWikiBlock { Chart = chart, Hint = w.Text("WIKI_NOTE_WAR_LOSSES",
			"The men each side lost in the war's land battles, by the month each engagement began: a point of a brigade's strength is a hundred men, the game's own rule. A country is counted on the side it was on as the engagement began. Each side's months add up to its total under Casualties; the figures by the lines are each side's worst month and its last, where there is room.") });
		return section;
	}
}
