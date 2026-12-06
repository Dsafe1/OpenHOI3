using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// When a commander enters service (<c>docs/mechanics/wiki.md</c>, section 4): his page's "In service" row, its lead and
/// its career, from the record's row putting him in service and the day his history first gives him a rank; and the
/// commanders list's cell for one not yet in service, sorted by that day.
/// </summary>
public class WikiLeaderServiceTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"GER_ADJ" => "German",
		"LAND_RANK1" => "Major General",
		"LAND_RANK2" => "Lieutenant General",
		"INACTIVE" => "Inactive",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// Germany on 1 January 1936: Guderian in service from the start; Rommel, whose history first ranks him on 3 January;
	/// Balck, on 1 January 1942 and Model on 1 June 1941; Wever, in service at the start, who leaves on 4 January; and
	/// Reserve, whose history never ranks him; Blaskowitz, put in service on 2 January, who leaves with Wever; and a division. Played to 5 January, the day's pass putting Rommel in service.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World()
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } });
		// The original's pass: in service at rank 1, whatever rank his history names.
		state.Rules.CopyFrom(new CRules(new[] { EFix.HistoryLeaderRanks }));
		CCountry germany = state.Country(Ger)!;
		CLeader Leader(int id, string name, int rank, CDate? first)
		{
			var leader = new CLeader(id) { Name = name, Country = Ger, Type = ELeaderType.Land, Rank = rank, Skill = 3, MaxSkill = 6, FirstRankDate = first, FirstRank = 2 };
			state.Leaders[id] = leader;
			germany.Leaders.Add(leader);
			if (rank > 0)
			{
				germany.ActiveLeaders.Add(leader);
			}
			return leader;
		}
		Leader(1, "Guderian", 2, new CDate(1930, 1, 1));
		Leader(2, "Rommel", 0, new CDate(1936, 1, 3));
		Leader(3, "Balck", 0, new CDate(1942, 1, 1));
		Leader(4, "Model", 0, new CDate(1941, 6, 1));
		CLeader wever = Leader(5, "Wever", 2, new CDate(1930, 1, 1));
		Leader(6, "Reserve", 0, null);
		CLeader blaskowitz = Leader(7, "Blaskowitz", 0, new CDate(1936, 1, 2));
		// A division at the start, which the record tells as made then: the record's first day, whose putting in service is
		// the start's.
		var division = new CUnit(EUnitKind.Division, Ger) { Id = 1, Location = 1, Name = "1. Infanterie-Division" };
		division.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = 10, Unit = division, Strength = CFixedPoint.FromInt(30) });
		germany.Units.Add(division);
		state.Playthrough.Start(state);
		for (int day = 1; day <= 4; day++)
		{
			CDate before = state.Date;
			state.SetClock(state.TotalHours + CGameState.HoursPerDay);
			CLeaders.ActivateDaily(state);
			if (state.Date == new CDate(1936, 1, 4))
			{
				germany.ActiveLeaders.Remove(wever);
				germany.ActiveLeaders.Remove(blaskowitz);
			}
			state.Playthrough.RunHour(state, before);
		}
		return (state, new CWiki(Localise));
	}

	private static string InService(CWikiPage page) => Says(page.Infobox.Single(row => row.Label == "In service").Value!);

	[Fact]
	public void One_put_in_service_in_the_game_is_told_since_when_and_at_what_rank()
	{
		(CGameState state, CWiki wiki) = World();
		Assert.Equal(new CDate(1936, 1, 5), state.Date);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "2"))!;
		Assert.Equal("Since 3 January 1936", InService(page));
		Assert.StartsWith("Rommel is a commander of the German army, in service since 3 January 1936. ", Says(page.Lead));
		// The original's pass puts him in at rank 1, whatever his history names.
		// The career a list, a step an item, the first his entering service.
		Assert.Equal("Entered service on 3 January 1936, as Major General", Says(page.Sections.Single(s => s.Heading == "Career").Blocks[0].List!.Items[0]));
	}

	[Fact]
	public void One_in_service_from_the_start_is_told_so_and_nothing_of_when_in_the_lead()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "1"))!;
		Assert.Equal("Since the start", InService(page));
		Assert.StartsWith("Guderian is a commander of the German army. ", Says(page.Lead));
		Assert.DoesNotContain(page.Sections, s => s.Heading == "Career");
	}

	[Fact]
	public void One_not_yet_in_service_is_told_the_day_his_history_puts_him_in_it_and_one_with_none_that_he_is_not()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage balck = wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "3"))!;
		Assert.Equal("Enters service on 1 January 1942", InService(balck));
		Assert.StartsWith("Balck is a commander of the German army who will enter service on 1 January 1942. ", Says(balck.Lead));
		Assert.Empty(balck.Sections);

		CWikiPage reserve = wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "6"))!;
		Assert.Equal("Not in service", InService(reserve));
		Assert.StartsWith("Reserve is a commander of the German army, not in service. ", Says(reserve.Lead));
	}

	[Fact]
	public void One_who_left_is_in_service_until_that_day_told_once_in_the_infobox()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "5"))!;
		Assert.Equal("Until 4 January 1936", InService(page));
		Assert.DoesNotContain(page.Infobox, row => row.Label == "Left service");
		Assert.StartsWith("Wever was a commander of the German army, until 4 January 1936. ", Says(page.Lead));
		// One put in service in the game, from that day to the day he left.
		Assert.Equal("2–4 January 1936", InService(wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "7"))!));
	}

	[Fact]
	public void The_commanders_list_gives_the_day_one_not_in_service_enters_it_and_sorts_by_it()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiTable army = wiki.Page(state, new CWikiAddress(EWikiKind.Leaders, "GER"))!.Sections.Single().Blocks.Single().Table!;
		int Row(string name) => army.Rows.FindIndex(r => Says(r.Cells[0]) == name);
		Assert.Equal("From 1 Jan 1942", Says(army.Rows[Row("Balck")].Cells[6]));
		Assert.True(army.Rows[Row("Balck")].Cells[6].Single().Muted);
		Assert.Equal("From 1 Jun 1941", Says(army.Rows[Row("Model")].Cells[6]));
		Assert.Equal("Not in service", Says(army.Rows[Row("Reserve")].Cells[6]));
		Assert.Equal("Left service", Says(army.Rows[Row("Wever")].Cells[6]));
		// By the command column: those with a day by it, before the one with none; all after those who left.
		var order = Enumerable.Range(0, army.Rows.Count).OrderBy(i => (string)army.Keys[i][6], StringComparer.CurrentCultureIgnoreCase)
			.Select(i => Says(army.Rows[i].Cells[0])).ToList();
		Assert.Equal(new[] { "Wever", "Blaskowitz", "Guderian", "Rommel", "Model", "Balck", "Reserve" }, order);
	}
}