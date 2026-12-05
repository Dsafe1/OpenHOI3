using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A country's page in the Wiki (<c>docs/mechanics/wiki.md</c>, section 4): its infobox and lead, its wars, its history
/// a year a fold - a day's entries together and in their order, what came again one entry - and its research by folder.
/// </summary>
public class WikiCountryTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Eng = new("ENG");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"ENG" => "United Kingdom",
		"fascist_republic" => "Fascist Republic",
		"head_of_state" => "Head of State",
		"head_of_government" => "Head of Government",
		"armament_minister" => "Armament Minister",
		"minister_of_security" => "Minister of Security",
		"conscription_law" => "Conscription Laws",
		"three_year_draft" => "Three-Year Draft",
		"economic_law" => "Economic Laws",
		"war_economy" => "War Economy",
		"EVT_RHINE" => "Re-occupation of the Rhineland",
		"EVT_VETERAN" => "Veteran Unit Opportunity!",
		"EVT_RHINE_DESC" => "Once the home front was secured, Hitler marched in.",
		"EVT_VETERAN_DESC" => "A veteran unit asks to be raised.",
		"EVT_DANZIG" => "Danzig or War - WAR!",
		"EVT_DANZIG_DESC" => "Ribbentrop asked the Poles for Danzig.",
		"EVT_DANZIG_A" => "Back down",
		"EVT_DANZIG_B" => "Take it by force.",
		"danzig_or_war_title" => "Danzig or War (Last chance for peace)",
		"blitzkrieg_title" => "Blitzkrieg",
		"infantry_folder" => "Infantry",
		"industry_folder" => "Industry",
		"smallarms_technology" => "Small Arms",
		"industral_efficiency" => "Industrial Efficiency",
		"radar" => "RADAR",
		"mg_focus_hidden" => "Machinegun Focus",
		_ => key,
	};

	private static long Hour(int year, int month, int day) => (long)new CDate(year, month, day).DayNumber * CGameState.HoursPerDay;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>Germany at war with Poland since the start, a government, and a record of its first two years written row by row.</summary>
	private static (CGameState State, CWiki Wiki) Germany()
	{
		var technologies = new[]
		{
			new CTechnology("smallarms_technology", 10, new CModifier("smallarms_technology")) { Folder = "infantry_folder" },
			new CTechnology("radar", 1, new CModifier("radar")) { Folder = "industry_folder" },
			new CTechnology("industral_efficiency", 10, new CModifier("industral_efficiency")) { Folder = "industry_folder" },
			// A mod's hidden technology: localised, but in no folder - not research to tell.
			new CTechnology("mg_focus_hidden", 1, new CModifier("mg_focus_hidden")),
		};
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(3, "London", isSea: false) { Owner = Eng, Controller = Eng } },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1, GovernmentType = "fascist_republic" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "", Capital = 3 },
			},
			technologies: technologies)
		{
			TechnologyFolders = new[] { "infantry_folder", "industry_folder" },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		CCountry germany = state.Country(Ger)!;
		foreach (var (id, name, post) in new[] { (1, "Erster", "head_of_state"), (2, "Zweiter", "head_of_government") })
		{
			var minister = new CMinister(id, name);
			germany.Ministers[id] = minister;
			germany.Government[post] = minister;
		}
		germany.Ministers[3] = new CMinister(3, "Franz Seldte");
		germany.Ministers[4] = new CMinister(4, "Joseph Goebbels");
		state.Events = new[]
		{
			new CEvent(false, "", 1) { Id = 10, Title = "EVT_RHINE", Description = "EVT_RHINE_DESC" },
			new CEvent(false, "", 2) { Id = 11, Title = "EVT_VETERAN", Description = "EVT_VETERAN_DESC" },
			new CEvent(false, "", 3) { Id = 12, Title = "EVT_DANZIG", Description = "EVT_DANZIG_DESC" },
			// A title nothing localises: left out.
			new CEvent(false, "", 4) { Id = 13, Title = "EVTNAME990000" },
		};
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER");
		// 1936: three ministers and a law on 4 January; an event every day for three days; a nameless event.
		Row("minister", Hour(1936, 1, 4), ger, Of("armament_minister"), 3);
		Row("minister", Hour(1936, 1, 4), ger, Of("minister_of_security"), 4);
		Row("law", Hour(1936, 1, 4), ger, Of("conscription_law"), Of("three_year_draft"));
		Row("law", Hour(1936, 1, 4), ger, Of("economic_law"), Of("war_economy"));
		Row("event", Hour(1936, 1, 4), ger, 10, 0);
		Row("event", Hour(1936, 1, 6), ger, 11, 0);
		Row("event", Hour(1936, 1, 7), ger, 11, 0);
		Row("event", Hour(1936, 1, 8), ger, 11, 0);
		Row("event", Hour(1936, 1, 9), ger, 13, 0);
		// 1937: a decision and its event under a title that shares its stem; a decision of its own; the war entered.
		Row("decision", Hour(1937, 9, 1), ger, Of("danzig_or_war"));
		Row("event", Hour(1937, 9, 1), ger, 12, 0);
		Row("decision", Hour(1937, 9, 1), ger, Of("blitzkrieg"));
		Row("war_side", Hour(1937, 9, 1), 1, ger, 1, 1);
		// Research: Small Arms 2 and 3 in 1936, RADAR (one level) in 1937, a hidden technology, Industrial Efficiency 2.
		Row("technology", Hour(1936, 3, 1), ger, Of("smallarms_technology"), 2);
		Row("technology", Hour(1936, 6, 1), ger, Of("smallarms_technology"), 3);
		Row("technology", Hour(1936, 6, 1), ger, Of("mg_focus_hidden"), 1);
		Row("technology", Hour(1937, 2, 1), Of("POL"), Of("industral_efficiency"), 2);
		Row("technology", Hour(1937, 3, 1), ger, Of("radar"), 1);
		Row("technology", Hour(1937, 4, 1), ger, Of("industral_efficiency"), 2);
		return (state, new CWiki(Localise));
	}

	[Fact]
	public void The_infobox_and_lead_say_what_the_game_holds_and_leave_out_what_says_nothing()
	{
		(CGameState state, CWiki wiki) = Germany();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		var labels = page.Infobox.Select(row => row.Label).ToList();
		Assert.Contains("Government", labels);
		Assert.Equal("Fascist Republic", Says(page.Infobox.Single(row => row.Label == "Government").Value!));
		Assert.Equal("Zweiter", Says(page.Infobox.Single(row => row.Label == "Head of government").Value!));
		// No month counted yet: no army; no alliance: no row saying "None".
		Assert.DoesNotContain("Army", labels);
		Assert.DoesNotContain("Alliance", labels);
		Assert.Equal("Germany is governed from Berlin with Erster as head of state and Zweiter as head of government. It is at war with Poland. ", Says(page.Lead));
		Assert.True(page.Lead[0].Bold);

		// A name that takes "the" begins its sentence with "The".
		CWikiPage england = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "ENG"))!;
		Assert.StartsWith("The United Kingdom is governed from London", Says(england.Lead));
		Assert.False(england.Lead[0].Bold);
		Assert.True(england.Lead[1].Bold);
	}

	[Fact]
	public void A_war_still_fought_is_told_in_the_present_perfect_dated_open_with_no_loss_of_none()
	{
		(CGameState state, CWiki wiki) = Germany();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		CWikiSection wars = page.Sections.Single(s => s.Heading == "Wars");
		Assert.Equal("Germany has fought in one war.", Says(wars.Blocks[0].Paragraph!));
		Assert.EndsWith("– present", Says(wars.Blocks[1].Table!.Rows[0].Cells[2]));
		Assert.DoesNotContain("before", Says(wars.Blocks[1].Table!.Rows[0].Cells[2]));
		// One war: its casualties are the sentence's, not a table of one row.
		Assert.DoesNotContain(page.Statistics, s => s.Heading == "Casualties by war");
		// Sections in the encyclopedia's order, research among them; no foreign relations, the record keeping pacts from its start
		// and Germany holding none - not "Not recorded".
		Assert.Equal(new[] { "Government", "Wars", "History", "Decisions", "Research" }, page.Sections.Select(s => s.Heading));
	}

	[Fact]
	public void The_history_is_a_fold_a_year_holding_its_days_in_order_and_what_came_again_once()
	{
		(CGameState state, CWiki wiki) = Germany();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		CWikiSection history = page.Sections.Single(s => s.Heading == "History");
		var folds = history.Blocks.Select(b => b.Fold!).ToList();
		Assert.Equal(new[] { "1936", "1937" }, folds.Select(f => f.Label));
		Assert.All(folds, f => Assert.True(f.Open));
		Assert.Equal(new[] { "four entries", "three entries" }, folds.Select(f => f.Count));
		Assert.DoesNotContain(history.Blocks, b => b.Note is not null);

		var y1936 = folds[0].Blocks.Single().Timeline!.Entries;
		// 4 January: the event, then the laws on one entry, then the ministers on one; the event of three days once.
		Assert.Equal(new[] { "4 January", "4 January", "4 January", "6 January" }, y1936.Select(e => e.When));
		Assert.Equal("Re-occupation of the Rhineland", Says(y1936[0].Runs));
		Assert.Equal("Adopted Three-Year Draft (Conscription Laws), War Economy (Economic Laws)", Says(y1936[1].Runs));
		Assert.Equal("Appointed Franz Seldte (Armament Minister), Joseph Goebbels (Minister of Security)", Says(y1936[2].Runs));
		Assert.Equal(EWikiKind.Minister, y1936[2].Runs[1].Link!.Value.Kind);
		// The event whose title nothing localises is not there.
		Assert.DoesNotContain(y1936, e => Says(e.Runs).Contains("EVTNAME"));
	}

	[Fact]
	public void An_event_that_came_again_is_one_entry_and_a_decision_its_events_under_a_shared_stem()
	{
		(CGameState state, CWiki wiki) = Germany();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		var all = page.Sections.Single(s => s.Heading == "History").Blocks.SelectMany(b => b.Fold!.Blocks).SelectMany(b => b.Timeline!.Entries).ToList();
		CWikiEntry veteran = all.Single(e => Says(e.Runs).StartsWith("Veteran", StringComparison.Ordinal));
		Assert.Equal("6 January", veteran.When);
		Assert.Equal("Veteran Unit Opportunity! — three times, until 8 January", Says(veteran.Runs));
		Assert.True(veteran.Runs[^1].Muted);

		// 1 September 1937: the war entered first, in bold; the event, a link to its page; the decision that is not its own.
		var day = all.Where(e => e.When == "1 September").ToList();
		Assert.Equal(new[] { "Entered the Fall Weiss", "Danzig or War - WAR!", "Decision: Blitzkrieg" }, day.Select(e => Says(e.Runs)));
		Assert.All(day[0].Runs, run => Assert.True(run.Bold));
		Assert.Null(day[1].Detail);
		Assert.Equal(new CWikiAddress(EWikiKind.Event, "12"), day[1].Runs[0].Link);
		Assert.Equal("Danzig or War", CWikiCountryPage.Stem("Danzig or War (Last chance for peace)"));
	}

	[Fact]
	public void An_event_answered_tells_the_choice_after_its_title_and_links_to_its_page()
	{
		(CGameState state, CWiki wiki) = Germany();
		var danzig = state.Events.Single(e => e.Id == 12);
		danzig.Options.Add(new CEventOption { Name = "EVT_DANZIG_A" });
		danzig.Options.Add(new CEventOption { Name = "EVT_DANZIG_B" });
		CPlaythrough record = state.Playthrough;
		record.TableNamed("event_answer")!.Add(Hour(1937, 9, 2), record.Texts.Of("GER"), 12, 1);

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		CWikiEntry entry = page.Sections.Single(s => s.Heading == "History").Blocks.SelectMany(b => b.Fold!.Blocks)
			.SelectMany(b => b.Timeline!.Entries).Single(e => Says(e.Runs).StartsWith("Danzig", StringComparison.Ordinal));
		Assert.Equal("Danzig or War - WAR! — Take it by force", Says(entry.Runs));
		Assert.True(entry.Runs[^1].Muted);
		// Its text and what the choice did are the event's page's.
		Assert.Null(entry.Detail);
		Assert.Equal(new CWikiAddress(EWikiKind.Event, "12"), entry.Runs[0].Link);
	}

	[Fact]
	public void An_option_a_mod_names_in_words_and_not_by_a_key_is_told_by_those_words()
	{
		(CGameState state, CWiki wiki) = Germany();
		var rhine = state.Events.Single(e => e.Id == 10);
		rhine.Options.Add(new CEventOption { Name = "38 cm Guns(750 days)" });
		rhine.Options.Add(new CEventOption { Name = "EVTOPTB_NOWHERE_1" });
		CPlaythrough record = state.Playthrough;
		record.TableNamed("event_answer")!.Add(Hour(1936, 1, 4), record.Texts.Of("GER"), 10, 0);

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		CWikiEntry entry = page.Sections.Single(s => s.Heading == "History").Blocks.SelectMany(b => b.Fold!.Blocks)
			.SelectMany(b => b.Timeline!.Entries).Single(e => Says(e.Runs).StartsWith("Re-occupation", StringComparison.Ordinal));
		Assert.Equal("Re-occupation of the Rhineland — 38 cm Guns(750 days)", Says(entry.Runs));

		// A key nothing localises is shown as it is, never made into words.
		rhine.Options.Reverse();
		page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		entry = page.Sections.Single(s => s.Heading == "History").Blocks.SelectMany(b => b.Fold!.Blocks)
			.SelectMany(b => b.Timeline!.Entries).Single(e => Says(e.Runs).StartsWith("Re-occupation", StringComparison.Ordinal));
		Assert.Equal("Re-occupation of the Rhineland — EVTOPTB_NOWHERE_1", Says(entry.Runs));
	}

	[Fact]
	public void Research_is_a_line_a_folder_a_year_of_the_technologies_the_research_screen_shows()
	{
		(CGameState state, CWiki wiki) = Germany();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		CWikiSection research = page.Sections.Single(s => s.Heading == "Research");
		// The hidden technology counts nowhere; Germany was first to Small Arms 2 and 3 and RADAR, Poland to Industrial Efficiency 2.
		Assert.Equal("Germany researched four technology levels between 1936 and 1937, the most in 1936 (2). It was the first in the world to reach three of them.",
			Says(research.Blocks[0].Paragraph!));
		var folds = research.Blocks.Skip(1).Select(b => b.Fold!).ToList();
		Assert.Equal(new[] { "1936", "1937" }, folds.Select(f => f.Label));
		Assert.Equal(new[] { false, true }, folds.Select(f => f.Open));
		Assert.Equal("two levels", folds[0].Count);

		var y1936 = folds[0].Blocks.Single().Timeline!.Entries;
		Assert.Equal("Infantry", y1936.Single().When);
		Assert.Equal("Small Arms 2–3", Says(y1936[0].Runs));
		Assert.True(y1936[0].Runs[0].Bold);

		// One line for the folder, its technologies in their order: RADAR by its name alone, first; Industrial Efficiency not.
		var y1937 = folds[1].Blocks.Single().Timeline!.Entries;
		Assert.Equal("Industry", y1937.Single().When);
		Assert.Equal("RADAR, Industrial Efficiency 2", Says(y1937[0].Runs));
		Assert.True(y1937[0].Runs[0].Bold);
		Assert.False(y1937[0].Runs[2].Bold);
	}
}
