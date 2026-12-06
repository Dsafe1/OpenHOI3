using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// What the Wiki makes of the record's replacements and brigades' ends (<c>docs/mechanics/wiki.md</c>, sections 4 and
/// 5b): a country's losses against what was put back, its crossover month, and a brigade's end in its unit's table - and
/// "not recorded" where a record was begun before either was kept, never a guess.
/// </summary>
public class WikiReplacementsTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"infantry_brigade" => "Infantry",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static long Day(int day) => (long)new CDate(1940, 1, 1).DayNumber * CGameState.HoursPerDay + day * CGameState.HoursPerDay;

	/// <summary>The hour a month of 1940 turns into the next: the month's rows are written then (0 January).</summary>
	private static long TurnOf(int month) => CWikiRecord.MonthStart(1940 * 12 + month + 1);

	private static CGameState State()
	{
		var state = new CGameState(new CDate(1940, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		return state;
	}

	private static void Row(CGameState state, string table, long hour, params int[] figures) => state.Playthrough.TableNamed(table)!.Add(hour, figures);

	private static int Of(CGameState state, string text) => state.Playthrough.Texts.Of(text);

	private static void Division(CGameState state, int id, params int[] brigades)
	{
		int ger = Of(state, "GER");
		Row(state, "unit_created", Day(0), id, ger, (int)EUnitKind.Division, 1, Of(state, "infantry_brigade"), Of(state, $"{id}. Division"), 0);
		foreach (int brigade in brigades)
		{
			Row(state, "brigade_created", Day(0), brigade, id, ger, Of(state, "infantry_brigade"), Of(state, $"Regiment {brigade}"));
		}
	}

	private static CWikiTable Brigades(CGameState state, int unit)
	{
		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Unit, unit.ToString()))!;
		return page.Sections.Single(s => s.Heading == "Brigades").Blocks.First(b => b.Table is not null).Table!;
	}

	private static Dictionary<string, string> Left(CWikiTable table) => table.Rows.ToDictionary(r => Says(r.Cells[0]), r => Says(r.Cells[3]));

	[Fact]
	public void A_brigades_end_is_its_row_of_brigade_removed_with_why_and_one_still_in_its_unit_has_none()
	{
		CGameState state = State();
		Division(state, 3, 30, 31);
		Division(state, 4, 40, 41);
		// A brigade made in each later, so that each has its table.
		Row(state, "brigade_created", Day(10), 32, 3, Of(state, "GER"), Of(state, "infantry_brigade"), Of(state, "Regiment 32"));
		Row(state, "brigade_created", Day(10), 42, 4, Of(state, "GER"), Of(state, "infantry_brigade"), Of(state, "Regiment 42"));
		Row(state, "country_reinforced", TurnOf(0), Of(state, "GER"), (int)EUnitKind.Division, 0, 0, 0);
		// One taken out of 3 to be rebuilt; 4 shattered with its three brigades.
		Row(state, "brigade_removed", Day(50), 31, 3, (int)EUnitRemoval.Upgraded);
		foreach (int brigade in new[] { 40, 41, 42 })
		{
			Row(state, "brigade_removed", Day(60), brigade, 4, (int)EUnitRemoval.Shattered);
		}
		Row(state, "unit_removed", Day(60), 4, Of(state, "GER"), 1, (int)EUnitRemoval.Shattered, 0);
		var unit = new CUnit(EUnitKind.Division, Ger) { Id = 3, Location = 1 };
		unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = 30, Unit = unit });
		unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = 32, Unit = unit });
		state.Country(Ger)!.Units.Add(unit);
		state.SetClock(Day(100));

		Dictionary<string, string> left = Left(Brigades(state, 3));
		Assert.Equal("–", left["Regiment 30"]);
		Assert.Equal("Taken out to be rebuilt as another type, 20 Feb 1940", left["Regiment 31"]);
		Assert.Equal("–", left["Regiment 32"]);
		Assert.All(Left(Brigades(state, 4)).Values, cell => Assert.Equal("Shattered, 2 Mar 1940", cell));
	}

	[Fact]
	public void A_record_begun_before_brigades_ends_were_kept_says_not_recorded_where_it_cannot_tell()
	{
		CGameState state = State();
		Division(state, 3, 30, 31);
		Division(state, 4, 40);
		Row(state, "brigade_created", Day(10), 32, 3, Of(state, "GER"), Of(state, "infantry_brigade"), Of(state, "Regiment 32"));
		Row(state, "brigade_created", Day(10), 42, 4, Of(state, "GER"), Of(state, "infantry_brigade"), Of(state, "Regiment 42"));
		Row(state, "unit_removed", Day(60), 4, Of(state, "GER"), 1, (int)EUnitRemoval.Shattered, 0);
		// In the game now: 3 with 30 and 32; 31 gone untold.
		var unit = new CUnit(EUnitKind.Division, Ger) { Id = 3, Location = 1 };
		unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = 30, Unit = unit });
		unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = 32, Unit = unit });
		state.Country(Ger)!.Units.Add(unit);
		state.SetClock(Day(100));

		Dictionary<string, string> left = Left(Brigades(state, 3));
		Assert.Equal("–", left["Regiment 30"]);
		Assert.Equal("Not recorded", left["Regiment 31"]);
		Assert.All(Left(Brigades(state, 4)).Values, cell => Assert.Equal("Not recorded", cell));
	}

	/// <summary>
	/// Germany's divisions, January to June 1940: losing 10, 10, 30, 30, 30 and 30 points, put back 15, 12, 10, 5, 0 and
	/// 2 - reinforcement and new units - and an air row that is no division's.
	/// </summary>
	private static CGameState Months()
	{
		CGameState state = State();
		Division(state, 3, 30);
		int ger = Of(state, "GER");
		int[] lost = { 10, 10, 30, 30, 30, 30 };
		(int Reinforced, int Delivered)[] back = { (10, 5), (12, 0), (10, 0), (5, 0), (0, 0), (0, 2) };
		for (int month = 0; month < 6; month++)
		{
			Row(state, "losses", TurnOf(month), 3, ger, (int)ELossCause.Combat, lost[month] * 1000);
			Row(state, "country_reinforced", TurnOf(month), ger, (int)EUnitKind.Division, back[month].Reinforced * 1000, 999, back[month].Delivered * 1000);
			Row(state, "country_reinforced", TurnOf(month), ger, (int)EUnitKind.Air, 90_000, 1, 0);
		}
		state.SetClock(TurnOf(5) + 100);
		return state;
	}

	[Fact]
	public void The_crossover_is_the_first_month_of_the_last_run_of_losses_outrunning_what_was_put_back()
	{
		CGameState state = Months();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		List<CWikiCrossover.CMonth> months = CWikiCrossover.Months(r, "GER");
		Assert.Equal(new long[] { 1_000, 1_000, 3_000, 3_000, 3_000, 3_000 }, months.Select(m => m.Lost));
		Assert.Equal(new long[] { 1_500, 1_200, 1_000, 500, 0, 200 }, months.Select(m => m.Replaced));
		Assert.Equal(2, CWikiCrossover.Crossover(months));

		CWikiSection section = CWikiCrossover.Section(r, "GER")!;
		CWikiChart chart = section.Blocks.Single().Chart!;
		Assert.Equal(6, chart.Points.Count);
		Assert.Equal("January 1940 / Lost: 1,000 / Replaced: 1,500 (1,000 by reinforcement, 500 in new units)", chart.Tips[0]);
		CWikiChartMark mark = chart.Marks.Single();
		Assert.Equal(new CDate(1940, 3, 1).DayNumber, mark.Day);
		Assert.Equal("March 1940", mark.Label);
		Assert.Equal(new CDate(1940, 6, 1).DayNumber, chart.Spans.Single().To);
	}

	[Fact]
	public void No_crossover_is_marked_for_a_run_shorter_than_three_months_or_one_from_the_first_month()
	{
		var shortRun = new List<CWikiCrossover.CMonth> { new(0, 1, 5, 0), new(1, 9, 5, 0), new(2, 9, 5, 0) };
		Assert.Equal(-1, CWikiCrossover.Crossover(shortRun));
		var always = new List<CWikiCrossover.CMonth> { new(0, 9, 5, 0), new(1, 9, 5, 0), new(2, 9, 5, 0), new(3, 9, 5, 0) };
		Assert.Equal(-1, CWikiCrossover.Crossover(always));
		var ties = new List<CWikiCrossover.CMonth> { new(0, 5, 5, 0), new(1, 9, 5, 0), new(2, 9, 5, 0), new(3, 9, 5, 0) };
		Assert.Equal(1, CWikiCrossover.Crossover(ties));
	}

	[Fact]
	public void A_record_with_no_replacements_says_they_are_not_recorded_and_draws_nothing()
	{
		CGameState state = State();
		Division(state, 3, 30);
		Row(state, "losses", TurnOf(0), 3, Of(state, "GER"), (int)ELossCause.Combat, 10_000);
		Row(state, "losses", TurnOf(1), 3, Of(state, "GER"), (int)ELossCause.Combat, 10_000);
		state.SetClock(TurnOf(2));
		CWikiSection section = CWikiCrossover.Section(new CWikiRecord(state, new CWikiWords(Localise)), "GER")!;
		Assert.Null(section.Blocks.Single().Chart);
		Assert.Equal("Its replacements are not recorded: this game's record was begun before it kept them.", Says(section.Blocks.Single().Paragraph!));
	}

	[Fact]
	public void Months_before_replacements_were_kept_are_left_off_the_chart_and_said_so()
	{
		// Losses from December 1939, written on 1 January 1940, a month before the first of replacements.
		CGameState earlier = State();
		Division(earlier, 3, 30);
		Row(earlier, "losses", CWikiRecord.MonthStart(1940 * 12), 3, Of(earlier, "GER"), (int)ELossCause.Combat, 1_000);
		for (int month = 0; month < 6; month++)
		{
			Row(earlier, "losses", TurnOf(month), 3, Of(earlier, "GER"), (int)ELossCause.Combat, 30_000);
			Row(earlier, "country_reinforced", TurnOf(month), Of(earlier, "GER"), (int)EUnitKind.Division, 1_000, 0, 0);
		}
		earlier.SetClock(TurnOf(5) + 1);
		CWikiSection section = CWikiCrossover.Section(new CWikiRecord(earlier, new CWikiWords(Localise)), "GER")!;
		Assert.Equal(6, section.Blocks.Single().Chart!.Points.Count);
		Assert.Contains("Replacements are recorded from January 1940 on; the months before are not drawn.", section.Blocks.Single().Note);
	}

	[Fact]
	public void A_country_gone_mid_record_has_its_months_end_with_its_life_not_the_records()
	{
		// Germany's rows stop after March as it holds no more land; Italy's go on to June, so the record's months do.
		CGameState state = State();
		Division(state, 3, 30);
		int ger = Of(state, "GER"), ita = Of(state, "ITA");
		for (int month = 0; month < 6; month++)
		{
			if (month < 3)
			{
				Row(state, "losses", TurnOf(month), 3, ger, (int)ELossCause.Combat, 10_000);
				Row(state, "country_reinforced", TurnOf(month), ger, (int)EUnitKind.Division, 5_000, 0, 0);
			}
			Row(state, "country_reinforced", TurnOf(month), ita, (int)EUnitKind.Division, 0, 0, 0);
		}
		state.SetClock(TurnOf(5) + 100);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(new[] { 1940 * 12, 1940 * 12 + 1, 1940 * 12 + 2 }, CWikiCrossover.Months(r, "GER").Select(m => m.Month));

		// Annexed in February, an older record's noughts written after it are not its months.
		CGameState annexed = State();
		Division(annexed, 3, 30);
		ger = Of(annexed, "GER");
		ita = Of(annexed, "ITA");
		annexed.Province(1).Owner = new CCountryTag("ITA");
		for (int month = 0; month < 6; month++)
		{
			Row(annexed, "losses", TurnOf(month), 3, ger, (int)ELossCause.Combat, month < 2 ? 10_000 : 0);
			Row(annexed, "country_reinforced", TurnOf(month), ger, (int)EUnitKind.Division, month < 2 ? 5_000 : 0, 0, 0);
		}
		Row(annexed, "annexed", Day(40), ger, ita);
		annexed.SetClock(TurnOf(5) + 100);
		r = new CWikiRecord(annexed, new CWikiWords(Localise));
		Assert.Equal(new[] { 1940 * 12, 1940 * 12 + 1 }, CWikiCrossover.Months(r, "GER").Select(m => m.Month));
	}

	[Fact]
	public void The_country_page_carries_the_chart_in_its_statistics()
	{
		CGameState state = Months();
		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		Assert.Contains(page.Statistics, s => s.Heading == "Losses and replacements" && s.Blocks.Any(b => b.Chart is { Marks.Count: 1 }));
	}
}
