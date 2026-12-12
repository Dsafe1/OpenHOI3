using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The pages' rules and words after the review of 4 December (<c>docs/mechanics/wiki.md</c>): a list's joins, a battle in
/// its lull, a run that ended with its unit, the days a comparison and a history hold, a ship's name as stored, the
/// convoys' sentence, and the main page's first day.
/// </summary>
public class WikiPageWordingTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"GER_ADJ" => "German",
		"POL" => "Poland",
		"POL_ADJ" => "Polish",
		"BATTLE_OF" => "Battle of",
		"LAND_RANK1" => "Maj. General",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Text(CWikiSection section) => string.Join("\n", section.Blocks.Select(b => Says(b.Paragraph ?? new())));

	/// <summary>Germany at war with Poland from 1 September 1939, in ten provinces: a German division (1) and a Polish one (2). The record begun.</summary>
	private static CGameState Game()
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int i = 1; i <= 10; i++)
		{
			provinces.Add(new CProvince(i, "Place " + i, isSea: false) { Owner = Pol, Controller = Pol });
		}
		var state = new CGameState(new CDate(1939, 9, 1), provinces.ToArray(),
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		foreach ((int id, string name, CCountryTag tag) in new[] { (1, "Rommel", Ger), (2, "Kutrzeba", Pol) })
		{
			var leader = new CLeader(id) { Name = name, Country = tag, Type = ELeaderType.Land, Rank = 1, Skill = 3, MaxSkill = 5 };
			state.Leaders[id] = leader;
			state.Country(tag)!.ActiveLeaders.Add(leader);
			var unit = new CUnit(EUnitKind.Division, tag) { Id = id, Location = 1, Name = tag == Ger ? "1. Panzer-Division" : "8 Dywizja Piechoty", Leader = leader };
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = id * 10, Unit = unit,
				Strength = new CFixedPoint(3_000_000), Organisation = new CFixedPoint(30000) });
			state.Country(tag)!.Units.Add(unit);
		}
		new CStartWarCommand(Ger, Pol).Execute(state);
		state.Playthrough.Start(state);
		To(state, state.TotalHours + 1);
		return state;
	}

	private static void To(CGameState state, long hour)
	{
		CDate before = state.Date;
		state.SetClock(hour);
		state.Playthrough.RunHour(state, before);
	}

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(c => c.Units).Single(u => u.Id == id);

	/// <summary>A German attack at a place, so many days after the day of the last: won by the attackers or beaten off.</summary>
	private static void Fight(CGameState state, int day, int place, bool won)
	{
		long start = state.TotalHours - state.TotalHours % 24 + day * 24L + 1;
		To(state, start);
		var fight = new CCombat(place, ECombatKind.Land);
		fight.Attacker.Add(U(state, 1));
		fight.Defender.Add(U(state, 2));
		state.Combats.Add(fight);
		CStrengthTrace.Lost(state, U(state, 1).SubUnits[0], 1_000, ELossCause.Combat, fight);
		CStrengthTrace.Lost(state, U(state, 2).SubUnits[0], 500, ELossCause.Combat, fight);
		To(state, start + 5);
		fight.IsConcluded = true;
		fight.AttackerLost = !won;
		state.Playthrough.BattleEnded(state, fight);
		state.Combats.Remove(fight);
		To(state, start + 6);
	}

	private static CWikiPage? Page(CGameState state, string address) => new CWiki(Localise).Page(state, CWikiAddress.Parse(address)!.Value);

	[Fact]
	public void A_list_of_three_or_more_is_joined_with_commas_and_one_and()
	{
		var w = new CWikiWords(Localise);
		Assert.Equal("", w.And(Array.Empty<string>()));
		Assert.Equal("Germany", w.And(new[] { "Germany" }));
		Assert.Equal("Germany and Italy", w.And(new[] { "Germany", "Italy" }));
		Assert.Equal("Germany, Italy and Japan", w.And(new[] { "Germany", "Italy", "Japan" }));
		Assert.Equal("Germany, Italy, Japan and Hungary", w.And(new List<string> { "Germany", "Italy", "Japan", "Hungary" }));
	}

	[Fact]
	public void A_battle_in_its_lull_is_still_being_fought_until_the_lull_is_past()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		int battle = r.AllBattles().Single();
		// Its one engagement over, but another there within a week would be the same battle: not over, no result yet.
		Assert.False(r.BattleOver(battle));
		Assert.Equal(0, r.Victor(battle));

		To(state, r.BattleEnd(battle) + CWikiRecord.SameBattleHours);
		r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.True(r.BattleOver(battle));
		Assert.Equal(1, r.Victor(battle));
	}

	[Fact]
	public void A_lost_units_last_run_is_told_as_ended_with_it_not_as_the_present_one()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: false);
		Fight(state, 10, 2, won: false);
		Fight(state, 20, 3, won: false);
		state.Playthrough.UnitRemoved(state, U(state, 1), EUnitRemoval.Shattered);
		To(state, state.TotalHours + CWikiRecord.SameBattleHours);
		CWikiPage page = Page(state, "wiki://unit/1")!;
		string streaks = Text(page.Trivia.Single(s => s.Heading == "Streaks and milestones"));
		Assert.Equal("The longest run of defeats in its career was three battles, from the Battle of Place 1 (2 September 1939) to the Battle of Place 3 "
			+ "(2 October 1939), its last battle.", streaks.Split('\n')[0].TrimEnd());
		Assert.DoesNotContain("present", streaks);

		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.True(CWikiRecordsPage.Gone(r, 'U', 1));
		Assert.False(CWikiRecordsPage.Gone(r, 'U', 2));
	}

	[Fact]
	public void A_comparison_has_no_page_for_a_day_before_the_record_or_after_today()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true);
		To(state, state.TotalHours + 20 * CGameState.HoursPerDay);
		Assert.NotNull(Page(state, "wiki://compare/1939-09-01/1939-09-10/country/GER"));
		Assert.Null(Page(state, "wiki://compare/1900-01-01/1939-09-10/country/GER"));
		Assert.Null(Page(state, "wiki://compare/1939-09-01/2000-01-01/country/GER"));
	}

	[Fact]
	public void A_history_leaves_out_the_tables_written_every_month_and_a_year_counts_its_own_rows()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.True(CWikiHistoryPage.Monthly(state.Playthrough.TableNamed("losses")!));
		Assert.True(CWikiHistoryPage.Monthly(state.Playthrough.TableNamed("front_province")!));
		Assert.True(CWikiHistoryPage.Monthly(state.Playthrough.TableNamed("unit_month")!));
		Assert.False(CWikiHistoryPage.Monthly(state.Playthrough.TableNamed("battle_ended")!));
		Assert.NotEmpty(CWikiHistoryPage.Hours(r, new CWikiAddress(EWikiKind.Year, "1939"), CWikiAccess.Open(r.State, r)));
		Assert.Empty(CWikiHistoryPage.Hours(r, new CWikiAddress(EWikiKind.Year, "1938"), CWikiAccess.Open(r.State, r)));
		Assert.All(CWikiHistoryPage.Hours(r, new CWikiAddress(EWikiKind.Day, "1939-09-02"), CWikiAccess.Open(r.State, r)),
			hour => Assert.Equal(new CDate(1939, 9, 2), CWikiRecord.DateOf(hour)));
	}

	[Fact]
	public void A_ships_name_stored_with_a_space_before_it_is_named_without_it()
	{
		CGameState state = Game();
		var texts = state.Playthrough.Texts;
		state.Playthrough.TableNamed("brigade_created")!.Add(state.TotalHours, 77, 9, texts.Of("JAP"), texts.Of("light_cruiser"), texts.Of(" Kinu"));
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("Kinu", r.Brigade(77).Name);
		Assert.Equal("Kinu", r.ShipName(77));
	}

	[Fact]
	public void A_month_that_sank_convoy_ships_and_no_warship_says_no_another_and_no_kind_of_none()
	{
		CGameState state = Game();
		var texts = state.Playthrough.Texts;
		// One raid, one transport sunk and no escort: unit, raider, convoy, province, start, end, escorts and transports
		// before and after, the raider's losses, beaten off, war.
		state.Playthrough.TableNamed("convoy_raid")!.Add(state.TotalHours, 5, texts.Of("GER"), texts.Of("POL"), 3, 0, 0, 2, 2, 4, 3, 0, 0, 1);
		To(state, state.TotalHours + 24);
		string lead = Says(Page(state, "wiki://shipwrecks/1939-09")!.Lead);
		Assert.Contains("No warship was sunk in the playthrough in September 1939. Raids on convoys sank one convoy ship in the month - one transport, in one raid;", lead);
		Assert.DoesNotContain("another", lead);
		Assert.DoesNotContain("escort", lead);
	}

	[Fact]
	public void The_main_page_before_any_month_was_counted_has_no_great_powers_heading_over_nothing()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true);
		To(state, state.TotalHours + 10 * CGameState.HoursPerDay);
		CWikiPage page = Page(state, "wiki://main@1939-09-02")!;
		Assert.DoesNotContain(page.Sections, s => s.Heading == "Great powers");
		CWikiSection links = page.Sections.Single(s => s.Heading == "Countries and lists");
		Assert.DoesNotContain(links.Blocks, b => b.Table is not null);
	}

	[Fact]
	public void A_story_is_kept_for_past_days_so_a_past_pages_link_leads_to_the_story_as_it_stood()
	{
		Assert.True(CWikiAsOf.Kept(EWikiKind.Story));
		Assert.False(CWikiAsOf.Kept(EWikiKind.Stories));
	}

	[Fact]
	public void A_mods_list_of_stories_is_made_on_the_frames_thread_where_its_stories_are_gathered()
	{
		Assert.False(CWiki.MadeBeside(new CWikiAddress(EWikiKind.Stories, "mod-stories-sieges")));
		Assert.True(CWiki.MadeBeside(new CWikiAddress(EWikiKind.Stories, "undefeated")));
		Assert.True(CWiki.MadeBeside(new CWikiAddress(EWikiKind.Stories, "")));
	}
}
