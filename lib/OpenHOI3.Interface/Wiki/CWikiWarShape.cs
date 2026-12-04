using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The shape of a war (<c>wiki.md</c>, section 4, *War*): to its *How the war turned*, the day each side held most of the
/// ground fought over and whether it held as much again, the day the lead in ground taken last changed, the largest swing
/// in thirty days, and the provinces each side took a day or a week as bars with the running total under them, its pockets
/// and surrenders marked; its bloodiest battles shaded on its charts over time; and in its statistics a calendar of the
/// war, a square a day. Every figure is a count of the record's rows; the ground is the turn section's - the provinces whose
/// control passed between the sides, a country's while it was in the war.
/// </summary>
public static class CWikiWarShape
{
	/// <summary>A war this many days long or shorter has a bar a day; a longer one a bar a week.</summary>
	public const int DailyBarsDays = 240;

	/// <summary>The window a swing is measured over, in days.</summary>
	public const int SwingDays = 30;

	/// <summary>The bloodiest battles on land shaded on the war's charts over time.</summary>
	public const int ShadedBattles = 5;

	/// <summary>The longest battle shaded, in days.</summary>
	public const int ShadedBattleDays = 90;

	public static void Add(CWikiRecord r, CWikiPage page, int war, List<string> side1, List<string> side2, string lead1, string lead2, long from, long to, bool over)
	{
		CWikiWords w = r.Words;
		const long Day = CGameState.HoursPerDay;
		var spans = r.WarSpans(war);
		int SideAt(string tag, long hour) => spans.TryGetValue(tag, out var m) && m.Spans.Any(s => (s.From < 0 || s.From <= hour) && (s.To < 0 || hour < s.To)) ? m.Side : 0;
		int fromDay = (int)(from / Day), toDay = (int)(to / Day), days = toDay - fromDay + 1;
		if (days < 2)
		{
			return;
		}

		// The provinces each side took from the other a day, and the ground fought over.
		CPlaythroughTable control = r.T("province_controller");
		var takes = new long[2][] { new long[days], new long[days] };
		var contested = new HashSet<int>();
		for (int row = control.FirstAtOrAfter(from); row < control.Count && control.Hours[row] <= to; row++)
		{
			long hour = control.Hours[row];
			int a = SideAt(r.Text(control[row, CWikiRecord.C(control, "from")]), hour), b = SideAt(r.Text(control[row, CWikiRecord.C(control, "to")]), hour);
			if (a != 0 && b != 0 && a != b)
			{
				takes[b - 1][(int)(hour / Day) - fromDay]++;
				contested.Add(control[row, CWikiRecord.C(control, "province")]);
			}
		}
		var turn = page.Sections.FirstOrDefault(s => s.Heading == w.Text("WIKI_SECTION_TURN", "How the war turned"));
		AddCalendar(r, page, war, from, to, fromDay, days, takes);
		if (turn is null)
		{
			return;
		}

		List<CWikiRun> Name(int side, bool capital) => side == 1 ? CWikiWarPage.SideName(r, side1, lead1, capital) : CWikiWarPage.SideName(r, side2, lead2, capital);
		string Label(int side) => side == 1 ? CWikiWarPage.SideLabel(r, side1, lead1) : CWikiWarPage.SideLabel(r, side2, lead2);
		var told = new List<CWikiRun>();
		void Say(List<CWikiRun> sentence)
		{
			if (told.Count > 0)
			{
				told.Add(CWikiRun.Plain(" "));
			}
			told.AddRange(sentence);
		}

		// The high-water mark: the side that lost most of the most ground it ever held, by the hour.
		// The side the sentence before named, which the next calls "it" rather than name again.
		int named = 0;
		if (HighWater(r, war, contested, from, to, SideAt) is { } mark)
		{
			named = mark.Side;
			Say(mark.Stretches == 1
				? w.Runs(over ? "WIKI_SHAPE_HIGH_WATER" : "WIKI_SHAPE_HIGH_WATER_GOING",
					over ? "Counted hour by hour, $SIDE$ reached its high-water mark on $DATE$, when it held $N$ of the provinces that passed between the sides; it never held as many again."
						: "Counted hour by hour, $SIDE$ reached its high-water mark on $DATE$, when it held $N$ of the provinces that have passed between the sides; it has not held as many since.",
					("SIDE", Name(mark.Side, false)), ("DATE", Plain(w.Date(mark.First))), ("N", Plain(CWikiWords.Figure(mark.Most))))
				: w.Runs("WIKI_SHAPE_HIGH_WATER_AGAIN", "Counted hour by hour, $SIDE$ reached its high-water mark of $N$ of those provinces on $DATE$, and held as many for the last time on $LAST$.",
					("SIDE", Name(mark.Side, false)), ("N", Plain(CWikiWords.Figure(mark.Most))), ("DATE", Plain(w.Date(mark.First))), ("LAST", Plain(w.Date(mark.Last)))));
		}

		// The running total: the first side's provinces taken less the second's, at each day's end.
		var net = new long[days];
		for (int d = 0; d < days; d++)
		{
			net[d] = (d > 0 ? net[d - 1] : 0) + takes[0][d] - takes[1][d];
		}
		// The lead: whichever side the total favours, a day it is even changing nothing.
		var changes = new List<(int Day, int Side)>();
		int ahead = 0;
		for (int d = 0; d < days; d++)
		{
			int side = net[d] > 0 ? 1 : net[d] < 0 ? 2 : 0;
			if (side != 0 && side != ahead)
			{
				if (ahead != 0)
				{
					changes.Add((fromDay + d, side));
				}
				ahead = side;
			}
		}
		int now = net[^1] > 0 ? 1 : net[^1] < 0 ? 2 : 0;
		if (changes.Count == 1)
		{
			(int day, int side) = changes[0];
			Say(w.Runs(side != now ? "WIKI_SHAPE_LEAD_LOST" : over ? "WIKI_SHAPE_LEAD_KEPT" : "WIKI_SHAPE_LEAD_KEEPS",
				side != now ? "$A$ was ahead in ground taken until $B$ went ahead on $DATE$; by the end neither was."
					: over ? "$A$ was ahead in ground taken until $B$ went ahead on $DATE$, a lead it kept to the end."
					: "$A$ was ahead in ground taken until $B$ went ahead on $DATE$, a lead it has kept since.",
				("A", named == 3 - side ? Plain(w.Text("WIKI_IT", "It")) : Name(3 - side, true)), ("B", Name(side, false)), ("DATE", Plain(w.Date(CDate.FromDayNumber(day))))));
		}
		else if (changes.Count > 1)
		{
			(int day, int side) = changes[^1];
			Say(w.Runs(side != now ? "WIKI_SHAPE_LEAD_CHANGED_EVEN" : over ? "WIKI_SHAPE_LEAD_CHANGED" : "WIKI_SHAPE_LEAD_CHANGED_GOING",
				side != now ? "The lead in ground taken changed hands $N$ times; $B$ went ahead for the last time on $DATE$."
					: over ? "The lead in ground taken changed hands $N$ times; $B$ went ahead for the last time on $DATE$ and stayed ahead to the end."
					: "The lead in ground taken has changed hands $N$ times; $B$ went ahead for the last time on $DATE$ and is ahead today.",
				("N", Plain(w.Count(changes.Count))), ("B", Name(side, false)), ("DATE", Plain(w.Date(CDate.FromDayNumber(day))))));
		}

		// The largest swing: the thirty days in which the total moved most, either way.
		if (days >= SwingDays)
		{
			int best = -1;
			long swing = 0;
			for (int d = 0; d + SwingDays <= days; d++)
			{
				long moved = net[d + SwingDays - 1] - (d > 0 ? net[d - 1] : 0);
				if (Math.Abs(moved) > Math.Abs(swing))
				{
					best = d;
					swing = moved;
				}
			}
			if (best >= 0)
			{
				CDate a = CDate.FromDayNumber(fromDay + best), b = CDate.FromDayNumber(fromDay + best + SwingDays - 1);
				Say(w.Runs("WIKI_SHAPE_SWING", "The largest swing in any $DAYS$ days came between $FROM$ and $TO$, when $SIDE$ took $N$ more than it lost.",
					("DAYS", Plain(w.Count(SwingDays))), ("FROM", Plain(a.Year == b.Year ? CWikiWords.DayMonth(w, a.DayNumber * Day) : w.Date(a))),
					("TO", Plain(w.Date(b))), ("SIDE", Name(swing > 0 ? 1 : 2, false)),
					("N", Plain(w.Counted(Math.Abs(swing), "WIKI_N_PROVINCES", "province", "provinces")))));
			}
		}

		// The bars: a day or a week a bar, from the war's first day.
		// A war already being fought as the record began has its bars from the first day either side took ground.
		int lead = from == r.Began ? Math.Max(0, Enumerable.Range(0, days).FirstOrDefault(d => takes[0][d] + takes[1][d] > 0)) : 0;
		int bin = days - lead <= DailyBarsDays ? 1 : 7;
		var chart = new CWikiChart
		{
			Style = EWikiChartStyle.Bars, BinDays = bin,
			Unit = w.Text("WIKI_CHART_PROVINCES_TAKEN", "Provinces taken"), NetUnit = w.Text("WIKI_CHART_NET_TAKEN", "Taken less lost"),
		};
		chart.Lines.Add((Label(1), 0));
		chart.Lines.Add((Label(2), 1));
		for (int d = lead; d < days; d += bin)
		{
			int end = Math.Min(days, d + bin) - 1;
			long one = 0, two = 0;
			for (int i = d; i <= end; i++)
			{
				one += takes[0][i];
				two += takes[1][i];
			}
			chart.Points.Add((fromDay + d, new[] { one, two }));
			string when = end == d ? w.Date(CDate.FromDayNumber(fromDay + d)) : w.Span((fromDay + d) * Day, (fromDay + end) * Day);
			long total = net[end];
			chart.Tips.Add(string.Join("\n", when,
				w.Text("WIKI_CHART_TOOK", "$SIDE$ took $N$", ("SIDE", Label(1)), ("N", w.Counted(one, "WIKI_N_PROVINCES", "province", "provinces"))),
				w.Text("WIKI_CHART_TOOK", "$SIDE$ took $N$", ("SIDE", Label(2)), ("N", w.Counted(two, "WIKI_N_PROVINCES", "province", "provinces"))),
				total == 0 ? w.Text("WIKI_CHART_NET_EVEN", "Since the war began: even")
					: w.Text("WIKI_CHART_NET", "Since the war began: $SIDE$ $N$ ahead", ("SIDE", Label(total > 0 ? 1 : 2)), ("N", CWikiWords.Figure(Math.Abs(total))))));
		}
		AddMarks(r, chart, war, from, to);
		int at = Math.Min(1, turn.Blocks.Count);
		if (told.Count > 0)
		{
			turn.Blocks.Insert(at++, new CWikiBlock { Paragraph = told });
		}
		turn.Blocks.Insert(at, new CWikiBlock
		{
			Chart = chart,
			Note = w.Text(bin == 1 ? "WIKI_NOTE_SHAPE_DAYS" : "WIKI_NOTE_SHAPE_WEEKS",
				bin == 1 ? "A bar a day: the provinces each side took from the other, of those whose control passed between the sides, a country's while it was in the war. Below, the first side's provinces taken less the second's since the war began: ahead, more taken than lost. Triangles mark pockets of more than 50,000 men as they formed, rings surrenders."
					: "A bar a week: the provinces each side took from the other, of those whose control passed between the sides, a country's while it was in the war. Below, the first side's provinces taken less the second's since the war began: ahead, more taken than lost. Triangles mark pockets of more than 50,000 men as they formed, rings surrenders."),
		});
	}

	/// <summary>
	/// The high-water mark: of the two sides, the one whose most ground held - by the hour, over every change of hands and
	/// every country's joining and leaving - stands furthest above what it holds at the end, if it lost back at least five
	/// provinces or a tenth of the ground; when it first held that much, how many times it came back to it, and the day it
	/// last held it.
	/// </summary>
	public static (int Side, long Most, CDate First, CDate Last, int Stretches)? HighWater(CWikiRecord r, int war, HashSet<int> contested, long from, long to,
		Func<string, long, int> sideAt)
	{
		if (contested.Count == 0)
		{
			return null;
		}
		CPlaythroughTable control = r.T("province_controller"), sides = r.T("war_side");
		// Who holds each province of the ground: the last change by the war's first hour, else the first change's giver.
		var holder = new Dictionary<int, string>();
		foreach (int province in contested)
		{
			var changes = r.ControlOf(province);
			int last = changes.FindLastIndex(c => c.Hour <= from);
			holder[province] = last >= 0 ? changes[last].To : changes[0].From;
		}
		var count = new long[2];
		void Recount(long hour)
		{
			count[0] = count[1] = 0;
			foreach (string tag in holder.Values)
			{
				int side = sideAt(tag, hour);
				if (side != 0)
				{
					count[side - 1]++;
				}
			}
		}
		// The hours a country joined or left: every province's side may change then.
		var turns = new SortedSet<long>(sides.Where(CWikiRecord.C(sides, "war"), war).Select(row => (long)sides.Hours[row]).Where(h => h > from && h <= to));
		var series = new List<(long Hour, long One, long Two)>();
		Recount(from);
		series.Add((from, count[0], count[1]));
		int row = control.FirstAtOrAfter(from + 1);
		while (true)
		{
			long next = Math.Min(row < control.Count && control.Hours[row] <= to ? control.Hours[row] : long.MaxValue, turns.Count > 0 ? turns.Min : long.MaxValue);
			if (next == long.MaxValue)
			{
				break;
			}
			bool recount = false;
			if (turns.Count > 0 && turns.Min == next)
			{
				turns.Remove(next);
				recount = true;
			}
			for (; row < control.Count && control.Hours[row] == next; row++)
			{
				int province = control[row, CWikiRecord.C(control, "province")];
				if (!holder.TryGetValue(province, out string? was))
				{
					continue;
				}
				string now = r.Text(control[row, CWikiRecord.C(control, "to")]);
				holder[province] = now;
				if (!recount)
				{
					int a = sideAt(was, next), b = sideAt(now, next);
					if (a != 0)
					{
						count[a - 1]--;
					}
					if (b != 0)
					{
						count[b - 1]++;
					}
				}
			}
			if (recount)
			{
				Recount(next);
			}
			series.Add((next, count[0], count[1]));
		}
		long enough = Math.Max(5, contested.Count / 10);
		(int Side, long Most, CDate First, CDate Last, int Stretches)? best = null;
		long bestFall = 0;
		for (int side = 1; side <= 2; side++)
		{
			long Of((long Hour, long One, long Two) s) => side == 1 ? s.One : s.Two;
			long most = series.Max(Of), fall = most - Of(series[^1]);
			if (fall < enough || fall <= bestFall)
			{
				continue;
			}
			int stretches = 0, first = -1, lastEnd = -1;
			for (int i = 0; i < series.Count; i++)
			{
				bool at = Of(series[i]) == most;
				if (at && (i == 0 || Of(series[i - 1]) != most))
				{
					stretches++;
					first = first < 0 ? i : first;
				}
				if (!at && i > 0 && Of(series[i - 1]) == most)
				{
					lastEnd = i;
				}
			}
			bestFall = fall;
			best = (side, most, CWikiRecord.DateOf(series[first].Hour), CWikiRecord.DateOf(series[lastEnd].Hour), stretches);
		}
		return best;
	}

	/// <summary>
	/// The war's marks on a chart over time: each pocket of more than 50,000 men as it formed, and each surrender of a
	/// country of the war.
	/// </summary>
	public static void AddMarks(CWikiRecord r, CWikiChart chart, int war, long from, long to)
	{
		CWikiWords w = r.Words;
		const long Day = CGameState.HoursPerDay;
		CPlaythroughTable pockets = r.T("pocket_started"), surrenders = r.T("surrender");
		foreach (int row in pockets.Where(CWikiRecord.C(pockets, "war"), war))
		{
			long formed = pockets[row, CWikiRecord.C(pockets, "formed")];
			long men = pockets[row, CWikiRecord.C(pockets, "men")];
			if (men <= 50_000 || formed < from || formed > to)
			{
				continue;
			}
			string name = CWikiPocketPage.Name(r, row);
			chart.Marks.Add(new CWikiChartMark((int)(formed / Day), EWikiMarkSymbol.Pocket, r.Province(pockets[row, CWikiRecord.C(pockets, "province")]),
				w.Text("WIKI_CHART_MARK_POCKET", "$NAME$\nFormed $DATE$: $D$ of $C$, $MEN$ men",
					("NAME", name), ("DATE", w.Date(formed)), ("D", w.Counted(pockets[row, CWikiRecord.C(pockets, "divisions")], "WIKI_N_DIVISIONS", "division", "divisions")),
					("C", r.Country(r.Text(pockets[row, CWikiRecord.C(pockets, "country")]))), ("MEN", CWikiWords.Figure(men))),
				new CWikiAddress(EWikiKind.Pocket, pockets[row, CWikiRecord.C(pockets, "pocket")].ToString())));
		}
		foreach (int row in surrenders.Where(CWikiRecord.C(surrenders, "war"), war))
		{
			long hour = surrenders.Hours[row];
			if (hour < from || hour > to)
			{
				continue;
			}
			string tag = r.Text(surrenders[row, CWikiRecord.C(surrenders, "country")]), by = r.Text(surrenders[row, CWikiRecord.C(surrenders, "to")]);
			chart.Marks.Add(new CWikiChartMark((int)(hour / Day), EWikiMarkSymbol.Surrender, r.Country(tag),
				w.Text("WIKI_CHART_MARK_SURRENDER", "$C$ surrendered to $BY$ on $DATE$", ("C", r.Country(tag)), ("BY", r.Country(by)), ("DATE", w.Date(hour))),
				new CWikiAddress(EWikiKind.Country, tag)));
		}
	}

	/// <summary>
	/// Battles as spans shaded on a chart over time (<see cref="CWikiChart.Spans"/>): each from its first day to its last,
	/// its name, dates and the men it cost on land on hover - the figure its own page gives - and its page on a click.
	/// </summary>
	public static List<CWikiChartSpan> BattleSpans(CWikiRecord r, IEnumerable<int> battles) => battles
		.Select(b => new CWikiChartSpan((int)(r.Eng(b).Start / CGameState.HoursPerDay), (int)(r.BattleEnd(b) / CGameState.HoursPerDay),
			r.LandMenLost(b) > 0
				? r.Words.Text("WIKI_CHART_SPAN_BATTLE", "$NAME$\n$DATES$: $MEN$ men lost on both sides", ("NAME", r.BattleName(b)), ("DATES", r.BattleDates(b)), ("MEN", CWikiWords.Figure(r.LandMenLost(b))))
				: r.BattleName(b) + "\n" + r.BattleDates(b),
			new CWikiAddress(EWikiKind.Battle, b.ToString()))).ToList();

	/// <summary>The campaign's five bloodiest battles on land of ninety days or fewer, shaded on its chart of the men in the field.</summary>
	public static void ShadeCampaignBattles(CWikiRecord r, CWikiSection section, CWikiChart chart, IEnumerable<int> battles)
	{
		var spans = BattleSpans(r, Bloodiest(r, battles, ShadedBattles));
		if (spans.Count > 0)
		{
			chart.Spans.AddRange(spans);
			section.Blocks.Add(new CWikiBlock { Note = r.Words.Text("WIKI_NOTE_SHADED_CAMPAIGN",
				"Shaded: the campaign's five bloodiest battles on land of ninety days or fewer, each from its first day to its last.") });
		}
	}

	/// <summary>The battles a unit lost most in shaded on its chart of strength: as many as twelve, of ninety days or fewer, the most lost first.</summary>
	public static void ShadeUnitBattles(CWikiRecord r, CWikiSection section, CWikiChart chart, IReadOnlyDictionary<int, long> lost)
	{
		var battles = lost.Where(p => r.BattleDays(p.Key) <= ShadedBattleDays).OrderByDescending(p => p.Value).ThenBy(p => p.Key).Take(UnitBattles).Select(p => p.Key).ToList();
		if (battles.Count > 0)
		{
			chart.Spans.AddRange(BattleSpans(r, battles));
			section.Blocks.Add(new CWikiBlock { Note = battles.Count == lost.Count
				? r.Words.Text("WIKI_NOTE_SHADED_UNIT_ALL", "Shaded: the battles it lost strength in, each from its first day to its last.")
				: r.Words.Text("WIKI_NOTE_SHADED_UNIT", "Shaded: the battles of ninety days or fewer it lost most in, as many as twelve, each from its first day to its last.") });
		}
	}

	/// <summary>The most battles shaded on a unit's chart.</summary>
	public const int UnitBattles = 12;

	/// <summary>
	/// The bloodiest battles on land of some, of <see cref="ShadedBattleDays"/> days or fewer - a battle of months would
	/// shade half a chart and explain no dip - the first of the most men lost, ties by number.
	/// </summary>
	public static List<int> Bloodiest(CWikiRecord r, IEnumerable<int> battles, int most) => battles.Distinct()
		.Where(b => r.Eng(b).Kind == ECombatKind.Land && r.LandMenLost(b) > 0 && r.BattleDays(b) <= ShadedBattleDays)
		.OrderByDescending(r.LandMenLost).ThenBy(b => b).Take(most).ToList();

	/// <summary>
	/// The war a day at a time, in its statistics: a square a day, shaded by the engagements on land under way in it that
	/// day by steps printed under it, each day's figures on hover and its page on a click.
	/// </summary>
	private static void AddCalendar(CWikiRecord r, CWikiPage page, int war, long from, long to, int fromDay, int days, long[][] takes)
	{
		CWikiWords w = r.Words;
		const long Day = CGameState.HoursPerDay;
		var fought = new long[days];
		var begun = new long[days];
		foreach (int n in r.EngagementsOfWar(war))
		{
			var e = r.Eng(n);
			if (e.Kind != ECombatKind.Land)
			{
				continue;
			}
			int first = (int)(Math.Max(from, e.Start) / Day) - fromDay, last = (int)(Math.Min(to, e.End) / Day) - fromDay;
			for (int d = Math.Max(0, first); d <= Math.Min(days - 1, last); d++)
			{
				fought[d]++;
			}
			if (e.Start >= from && e.Start <= to)
			{
				begun[(int)(e.Start / Day) - fromDay]++;
			}
		}
		long most = fought.Max();
		if (most == 0)
		{
			return;
		}
		var chart = new CWikiChart { Style = EWikiChartStyle.Calendar, Unit = w.Text("WIKI_CHART_ENGAGEMENTS", "Engagements on land") };
		foreach ((long least, string label) in Steps(w, fought))
		{
			chart.Bins.Add((least, label));
		}
		// A war already being fought as the record began starts its calendar on its first day of fighting the record saw.
		int start = from == r.Began ? Array.FindIndex(fought, f => f > 0) : 0;
		for (int d = start; d < days; d++)
		{
			chart.Points.Add((fromDay + d, new[] { fought[d] }));
			var lines = new List<string> { w.Date(CDate.FromDayNumber(fromDay + d)),
				w.Text("WIKI_CHART_DAY_FOUGHT", "Engagements on land under way: $N$", ("N", CWikiWords.Figure(fought[d]))) };
			if (begun[d] > 0)
			{
				lines.Add(w.Text("WIKI_CHART_DAY_BEGUN", "Begun that day: $N$", ("N", CWikiWords.Figure(begun[d]))));
			}
			if (takes[0][d] + takes[1][d] > 0)
			{
				lines.Add(w.Text("WIKI_CHART_DAY_TAKEN", "Provinces that passed between the sides: $N$", ("N", CWikiWords.Figure(takes[0][d] + takes[1][d]))));
			}
			chart.Tips.Add(string.Join("\n", lines));
		}
		var section = new CWikiSection(w.Text("WIKI_STAT_CALENDAR", "The war day by day"));
		section.Blocks.Add(new CWikiBlock { Chart = chart, Note = w.Text("WIKI_NOTE_CALENDAR",
			"A square a day, shaded by the war's engagements on land under way that day - an engagement counts on every day it was fought, in part or whole. A day's square opens its page.") });
		page.Statistics.Add(section);
	}

	/// <summary>
	/// A calendar's printed steps for its days' counts: none, then from one, and from each quartile of the days with any -
	/// the day a quarter, half and three quarters of the way along them in order - rounded to two figures; fewer where two
	/// would meet. The legend prints them, so the rule a square is shaded by is on the page.
	/// </summary>
	public static List<(long From, string Label)> Steps(CWikiWords w, IReadOnlyList<long> values)
	{
		static long Round(double x)
		{
			if (x < 1)
			{
				return 1;
			}
			double magnitude = Math.Max(1, Math.Pow(10, Math.Floor(Math.Log10(x)) - 1));
			return (long)(Math.Round(x / magnitude) * magnitude);
		}
		var some = values.Where(v => v > 0).OrderBy(v => v).ToList();
		var bounds = new List<long> { 1 };
		foreach (double share in new[] { 0.25, 0.5, 0.75 })
		{
			long b = some.Count == 0 ? 0 : Round(some[(int)(share * (some.Count - 1))]);
			if (b > bounds[^1])
			{
				bounds.Add(b);
			}
		}
		var steps = new List<(long, string)> { (0, w.Text("WIKI_CHART_STEP_NONE", "None")) };
		for (int i = 0; i < bounds.Count; i++)
		{
			long low = bounds[i];
			string label = i == bounds.Count - 1 ? w.Text("WIKI_CHART_STEP_MORE", "$N$ or more", ("N", CWikiWords.Figure(low)))
				: bounds[i + 1] - 1 == low ? CWikiWords.Figure(low)
				: w.Text("WIKI_CHART_STEP_RANGE", "$A$–$B$", ("A", CWikiWords.Figure(low)), ("B", CWikiWords.Figure(bounds[i + 1] - 1)));
			steps.Add((low, label));
		}
		return steps;
	}
}
