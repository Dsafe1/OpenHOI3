using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Paper;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A country's weekly paper (<c>docs/mechanics/wiki.md</c>, section 4.2): its issues and their days, its masthead, and the
/// slant of selection - a German paper prints the German victory at Mlawa with the Polish losses alone, the Polish paper
/// leaves it out, and a Swedish one, at war with nobody, prints it with both sides' figures - each issue worded the same
/// every time it is made.
/// </summary>
public class WikiPaperTests
{
	private static readonly CCountryTag Ger = new("GER"), Pol = new("POL"), Swe = new("SWE");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"SWE" => "Sweden",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"SWE_ADJ" => "Swedish",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	/// <summary>
	/// Germany at war with Poland, Sweden with nobody; a German division's attack on a Polish one at Mlawa on 1 September
	/// 1939, won, the German losing 400 men and the Pole 900; then the clock a week on, to the end of the battle's lull, so
	/// that it is over on 8 September and news in the issue of 10 September.
	/// </summary>
	private static CGameState Mlawa()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger }, new CProvince(3, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(4, "Stockholm", isSea: false) { Owner = Swe, Controller = Swe },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 3 },
				new CCountry { Tag = Swe, Name = "Sweden", DefinitionFile = "", Capital = 4 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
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
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(german);
		battle.Defender.Add(polish);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, german.SubUnits[0], 4_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, polish.SubUnits[0], 9_000, ELossCause.Combat, battle);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		// Past the battle's lull, in which another engagement there would still be the same battle: it is over.
		state.SetClock(state.TotalHours + CWikiRecord.SameBattleHours);
		return state;
	}

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Text(CWikiPage page) => string.Join("\n", page.Sections.SelectMany(s => s.Blocks)
		.Select(b => b.Headline is { } h ? "== " + Says(h.Runs) : Says(b.Paragraph ?? b.List?.Items.SelectMany(i => i) ?? new List<CWikiRun>())));

	private static CWikiPage Paper(CGameState state, string tag) =>
		new CWiki(Localise).Page(state, CWikiAddress.Parse($"wiki://paper/{tag}/1939-09-02")!.Value)!;

	/// <summary>
	/// The issue of 10 September, the week the battle at Mlawa became over - the clock moved to its day first where it is
	/// short of it, as an issue is printed on its day.
	/// </summary>
	private static CWikiPage News(CGameState state, string tag)
	{
		long printed = (long)new CDate(1939, 9, 10).DayNumber * CGameState.HoursPerDay;
		if (state.TotalHours < printed)
		{
			state.SetClock(printed);
		}
		return new CWiki(Localise).Page(state, CWikiAddress.Parse($"wiki://paper/{tag}/1939-09-10")!.Value)!;
	}

	[Fact]
	public void Issues_fall_every_seventh_day_from_4_January_1936_and_any_day_opens_the_one_that_covers_it()
	{
		int anchor = new CDate(1936, 1, 4).DayNumber;
		Assert.Equal(anchor, CWikiPaperIssue.Covering(anchor));
		Assert.Equal(anchor, CWikiPaperIssue.Covering(new CDate(1936, 1, 1).DayNumber));
		Assert.Equal(anchor + 7, CWikiPaperIssue.Covering(anchor + 1));
		// Before the anchor too: the calendar of issues runs both ways.
		Assert.Equal(anchor - 7, CWikiPaperIssue.Covering(anchor - 10));
		var issue = new CWikiPaperIssue("GER", CWikiPaperIssue.Covering(new CDate(1939, 9, 1).DayNumber));
		Assert.Equal(new CDate(1939, 9, 3), issue.Date);
		Assert.Equal("wiki://paper/GER/1939-09-03", issue.Address.ToString());
		Assert.Equal(new CDate(1939, 8, 28).DayNumber * 24L, issue.From);
		Assert.True(CWikiPaperIssue.TryRead("1939.9.2", out CDate read) && read == new CDate(1939, 9, 2));
		// The game's calendar has no leap day.
		Assert.False(CWikiPaperIssue.TryRead("1940-02-29", out _));
		Assert.False(CWikiPaperIssue.TryRead("Monday", out _));
	}

	[Fact]
	public void The_masthead_is_named_after_the_capital_and_the_country_page_links_the_latest_issue()
	{
		CGameState state = Mlawa();
		CWikiPage paper = Paper(state, "GER");
		Assert.Equal("The Berlin Chronicle", paper.Title);
		// The first issue covers its week from the record's first day, not before it.
		Assert.Equal("Germany · No. 1 · 1–3 September 1939", Says(paper.From.TakeWhile(r => r.Text != "\n")));
		CWikiPage country = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		CWikiInfoRow row = country.Infobox.Single(x => x.Label == "Newspaper");
		Assert.Equal("The Berlin Chronicle", Says(row.Value!));
		Assert.Equal("wiki://paper/GER/1939-09-03", row.Value![0].Link.ToString());
		// The tag alone opens the latest issue; a day after it the same, the record having nothing later.
		Assert.Equal(paper.Title, new CWiki(Localise).Page(state, CWikiAddress.Parse("wiki://paper/GER")!.Value)!.Title);
		Assert.Null(new CWiki(Localise).Page(state, CWikiAddress.Parse("wiki://paper/XXX")!.Value));
	}

	[Fact]
	public void The_winners_paper_prints_the_victory_with_the_enemys_losses_alone()
	{
		string text = Text(News(Mlawa(), "GER"));
		Assert.Contains("== ", text);
		Assert.Contains("Mlawa", text.Split('\n').First(l => l.StartsWith("== ", StringComparison.Ordinal)));
		Assert.Contains("900 men", text);
		// Its own losses are left out, never made smaller.
		Assert.DoesNotContain("400 men", text);
		Assert.Contains("MLAWA, 1 September — ", text);
	}

	[Fact]
	public void The_losers_paper_leaves_the_battle_out_and_a_neutral_paper_prints_both_sides()
	{
		CGameState state = Mlawa();
		string polish = Text(News(state, "POL"));
		Assert.DoesNotContain("Mlawa", polish);
		Assert.DoesNotContain("== ", polish);

		string swedish = Text(News(state, "SWE"));
		Assert.Contains("400 men", swedish);
		Assert.Contains("900 men", swedish);
		Assert.Contains("at war with no one", swedish);
	}

	[Fact]
	public void A_battle_in_its_lull_counts_its_days_to_today_and_is_over_once_the_lull_passes_though_no_row_is_written()
	{
		CGameState state = Mlawa();
		long over = state.TotalHours;
		// Five days into its week's lull: still being fought, its days to today as its open dates give them.
		state.SetClock(over - 2 * CGameState.HoursPerDay);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		int battle = r.AllBattles().Single();
		Assert.False(r.BattleOver(battle));
		Assert.Equal(over, r.BattleOverAt(battle));
		Assert.EndsWith("– present", r.BattleDates(battle));
		Assert.Equal(6, r.BattleDays(battle));
		Assert.Contains(r.Book.CountryBouts("GER"), b => !b.Over);
		// The same record read when the lull has passed, no row written since: over, its days to its end.
		state.SetClock(over);
		Assert.True(r.BattleOver(battle));
		Assert.Equal(1, r.BattleDays(battle));
		Assert.DoesNotContain(r.Book.CountryBouts("GER"), b => !b.Over);
	}

	[Fact]
	public void A_battle_is_told_in_the_issue_of_the_week_it_became_over_and_a_back_issue_never_changes()
	{
		CGameState state = Mlawa();
		// Fought on 1 September, over a week later: not in the issue of 3 September, but in that of 10 September, which
		// still gives the day it ended.
		string third = Text(Paper(state, "SWE"));
		Assert.DoesNotContain("900 men", third);
		string tenth = Text(News(state, "SWE"));
		Assert.Contains("900 men", tenth);
		Assert.Contains("MLAWA, 1 September — ", tenth);
		// A month on, both issues read as they did.
		state.SetClock(state.TotalHours + 30 * CGameState.HoursPerDay);
		Assert.Equal(third, Text(Paper(state, "SWE")));
		Assert.Equal(tenth, Text(News(state, "SWE")));
	}

	[Fact]
	public void An_issue_reads_the_same_each_time_it_is_made()
	{
		CGameState state = Mlawa();
		Assert.Equal(Text(Paper(state, "SWE")), Text(Paper(state, "SWE")));
		Assert.Equal(Text(Paper(state, "GER")), Text(new CWiki(Localise).Page(state, CWikiAddress.Parse("wiki://paper/GER/1939-08-31")!.Value)!));
	}
}
