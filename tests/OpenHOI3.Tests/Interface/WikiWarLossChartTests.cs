using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A war's casualties by month, in its statistics (<c>docs/mechanics/wiki.md</c>, section 4, the war page): a line a side,
/// a point a month, each the men the side lost in the war's land engagements begun that month - its months adding up to
/// the page's totals to the man, though each month's strength rounded alone would not - and no chart for a war with no
/// battle or one over before the record began.
/// </summary>
public class WikiWarLossChartTests
{
	private static readonly CCountryTag Ger = new("GER"), Pol = new("POL"), Eng = new("ENG"), Swe = new("SWE"), Spa = new("SPA");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"ENG" => "United Kingdom",
		"SWE" => "Sweden",
		"SPA" => "Spanish State",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"ENG_ADJ" => "British",
		"SWE_ADJ" => "Swedish",
		"SPA_ADJ" => "Spanish",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	/// <summary>An hour of 1939, a day from 1 September.</summary>
	private static long Day(int day) => ((long)new CDate(1939, 9, 1).DayNumber + day) * CGameState.HoursPerDay;

	/// <summary>
	/// War 1, Germany against Poland and the United Kingdom from 1 September 1939; war 2 the Spanish State's, over before the
	/// record began; war 3 Germany's against Sweden, begun with the record and never fought. Three land battles of war 1,
	/// each a strength lost not a whole hundred men: at Krakow on 6 September Germany loses 10,005 thousandths of a point
	/// and Poland 3,003; at Lodz on 6 October Germany 10,007 and the United Kingdom 4,009; at Warsaw on 10 November Germany
	/// 1,234 and Poland 2,000. Read on <paramref name="read"/>, a day from 1 September.
	/// </summary>
	private static CGameState Game(int read)
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		string[] names = { "Berlin", "Krakow", "Lodz", "Warsaw", "London", "Stockholm", "Madrid" };
		CCountryTag[] holders = { Ger, Pol, Pol, Pol, Eng, Swe, Spa };
		for (int i = 0; i < names.Length; i++)
		{
			provinces.Add(new CProvince(i + 1, names[i], isSea: false) { Owner = holders[i], Controller = holders[i] });
		}
		var state = new CGameState(new CDate(1939, 9, 1), provinces, new[]
		{
			new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
			new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 4 },
			new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "", Capital = 5 },
			new CCountry { Tag = Swe, Name = "Sweden", DefinitionFile = "", Capital = 6 },
			new CCountry { Tag = Spa, Name = "Spanish State", DefinitionFile = "", Capital = 7 },
		});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var one = new CWar("War of German Aggression");
		one.Attackers.Add(Ger);
		one.Defenders.AddRange(new[] { Pol, Eng });
		// Its attackers gone before the record began: the record finds it over.
		var spain = new CWar("War of Spanish Aggression");
		spain.Defenders.Add(Spa);
		var sweden = new CWar("War of Swedish Aggression");
		sweden.Attackers.Add(Ger);
		sweden.Defenders.Add(Swe);
		state.Wars.AddRange(new[] { one, spain, sweden });
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), pol = Of("POL"), eng = Of("ENG");
		Row("unit_created", Day(0), 100, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("1. Infanterie-Division"), 0);
		Row("unit_created", Day(0), 200, pol, (int)EUnitKind.Division, 4, Of("infantry_brigade"), Of("1 Dywizja Piechoty"), 0);
		Row("unit_created", Day(0), 300, eng, (int)EUnitKind.Division, 5, Of("infantry_brigade"), Of("1st Infantry Division"), 0);
		Row("war_started", Day(0), 1, ger, pol);
		Row("war_side", Day(0), 1, ger, 1, 1, 0, 0);
		Row("war_side", Day(0), 1, pol, 0, 1, 0, 0);
		Row("war_side", Day(0), 1, eng, 0, 1, 0, 0);
		Row("war_started", Day(0), 3, ger, Of("SWE"));
		Row("war_side", Day(0), 3, ger, 1, 1, 0, 0);
		Row("war_side", Day(0), 3, Of("SWE"), 0, 1, 0, 0);
		void Battle(int number, int day, int province, int defender, int defenderUnit, int germanLost, int defenderLost)
		{
			// The record holds nothing after the hour it is read.
			if (day + 1 > read)
			{
				return;
			}
			Row("battle_started", Day(day), number, (int)ECombatKind.Land, province, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 0, 0);
			Row("battle_country", Day(day + 1), number, ger, 1);
			Row("battle_country", Day(day + 1), number, defender, 2);
			Row("battle_unit", Day(day + 1), number, 100, ger, 1, 0, 0, 0, 0, 0, germanLost);
			Row("battle_unit", Day(day + 1), number, defenderUnit, defender, 2, 0, 0, 0, 0, 0, defenderLost);
			Row("battle_ended", Day(day + 1), number, (int)ECombatKind.Land, province, 0, 0, 1, 0, 0, 1, 0, 0, 0);
		}
		Battle(1, 5, 2, pol, 200, 10_005, 3_003);
		Battle(2, 35, 3, eng, 300, 10_007, 4_009);
		Battle(3, 70, 4, pol, 200, 1_234, 2_000);
		state.SetClock(Day(read));
		return state;
	}

	private static CWikiPage Page(CGameState state, int war) => new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.War, war.ToString()))!;

	private static CWikiChart? Chart(CWikiPage page) =>
		page.Statistics.SingleOrDefault(s => s.Heading == "Casualties by month")?.Blocks.Single(b => b.Chart is not null).Chart;

	private static CWikiChart? ToDate(CWikiPage page) =>
		page.Statistics.SingleOrDefault(s => s.Heading == "Casualties to date")?.Blocks.Single(b => b.Chart is not null).Chart;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>The infobox's casualties of each side, "2,124 men": men alone, under "Casualties".</summary>
	private static (string Left, string Right) Casualties(CWikiPage page)
	{
		CWikiInfoRow row = page.Infobox[page.Infobox.FindIndex(row => row.Label == "Casualties") + 1];
		return (Says(row.Left!), Says(row.Right!));
	}

	[Fact]
	public void Each_side_s_casualties_to_date_end_on_its_total_on_the_page()
	{
		CGameState state = Game(80);
		CWikiPage page = Page(state, 1);
		CWikiChart byMonth = Chart(page)!, toDate = ToDate(page)!;

		// Right after the chart by month, with its lines and its months.
		int at = page.Statistics.FindIndex(s => s.Heading == "Casualties by month");
		Assert.Equal("Casualties to date", page.Statistics[at + 1].Heading);
		Assert.Equal("Men lost to date", toDate.Unit);
		Assert.Equal(byMonth.Lines, toDate.Lines.Take(2));
		// And both sides together, the two totals added.
		Assert.Equal(("Both sides", 2), toDate.Lines[2]);
		Assert.Equal(new long[] { 1_300, 2_702, 3_025 }, toDate.Points.Select(p => p.Values[2]));
		Assert.Equal(byMonth.Points.Select(p => p.Day), toDate.Points.Select(p => p.Day));
		// Each point the running total made men once: Germany 10,005, 20,012 and 21,246 thousandths so far, Poland's side
		// 3,003, 7,012 and 9,012 - each month's men added up as they go.
		Assert.Equal(new long[] { 1_000, 2_001, 2_124 }, toDate.Points.Select(p => p.Values[0]));
		Assert.Equal(new long[] { 300, 701, 901 }, toDate.Points.Select(p => p.Values[1]));
		for (int side = 0; side < 2; side++)
		{
			long sum = 0;
			for (int i = 0; i < toDate.Points.Count; i++)
			{
				sum += byMonth.Points[i].Values[side];
				Assert.Equal(sum, toDate.Points[i].Values[side]);
			}
		}

		// The last point the page's total, as the infobox gives it and the casualties table counts it.
		Assert.Equal(("2,124 men", "901 men"), Casualties(page));
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var bySide = r.WarLossesBySide(1);
		Assert.Equal(CWikiLosses.Sum(new[] { bySide[("GER", 1)] }).Men, toDate.Points[^1].Values[0]);
		Assert.Equal(CWikiLosses.Sum(new[] { bySide[("POL", 2)], bySide[("ENG", 2)] }).Men, toDate.Points[^1].Values[1]);

		Assert.Equal("October 1939\nGermany: 2,001 by the month's end (1,001 in the month)\nPoland and allies: 701 by the month's end (401 in the month)\nBoth sides: 2,702 by the month's end (1,402 in the month)", toDate.Tips[1]);
		Assert.True(toDate.Labelled);
		Assert.NotNull(page.Statistics[at + 1].Blocks.Single(b => b.Chart is not null).Hint);
	}

	[Fact]
	public void Casualties_to_date_have_the_months_of_the_chart_by_month_and_none_where_it_has_none()
	{
		// Going on, read on 20 December: December's point the November total, nothing lost in it yet.
		CWikiPage page = Page(Game(110), 1);
		Assert.Equal(Chart(page)!.Points.Select(p => p.Day), ToDate(page)!.Points.Select(p => p.Day));
		Assert.Equal(new long[] { 2_124, 901, 3_025 }, ToDate(page)!.Points[^1].Values);
		// Read on 3 December: November the last month of both.
		page = Page(Game(93), 1);
		Assert.Equal(new CDate(1939, 11, 1), CDate.FromDayNumber(ToDate(page)!.Points[^1].Day));
		Assert.Equal(Chart(page)!.Points.Select(p => p.Day), ToDate(page)!.Points.Select(p => p.Day));

		// No battle, over before the record began, fought in one month: neither chart.
		Assert.Null(ToDate(Page(Game(80), 3)));
		Assert.Null(ToDate(Page(Game(80), 2)));
		Assert.Null(ToDate(Page(Game(19), 1)));
		var r = new CWikiRecord(Game(80), new CWikiWords(Localise));
		Assert.Null(CWikiWarLossChart.ToDate(r, 3, CWikiBelligerents.Of(r, 3), Day(0), r.Now));
		Assert.Empty(CWikiWarLossChart.Sections(r, 3, CWikiBelligerents.Of(r, 3), Day(0), r.Now));
	}

	[Fact]
	public void Casualties_to_date_label_each_line_s_last_point_once()
	{
		// Read on 20 December: each line's highest reached in November and held to December - labelled once, at the end.
		CWikiPage page = Page(Game(110), 1);
		CWikiChartDrawing d = CWikiChartLayout.Lay(ToDate(page)!, CWikiChartLayout.PageWidth, new CWikiWords(Localise));
		var figures = d.Shapes.Where(s => s.Kind == EWikiShapeKind.Text && s.Ink == EWikiInk.Side).Select(s => (s.Text ?? "", s.Colour)).ToList();
		Assert.Equal(new[] { ("2,124", 0), ("901", 1), ("3,025", 2) }, figures.OrderBy(f => f.Colour));
		Assert.Equal(("2,124 men", "901 men"), Casualties(page));
		var dots = d.Shapes.Where(s => s.Kind == EWikiShapeKind.Polygon && s.Ink == EWikiInk.Side).ToList();
		Assert.Equal(3, dots.Count);
		// All at the last point's day, the right of the plot.
		double Centre(CWikiShape s) => Enumerable.Range(0, s.Points.Length / 2).Average(k => s.Points[2 * k]);
		Assert.Equal(Centre(dots[0]), Centre(dots[1]), 6);
		Assert.True(Centre(dots[0]) > CWikiChartLayout.PageWidth / 2.0);
	}

	[Fact]
	public void Each_side_s_months_add_up_to_its_total_on_the_page()
	{
		CGameState state = Game(80);
		CWikiPage page = Page(state, 1);
		CWikiChart chart = Chart(page)!;

		Assert.Equal(new[] { "Germany", "Poland and allies" }, chart.Lines.Select(l => l.Label));
		Assert.Equal(new[] { new CDate(1939, 9, 1), new CDate(1939, 10, 1), new CDate(1939, 11, 1) }, chart.Points.Select(p => CDate.FromDayNumber(p.Day)));
		// Germany: 10,005, 20,012 and 21,246 thousandths so far - 1,000, 2,001 and 2,124 men - so 1,000, 1,001 and 123 a month,
		// where each month rounded alone would make 1,000, 1,000 and 123, a man short of the total.
		Assert.Equal(new long[] { 1_000, 1_001, 123 }, chart.Points.Select(p => p.Values[0]));
		// Poland's side, Poland's and the United Kingdom's: 3,003, 7,012 and 9,012 so far - 300, 701 and 901 men.
		Assert.Equal(new long[] { 300, 401, 200 }, chart.Points.Select(p => p.Values[1]));

		// The page's own totals, as the infobox and the casualties table give them - men alone, under "Casualties".
		Assert.Equal("2,124 men", Says(page.Infobox[page.Infobox.FindIndex(row => row.Label == "Casualties") + 1].Left!));
		Assert.Equal("901 men", Says(page.Infobox[page.Infobox.FindIndex(row => row.Label == "Casualties") + 1].Right!));
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var bySide = r.WarLossesBySide(1);
		Assert.Equal(CWikiLosses.Sum(new[] { bySide[("GER", 1)] }).Men, chart.Points.Sum(p => p.Values[0]));
		Assert.Equal(CWikiLosses.Sum(new[] { bySide[("POL", 2)], bySide[("ENG", 2)] }).Men, chart.Points.Sum(p => p.Values[1]));
		// The months of the record by side and month hold the same exact strength as the totals.
		Assert.Equal(21_246, r.WarLossesByMonth(1).Where(p => p.Key.Side == 1).Sum(p => p.Value.LandStrength));
		Assert.Equal(2, r.WarLossesByMonth(1).Count(p => p.Key.Tag == "POL"));

		// On hover, the month and each side's figure with its running total.
		Assert.Equal("October 1939\nGermany: 1,001 (2,001 in all by the month's end)\nPoland and allies: 401 (701 in all by the month's end)", chart.Tips[1]);
		Assert.True(chart.Labelled);
	}

	[Fact]
	public void A_war_going_on_runs_to_the_month_the_record_is_read_in()
	{
		// Read on 20 December: December a month of its own, nothing lost in it yet.
		CWikiChart chart = Chart(Page(Game(110), 1))!;
		Assert.Equal(4, chart.Points.Count);
		Assert.Equal(new CDate(1939, 12, 1), CDate.FromDayNumber(chart.Points[^1].Day));
		Assert.Equal(new long[] { 0, 0 }, chart.Points[^1].Values);

		// Read on 3 December, days into the month: not a nought for it.
		chart = Chart(Page(Game(93), 1))!;
		Assert.Equal(new CDate(1939, 11, 1), CDate.FromDayNumber(chart.Points[^1].Day));
	}

	[Fact]
	public void A_war_with_no_battle_has_no_chart()
	{
		CWikiPage page = Page(Game(80), 3);
		Assert.Null(Chart(page));
		var r = new CWikiRecord(Game(80), new CWikiWords(Localise));
		Assert.Null(CWikiWarLossChart.Chart(r, 3, CWikiBelligerents.Of(r, 3), Day(0), r.Now));
	}

	[Fact]
	public void A_war_over_before_the_record_began_has_no_chart()
	{
		CWikiPage page = Page(Game(80), 2);
		Assert.Equal("Ended before the record began", Says(page.Infobox.Single(row => row.Label == "Date").Value!));
		Assert.Empty(page.Statistics);
	}

	[Fact]
	public void A_war_fought_in_one_month_has_no_chart()
	{
		// Read on 20 September: one month, one point - nothing to draw a line through.
		Assert.Null(Chart(Page(Game(19), 1)));
	}

	[Fact]
	public void A_labelled_chart_marks_each_line_s_highest_and_last_point_with_its_figure()
	{
		CWikiChart chart = Chart(Page(Game(80), 1))!;
		CWikiChartDrawing d = CWikiChartLayout.Lay(chart, CWikiChartLayout.PageWidth, new CWikiWords(Localise));
		var figures = d.Shapes.Where(s => s.Kind == EWikiShapeKind.Text && s.Ink == EWikiInk.Side).Select(s => (s.Text ?? "", s.Colour)).ToList();
		// Germany's highest, 1,001 in October; Poland's side's highest, 401, and its last, 200. Germany's last, 123, is a few
		// units under Poland's side's 200 in the same month, its figure over the 200's and under it off the plot: it is left
		// to the hover, not drawn over the other's.
		Assert.Equal(new[] { ("1,001", 0), ("200", 1), ("401", 1) }, figures.OrderBy(x => x.Item1));
		// A dot at each of the four.
		Assert.Equal(4, d.Shapes.Count(s => s.Kind == EWikiShapeKind.Polygon && s.Ink == EWikiInk.Side));
	}
}
