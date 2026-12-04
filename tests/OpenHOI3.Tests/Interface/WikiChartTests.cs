using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The Wiki's charts (<c>docs/mechanics/wiki.md</c>, section 5b) - laid out once as shapes for the window and the saved
/// page, every figure on hover exact - and the pages built on them: a war's shape, its calendar, a day's page, a
/// sparkline (section 4).
/// </summary>
public class WikiChartTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	private static readonly CWikiWords Words = new(Localise);

	/// <summary>
	/// Germany and Poland at war from the record's first hour, over seven Polish provinces and Warsaw: Germany takes four on
	/// the second day and three on the third; Poland takes three back on the tenth and three on the twelfth; and a German
	/// division attacks a Polish one at Mlawa on the first, third and fifth days.
	/// </summary>
	private static (CGameState State, CWiki Wiki, long Start) Front()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
			}.Concat(Enumerable.Range(1, 8).Select(i => new CProvince(i, i == 8 ? "Warsaw" : "Front " + i, isSea: false) { Owner = Pol, Controller = Pol }))
			.Append(new CProvince(9, "Berlin", isSea: false) { Owner = Ger, Controller = Ger }).ToArray(),
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id, string name)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = name };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Division(Ger, 1, "1. Infanterie-Division"), polish = Division(Pol, 2, "8 Dywizja Piechoty");
		state.Playthrough.Start(state);
		long start = state.TotalHours;
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);

		void Take(int day, int province, CCountryTag by)
		{
			state.SetClock(start + day * 24 + 6);
			CProvinceHands.SetController(state, state.Province(province), by);
		}
		for (int i = 0; i < 3; i++)
		{
			state.SetClock(start + i * 48 + 1);
			var battle = new CCombat(1, ECombatKind.Land);
			battle.Attacker.Add(german);
			battle.Defender.Add(polish);
			state.Combats.Add(battle);
			CStrengthTrace.Lost(state, german.SubUnits[0], 1_000, ELossCause.Combat, battle);
			CStrengthTrace.Lost(state, polish.SubUnits[0], 2_000, ELossCause.Combat, battle);
			state.SetClock(start + i * 48 + 12);
			battle.IsConcluded = true;
			state.Playthrough.BattleEnded(state, battle);
			state.Combats.Remove(battle);
		}
		foreach ((int day, int province, CCountryTag by) in new[] { (1, 1, Ger), (1, 2, Ger), (1, 3, Ger), (1, 4, Ger), (2, 5, Ger), (2, 6, Ger), (2, 7, Ger),
			(9, 2, Pol), (9, 3, Pol), (9, 4, Pol), (11, 5, Pol), (11, 6, Pol), (11, 7, Pol) })
		{
			Take(day, province, by);
		}
		state.SetClock(start + 40 * 24);
		return (state, new CWiki(Localise), start);
	}

	[Fact]
	public void A_line_charts_columns_tell_each_points_date_and_figures_and_a_mark_its_page()
	{
		var chart = new CWikiChart { Unit = "Men" };
		chart.Lines.Add(("Germany", 0));
		chart.Lines.Add(("Poland", 1));
		int day = new CDate(1939, 9, 1).DayNumber;
		chart.Points.Add((day, new long[] { 100, 50 }));
		chart.Points.Add((day + 30, new long[] { 1_250, 40 }));
		chart.Marks.Add(new CWikiChartMark(day + 10, EWikiMarkSymbol.Surrender, "Poland", "Poland surrendered", new CWikiAddress(EWikiKind.Country, "POL")));
		CWikiChartDrawing d = CWikiChartLayout.Lay(chart, 760, Words);

		// The plot's left half answers with the first point, its right with the last.
		var hits = d.Shapes.Where(s => s.Kind == EWikiShapeKind.Hit && s.Link is null).ToList();
		Assert.Equal(2, hits.Count);
		Assert.Equal("1 September 1939\nGermany: 100\nPoland: 50", hits[0].Tip);
		Assert.Equal("1 October 1939\nGermany: 1,250\nPoland: 40", hits[1].Tip);
		// The mark is drawn over the columns: it answers where it stands.
		CWikiShape markHit = d.Shapes.Single(s => s.Link is { Kind: EWikiKind.Country });
		Assert.Same(markHit, d.At((markHit.Points[0] + markHit.Points[2]) / 2, markHit.Points[^1] - 20));
		// The legend and the unit are over the plot, words of the page's.
		Assert.Contains(d.Shapes, s => s.Kind == EWikiShapeKind.Text && s.Text == "Men");
		Assert.Contains(d.Shapes, s => s.Kind == EWikiShapeKind.Text && s.Text == "Poland" && s.Ink == EWikiInk.Axis);
	}

	[Fact]
	public void A_shape_holds_a_point_by_the_even_odd_rule_and_a_smoothed_line_never_passes_its_figures()
	{
		var square = new CWikiShape { Kind = EWikiShapeKind.Polygon, Points = new double[] { 0, 0, 10, 0, 10, 10, 0, 10 } };
		Assert.True(square.Contains(5, 5));
		Assert.False(square.Contains(15, 5));
		var rect = new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(2, 2, 4, 4) };
		Assert.True(rect.Contains(3, 5));
		Assert.False(rect.Contains(7, 3));

		double[] values = { 0, 10, 10, 2, 50 };
		double[] smooth = CWikiStreamLayout.Smooth(values, new double[] { 0, 1, 2, 3, 4 });
		Assert.Equal(33, smooth.Length);
		for (int i = 0; i < values.Length; i++)
		{
			Assert.Equal(values[i], smooth[i * 8], 9);
		}
		// Between two equal figures it stays level; between any two, within them.
		Assert.All(smooth.Skip(8).Take(9), v => Assert.Equal(10, v, 9));
		for (int i = 0; i + 1 < values.Length; i++)
		{
			double low = Math.Min(values[i], values[i + 1]), high = Math.Max(values[i], values[i + 1]);
			Assert.All(smooth.Skip(i * 8).Take(9), v => Assert.InRange(v, low - 1e-9, high + 1e-9));
		}
	}

	[Fact]
	public void A_calendar_shades_a_day_by_the_printed_steps_and_opens_its_page()
	{
		List<(long From, string Label)> steps = CWikiWarShape.Steps(Words, new long[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 40, 0 });
		// None, then from one and from each quartile of the days with any: 2, 4 and 7 of 1...8 and 40.
		Assert.Equal(new long[] { 0, 1, 3, 5, 7 }, steps.Select(s => s.From));
		Assert.Equal(new[] { "None", "1–2", "3–4", "5–6", "7 or more" }, steps.Select(s => s.Label));

		var chart = new CWikiChart { Style = EWikiChartStyle.Calendar, Unit = "Engagements" };
		chart.Bins.AddRange(steps);
		int first = new CDate(1940, 12, 30).DayNumber;
		foreach ((int day, long value) in new[] { (first, 0L), (first + 1, 6L), (first + 2, 40L) })
		{
			chart.Points.Add((day, new[] { value }));
			chart.Tips.Add(Words.Date(CDate.FromDayNumber(day)) + ": " + value);
		}
		CWikiChartDrawing d = CWikiChartLayout.Lay(chart, 760, Words);
		var squares = d.Shapes.Where(s => s.Link is { Kind: EWikiKind.Day }).ToList();
		Assert.Equal(3, squares.Count);
		Assert.Equal(new[] { 0, 3, 4 }, squares.Select(s => s.Colour));
		Assert.Equal("wiki://day/1941-01-01", squares[2].Link.ToString());
		Assert.Equal("1 January 1941: 40", squares[2].Tip);
		// Three days across a new year: one band from the first, named for both years.
		Assert.Contains(d.Shapes, s => s.Text == "1940–41" && s.Bold);
		Assert.DoesNotContain(d.Shapes, s => s.Text == "1941" && s.Bold);
	}

	[Fact]
	public void A_bar_charts_running_total_is_the_first_sides_bars_less_the_seconds()
	{
		var chart = new CWikiChart { Style = EWikiChartStyle.Bars, Unit = "Provinces taken", NetUnit = "Taken less lost", BinDays = 7 };
		chart.Lines.Add(("Germany", 0));
		chart.Lines.Add(("Poland", 1));
		int day = new CDate(1939, 9, 1).DayNumber;
		chart.Points.Add((day, new long[] { 5, 1 }));
		chart.Points.Add((day + 7, new long[] { 0, 6 }));
		chart.Points.Add((day + 14, new long[] { 3, 0 }));
		CWikiChartDrawing d = CWikiChartLayout.Lay(chart, 760, Words);
		// Four bars: none for a side with nought.
		Assert.Equal(4, d.Shapes.Count(s => s.Kind == EWikiShapeKind.Rect && s.Ink == EWikiInk.Side && s.Points[1] > 20));
		// The worm: nought, then 4, -2 and 1 at the weeks' ends, read back from the line's heights against nought's.
		CWikiShape worm = d.Shapes.Single(s => s.Kind == EWikiShapeKind.Line && s.Ink == EWikiInk.Ink);
		double[] y = Enumerable.Range(0, 4).Select(i => worm.Points[2 * i + 1]).ToArray();
		double unit = (y[0] - y[1]) / 4;
		Assert.Equal(-2, (y[0] - y[2]) / unit, 6);
		Assert.Equal(1, (y[0] - y[3]) / unit, 6);
	}

	[Fact]
	public void The_saved_page_writes_a_charts_tips_as_titles_and_its_hit_regions_unfilled()
	{
		var d = new CWikiChartDrawing(100, 50);
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(0, 0, 10, 10), Ink = EWikiInk.Level, Colour = 4, Tip = "3 May 1940: 7 & more" });
		d.Hit(CWikiShape.Corners(0, 0, 20, 20), "Plonsk");
		string svg = CWikiChartSvg.Write(d, "Test");
		Assert.Contains("<title>3 May 1940: 7 &amp; more</title>", svg);
		Assert.Contains("fill=\"" + CWikiChartSvg.Levels[4] + "\"", svg);
		Assert.Contains("<polygon fill=\"transparent\"", svg);
	}

	[Fact]
	public void A_flows_nodes_are_as_tall_as_what_flows_through_them_and_its_bands_tell_their_counts()
	{
		var chart = new CWikiChart { Style = EWikiChartStyle.Flow };
		chart.Nodes.Add(new CWikiChartNode("At the start", 0, 1));
		chart.Nodes.Add(new CWikiChartNode("Raised in 1940", 0, 1));
		chart.Nodes.Add(new CWikiChartNode("In service", 1, 1));
		chart.Nodes.Add(new CWikiChartNode("Destroyed", 1, 0));
		chart.Flows.Add(new CWikiChartFlow(0, 2, 30, "At the start, in service: 30 divisions"));
		chart.Flows.Add(new CWikiChartFlow(0, 3, 10, "At the start, destroyed: 10 divisions"));
		chart.Flows.Add(new CWikiChartFlow(1, 3, 20, "Raised in 1940, destroyed: 20 divisions"));
		CWikiChartDrawing d = CWikiChartLayout.Lay(chart, 760, Words);
		var nodes = d.Shapes.Where(s => s.Kind == EWikiShapeKind.Rect).ToList();
		Assert.Equal(4, nodes.Count);
		// Forty start, twenty raised; thirty in service, thirty destroyed: heights in those proportions.
		Assert.Equal(2, nodes[0].Points[3] / nodes[1].Points[3], 6);
		Assert.Equal(1, nodes[2].Points[3] / nodes[3].Points[3], 6);
		Assert.Equal("At the start (40)", nodes[0].Tip);
		Assert.Equal(3, d.Shapes.Count(s => s.Strip && s.Tip!.EndsWith("divisions")));
		Assert.Contains(d.Shapes, s => s.Text == "Destroyed (30)");
	}

	[Fact]
	public void A_sparkline_runs_from_nought_to_its_most_and_ends_at_the_figure_beside_it()
	{
		var spark = new CWikiSpark(new long[] { 201, 250, 316 }, "Industrial capacity");
		double[] p = spark.Points(40, 12);
		Assert.Equal(new double[] { 0, 20, 40 }, new[] { p[0], p[2], p[4] });
		Assert.Equal(1, p[5], 9);
		Assert.True(p[1] > p[3]);
		var run = CWikiRun.Sparkline(spark);
		Assert.Equal("", run.Text);
		Assert.Same(spark, run.Spark);
	}

	[Fact]
	public void A_wars_high_water_mark_is_the_most_ground_a_side_held_by_the_hour()
	{
		(CGameState state, CWiki wiki, long start) = Front();
		var r = new CWikiRecord(state, wiki.Words);
		var spans = r.WarSpans(1);
		int SideAt(string tag, long hour) => spans.TryGetValue(tag, out var m) ? m.Side : 0;
		// Germany's side held seven of the provinces fought over from the third day until the tenth, and holds one now.
		var mark = CWikiWarShape.HighWater(r, 1, new HashSet<int>(Enumerable.Range(1, 7)), start, state.TotalHours, SideAt);
		Assert.Equal((1, 7L, new CDate(1939, 9, 3), new CDate(1939, 9, 10), 1), mark);
		// A fall of fewer than five provinces is no turning: of the first four alone, Germany's side gave back three.
		Assert.Null(CWikiWarShape.HighWater(r, 1, new HashSet<int> { 1, 2, 3, 4 }, start, state.TotalHours, SideAt));
	}

	[Fact]
	public void A_wars_calendar_counts_the_engagements_under_way_each_day_and_links_its_days()
	{
		(CGameState state, CWiki wiki, _) = Front();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		CWikiChart calendar = page.Statistics.Single(s => s.Heading == "The war day by day").Blocks[0].Chart!;
		Assert.Equal(EWikiChartStyle.Calendar, calendar.Style);
		Assert.Equal(new CDate(1939, 9, 1).DayNumber, calendar.Points[0].Day);
		Assert.Equal(new long[] { 1, 0, 1, 0, 1, 0 }, calendar.Points.Take(6).Select(p => p.Values[0]));
		Assert.Contains("Engagements on land under way: 1", calendar.Tips[0]);
		Assert.Contains("Provinces that passed between the sides: 4", calendar.Tips[1]);
	}

	[Fact]
	public void A_days_page_tells_what_the_record_kept_of_it_and_names_its_neighbours()
	{
		(CGameState state, CWiki wiki, _) = Front();
		Assert.Null(CWikiDayPage.DayOf("1939-06-31"));
		Assert.Null(CWikiDayPage.DayOf("1939-6"));
		Assert.Equal(new CDate(1939, 9, 2).DayNumber, CWikiDayPage.DayOf("1939-09-02"));
		Assert.Null(wiki.Page(state, CWikiDayPage.AddressOf(new CDate(1939, 8, 31).DayNumber)));

		CWikiPage page = wiki.Page(state, CWikiAddress.Parse("wiki://day/1939-09-02")!.Value)!;
		Assert.Equal("2 September 1939", page.Title);
		string lead = string.Concat(page.Lead.Select(x => x.Text));
		Assert.StartsWith("2 September 1939 was the second day of the playthrough.", lead);
		Assert.Contains("four provinces change hands", lead);
		var hands = page.Sections.Single(s => s.Heading == "Changes of hands");
		CWikiTable table = hands.Blocks.First(b => b.Table is not null).Table!;
		Assert.Single(table.Rows);
		Assert.Equal("4", string.Concat(table.Rows[0].Cells[2].Select(x => x.Text)));
		// Its neighbours and its year under the title.
		Assert.Contains(page.Hatnotes[0], x => x.Link is { } link && link.ToString() == "wiki://day/1939-09-01");
		Assert.Contains(page.Hatnotes[0], x => x.Link is { } link && link.ToString() == "wiki://year/1939");

		CWikiPage first = wiki.Page(state, CWikiAddress.Parse("wiki://day/1939-09-01")!.Value)!;
		Assert.Contains("was the first day of the playthrough", string.Concat(first.Lead.Select(x => x.Text)));
		Assert.Contains(first.Sections, s => s.Heading == "Battles");
	}
}
