using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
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
/// the Wiki's war, campaign, battle and battle list pages (<c>docs/mechanics/wiki.md</c>, section 4): a war's course as a
/// timeline, its losses a side at a time, a battle's engagements told in runs, a list of battles by kind; and the words
/// they share - a country's "the", a short figure.
/// </summary>
public class WikiWarTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Hun = new("HUN");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"HUN" => "Hungary",
		"CHC" => "People's Republic of China",
		"SPR" => "Republican Spain",
		"ENG" => "United Kingdom",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"HUN_ADJ" => "Hungarian",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	/// <summary>
	/// Fall Weiss declared as the record runs, Hungary joining Germany a day later, and a German division's five attacks on a
	/// Polish one at Mlawa two days apart: carried, beaten off, then broken through three times.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Mlawa()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
				new CCountry { Tag = Hun, Name = "Hungary", DefinitionFile = "" },
			});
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
		state.SetClock(start + 24);
		war.Attackers.Add(Hun);
		state.Playthrough.RunHour(state, state.Date);

		bool[] won = { true, false, true, true, true };
		for (int i = 0; i < won.Length; i++)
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
			battle.AttackerLost = !won[i];
			state.Playthrough.BattleEnded(state, battle);
			state.Combats.Remove(battle);
		}
		// Past the battle's lull, in which another engagement there would still be the same battle: it is over.
		state.SetClock(state.TotalHours + CWikiRecord.SameBattleHours);
		return (state, new CWiki(Localise));
	}

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Body(CWikiSection section) => string.Join("\n", section.Blocks.Select(b => Says(b.Paragraph ?? new())));

	[Fact]
	public void A_country_whose_name_is_a_states_title_takes_the_and_a_short_figure_is_rounded()
	{
		(CGameState state, _) = Mlawa();
		var record = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.True(record.TakesThe("CHC"));
		Assert.True(record.TakesThe("ENG"));
		Assert.False(record.TakesThe("SPR"));
		Assert.False(record.TakesThe("GER"));

		Assert.Equal("151k", CWikiWords.Short(150_950));
		Assert.Equal("1M", CWikiWords.Short(999_600));
		Assert.Equal("1.6M", CWikiWords.Short(1_580_000));
		Assert.Equal("2M", CWikiWords.Short(2_000_000));
		Assert.Equal("9,999", CWikiWords.Short(9_999));
	}

	[Fact]
	public void A_battles_engagements_of_one_side_and_one_end_are_told_in_one_sentence()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "1"))!;
		Assert.Equal("On 1 September 1939 German forces attacked the Polish positions and had the better of it. On 3 September they attacked again but were beaten off. "
			+ "On 5, 7 and 9 September they attacked again and prevailed each time. The battle ended on 9 September 1939, after nine days.",
			Body(page.Sections.Single(s => s.Heading == "Battle")));
		Assert.Contains("It ended in a German victory.", Says(page.Lead));

		CWikiTable engagements = page.Statistics.Single(s => s.Heading == "Engagements").Blocks[0].Table!;
		Assert.Equal(new[] { "Dates", "Attacker", "Victor", "Conditions", "German losses", "Polish losses" }, engagements.Columns.Select(c => c.Header));
		Assert.Equal(5, engagements.Rows.Count);
		Assert.Equal("1 Sep 1939", Says(engagements.Rows[0].Cells[0]));
		Assert.Equal("200", Says(engagements.Rows[0].Cells[5]));
		Assert.Contains(page.Infobox, row => row.Label == "Temperature");
	}

	[Fact]
	public void A_wars_course_names_the_most_valuable_city_to_fall_at_its_first_fall_and_not_a_place_of_no_points()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		state.Province(1).Points = 5;
		CPlaythrough record = state.Playthrough;
		CPlaythroughTable control = record.TableNamed("province_controller")!;
		long start = new CDate(1939, 9, 1).DayNumber * 24L;
		// Mlawa falls to Germany on the 3rd, is taken back on the 4th and falls again on the 6th; Berlin, of no points, falls too.
		control.Add(start + 50, 1, record.Texts.Of("POL"), record.Texts.Of("GER"));
		control.Add(start + 74, 1, record.Texts.Of("GER"), record.Texts.Of("POL"));
		control.Add(start + 122, 1, record.Texts.Of("POL"), record.Texts.Of("GER"));
		control.Add(start + 123, 2, record.Texts.Of("GER"), record.Texts.Of("POL"));
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		string told = Says(page.Sections.Single(s => s.Heading == "Course of the war").Blocks[0].Paragraph!);
		Assert.EndsWith("The most valuable city to fall in it, by victory points, was Mlawa (to Germany, 3 September 1939).", told);
	}

	[Fact]
	public void A_wars_page_tells_its_course_as_a_timeline_and_its_losses_a_side_at_a_time()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;

		Assert.Contains("The Fall Weiss began on 1 September 1939, when Germany went to war with Poland.", Says(page.Lead));
		Assert.Contains("In all, two countries were on Germany's side; Poland stood alone.", Says(page.Lead));
		Assert.Contains("So far it has seen one battle on land.", Says(page.Lead));

		// Its largest moments over the timeline: its bloodiest battle, with its dates.
		List<CWikiBlock> blocks = page.Sections.Single(s => s.Heading == "Course of the war").Blocks;
		Assert.Equal("Its bloodiest battle was the Battle of Mlawa (1–9 September 1939).", Says(blocks[0].Paragraph!));
		CWikiTimeline course = blocks.Single(b => b.Timeline is not null).Timeline!;
		Assert.Equal("1 Sep 1939", course.Entries[0].When);
		Assert.Equal("Germany went to war with Poland", Says(course.Entries[0].Runs));
		Assert.Equal("GER", course.Entries[0].Runs[0].Flag);
		Assert.Contains(course.Entries, e => e.When == "2 Sep 1939" && Says(e.Runs) == "Hungary joined the war on Germany's side");
		Assert.Contains(course.Entries, e => Says(e.Runs) == "The Polish campaign opened with the Battle of Mlawa");

		CWikiInfoRow battles = page.Infobox.Single(row => row.Label == "Battles");
		Assert.Equal(new CWikiAddress(EWikiKind.Battles, "war-1"), battles.Value![0].Link);
		Assert.DoesNotContain(page.Infobox, row => row.Left is not null && Says(row.Left).Contains("warship"));

		// Hungary lost nothing: Germany's side is one bold row, not a heading over its only country.
		CWikiTable losses = page.Sections.Single(s => s.Heading == "Casualties").Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal(new[] { "Country", "Men" }, losses.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "Germany and allies", "Poland", "Both sides" }, losses.Rows.Select(row => Says(row.Cells[0])));
		Assert.True(losses.Rows[0].Cells[1][0].Bold);
		Assert.Equal("500", Says(losses.Rows[0].Cells[1]));
		Assert.Equal(new[] { false, false, true }, losses.Rows.Select(row => row.Total));
		Assert.DoesNotContain(page.Statistics, s => s.Heading == "Battles by kind");
	}

	[Fact]
	public void A_list_of_battles_has_a_table_for_each_kind_and_a_campaign_its_course()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CWikiPage list = wiki.Page(state, new CWikiAddress(EWikiKind.Battles, "war-1"))!;
		Assert.Equal("1 (all on land)", Says(list.Infobox.Single(row => row.Label == "Battles").Value!));
		// How engagements make a battle, a paragraph of its own over the tables, with no heading.
		Assert.Equal("", list.Sections[0].Heading);
		Assert.Equal("Engagements are grouped together in one battle when they take place in one place and no more than one week apart "
			+ "(one month for cities, in a battle's first 90 days); a battle on land ends where its ground changes hands.", Says(list.Sections[0].Blocks.Single().Paragraph!));
		Assert.Equal("Land battles (1)", list.Sections[1].Heading);
		CWikiTable table = list.Sections[1].Blocks.Single().Table!;
		Assert.Equal(new[] { "Battle", "Began", "Days", "Attacker", "Defender", "Victor", "Men lost" }, table.Columns.Select(c => c.Header));
		Assert.True(table.Rows[0].Cells[3][0].FlagOnly);
		Assert.Equal("1,500", Says(table.Rows[0].Cells[6]));
		Assert.StartsWith("Every battle of the Fall Weiss, one in all, from 1 September 1939 to 9 September 1939.", Says(list.Lead));

		CWikiPage campaign = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "1"))!;
		Assert.Contains("It comprised one battle; Germany opened it with the Battle of Mlawa.", Says(campaign.Lead));
		Assert.Contains("It opened at Mlawa on 1 September 1939.", Body(campaign.Sections.Single(s => s.Heading == "Course")));
		Assert.Contains("Germany won one of its battles and Poland none.", Body(campaign.Sections.Single(s => s.Heading == "Course")));
		Assert.Contains(campaign.Infobox, row => row.Label == "Battles" && row.Value![0].Link == new CWikiAddress(EWikiKind.Battles, "campaign-1"));
	}

	[Fact]
	public void A_campaigns_lead_says_how_and_when_it_ended_or_that_it_is_still_being_fought()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		// A second battle at Mlawa after the first's lull: a German attack beaten off, Germany losing four times Poland's men.
		state.SetClock(state.TotalHours + 24);
		CUnit german = state.Country(Ger)!.Units[0], polish = state.Country(Pol)!.Units[0];
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(german);
		battle.Defender.Add(polish);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, german.SubUnits[0], 2_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, polish.SubUnits[0], 500, ELossCause.Combat, battle);
		state.SetClock(state.TotalHours + 12);
		battle.IsConcluded = true;
		battle.AttackerLost = true;
		state.Playthrough.BattleEnded(state, battle);
		state.Combats.Remove(battle);

		// In its lull it may go on.
		string going = Says(wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "1"))!.Lead);
		Assert.Contains("So far it has seen two battles; Germany opened it with the First Battle of Mlawa, and it is still being fought.", going);

		state.SetClock(state.TotalHours + CWikiRecord.SameBattleHours);
		CWikiPage campaign = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "1"))!;
		Assert.Equal("The Polish campaign was fought 1–18 September 1939, between Germany and Poland, part of the Fall Weiss. It comprised two battles; "
			+ "Germany opened it with the First Battle of Mlawa. It ended on 18 September 1939 with the Second Battle of Mlawa, a decisive Polish victory.",
			Says(campaign.Lead));
		// The course does not say it again.
		string course = Body(campaign.Sections.Single(s => s.Heading == "Course"));
		Assert.DoesNotContain("last battle", course);
		Assert.DoesNotContain("still being fought", course);
	}
}
