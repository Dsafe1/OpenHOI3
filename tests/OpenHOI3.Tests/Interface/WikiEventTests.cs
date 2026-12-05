using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Script;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// An event's page, <c>wiki://event/1101</c> (<c>docs/mechanics/wiki.md</c>, section 4, <i>Event</i>): its infobox, lead
/// and sections; its text's variables filled only where the record gives them for the day it fired; what the option chosen
/// did as its script writes it, never reckoned against the game today; every firing of one fired again, each with its own
/// answer; a hidden event nowhere; and the country's history linking to the page.
/// </summary>
public class WikiEventTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Aus = new("AUS");
	private static readonly CCountryTag Pol = new("POL");

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static long Hour(int year, int month, int day) => (long)new CDate(year, month, day).DayNumber * CGameState.HoursPerDay;

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"AUS" => "Austria",
		"POL" => "Poland",
		"GER_ADJ" => "German",
		"PROV1" => "Berlin",
		"PROV2" => "Wien",
		// Its name since an event renamed it is "Prag": the map's own is not its name now.
		"PROV3" => "Praha",
		"EVTNAME1101" => "Anschluss of $COUNTRY$",
		"EVTDESC1101" => "Demands for the union of Austria and Germany increased.\nSchuschnigg was pressed to resign.",
		"EVTOPTA1101" => "Become a part of the Greater Reich",
		"EVTOPTB1101" => "Austria shall remain independent.",
		"EVTNAME1102" => "Anschluss - Annexation",
		"EVTDESC1102" => "$COUNTRY$ ($COUNTRY_ADJ$) takes $PROVINCENAME$ from $OWNERNAME$ in $YEAR$; its capital $CAPITAL$, asked by $FROMCOUNTRY$.",
		"EVTDESC1103" => "Rioting in $PROVINCENAME$.",
		"EVTNAME5041" => "Surge of Volunteers in $COUNTRY$",
		"EVTDESC5041" => "Our men are standing up.",
		"EVTOPTA5041" => "Welcome them",
		"EVTOPTB5041" => "Send them home",
		"anschluss_title" => "The Anschluss",
		"WAR_EFFECT" => "Declare war on $WHO$.\n",
		"MODIFIER_ADDED" => "$WHERE$ gets '$WHAT$' until$DATE$.\n",
		"ADD_MANPOWER_EFFECT" => "Gain $VALUE$ manpower.\n",
		"ADD_DISSENT_EFFECT" => "Gain $VALUE$ in dissent.\n",
		"REMOVE_DISSENT_EFFECT" => "Lose $VALUE$ in dissent.\n",
		"SPAWN_EVENT" => "will get the '$WHICH$' event.\n",
		"us_new_deal" => "New Deal",
		_ => key,
	};

	private const string Script = @"
		country_event = {
			id = 1101
			is_triggered_only = yes
			title = ""EVTNAME1101""
			desc = ""EVTDESC1101""
			picture = ""anchsluss""
			option = {
				name = ""EVTOPTA1101""
				GER = { country_event = 1102 }
			}
			option = {
				name = ""EVTOPTB1101""
				war = { target = POL }
				any_owned = { add_core = AUS }
				add_country_modifier = { name = ""us_new_deal"" duration = 30 }
				relation = { who = FROM value = 10 }
			}
		}
		country_event = {
			id = 1102
			is_triggered_only = yes
			title = ""EVTNAME1102""
			desc = ""EVTDESC1102""
			picture = ""anchsluss""
			option = { name = ""OK"" manpower = 450 }
		}
		country_event = {
			id = 1103
			title = ""Unrest""
			desc = ""EVTDESC1103""
			option = { name = ""OK"" }
		}
		country_event = {
			id = 5041
			title = ""EVTNAME5041""
			desc = ""EVTDESC5041""
			option = { name = ""EVTOPTA5041"" dissent = -1 }
			option = { name = ""EVTOPTB5041"" dissent = 1 }
		}
		country_event = {
			id = 9001
			title = ""Whatever""
			desc = ""Whatever""
			picture = ""blank""
			option = { name = ""Ok"" money = 1 }
		}
		country_event = {
			id = 9002
			is_triggered_only = yes
			title = ""buildings tech variable based event""
			desc = """"
			option = { name = ""OK"" }
		}
		country_event = {
			id = 9003
			title = ""EVTNAME990000""
			desc = ""EVTDESC5041""
			option = { name = ""A"" }
			option = { name = ""B"" }
		}";

	private static CScriptContext Context()
	{
		CScriptContext context = ScriptFixture.Context();
		context.Names.AddCountry(Aus);
		context.Names.AddCountry(Pol);
		return context;
	}

	private static List<CEffect> Effects(string text)
	{
		CScriptContext context = Context();
		var effects = new List<CEffect>();
		CEffectReader.ReadInto(effects, ScriptFixture.Parse(text, context), context);
		return effects;
	}

	/// <summary>
	/// Germany, Austria and Poland, Austria at war with Poland today; the events above, a decision that fires the first; and
	/// a record of their firings and answers written row by row.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World()
	{
		CScriptContext context = Context();
		var events = new List<CEvent>();
		CEventReader.ReadFile(ScriptFixture.Parse(Script, context), events, context);
		var anschluss = new CDecision("anschluss", EDecisionGroup.Diplomatic, "decisions/test.txt", 1);
		anschluss.Effects.AddRange(Effects("AUS = { country_event = 1101 }"));
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Wien", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(3, "Prag", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(4, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Aus, Name = "Austria", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 4 },
			},
			staticModifiers: new[] { new CModifier("us_new_deal") })
		{
			Events = events,
			Decisions = new[] { anschluss },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("war");
		war.Attackers.Add(Aus);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), aus = Of("AUS"), pol = Of("POL");
		// Written in time order, as the record keeps its rows.
		// Fired four times: Germany by the AI, Poland by a person; Germany's third, then a fourth while the third's window
		// was open, and one answer after both, of a record that did not keep who.
		Row("event", Hour(1936, 1, 10), ger, 5041, 0);
		Row("event_answer", Hour(1936, 1, 10), ger, 5041, 1, (int)EEventAnswerer.Ai);
		Row("event", Hour(1936, 2, 1), pol, 5041, 0);
		Row("event_answer", Hour(1936, 2, 3), pol, 5041, 0, (int)EEventAnswerer.Person);
		// Hidden: a mod's two utility events, 25 times each; one whose title nothing localises.
		for (int day = 1; day <= 25; day++)
		{
			Row("event", Hour(1936, 3, day), ger, 9001, 0);
			Row("event_answer", Hour(1936, 3, day), ger, 9001, 0, (int)EEventAnswerer.Ai);
			Row("event", Hour(1936, 3, day), ger, 9002, 0);
		}
		Row("event", Hour(1936, 4, 1), ger, 9003, 0);
		Row("event", Hour(1937, 1, 1), ger, 5041, 0);
		Row("event", Hour(1937, 1, 2), ger, 5041, 0);
		Row("event_answer", Hour(1937, 1, 5), ger, 5041, 1);
		// The Anschluss: Austria answers by the AI with its second option; Germany's own event names Wien, Austria's then,
		// which passes to Germany the next day.
		Row("event", Hour(1938, 3, 12), aus, 1101, 0);
		Row("event_answer", Hour(1938, 3, 12), aus, 1101, 1, (int)EEventAnswerer.Ai);
		Row("event", Hour(1938, 3, 12), ger, 1102, 2);
		Row("event_answer", Hour(1938, 3, 12), ger, 1102, 0, (int)EEventAnswerer.Person);
		Row("province_owner", Hour(1938, 3, 13), 2, aus, ger, 0);
		// An event naming a province renamed since.
		Row("event", Hour(1938, 5, 1), ger, 1103, 3);
		return (state, new CWiki(Localise));
	}

	private static CWikiSection Section(CWikiPage page, string heading) => page.Sections.Single(s => s.Heading == heading);

	private static List<string> Items(CWikiSection section) => section.Blocks.Where(b => b.List is not null).SelectMany(b => b.List!.Items).Select(Says).ToList();

	[Fact]
	public void An_events_page_has_its_picture_infobox_lead_background_text_options_and_consequences()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, CWikiAddress.Parse("wiki://event/1101")!.Value)!;

		Assert.Equal("Anschluss of Austria", page.Title);
		Assert.Equal("gfx/pictures/events/anchsluss.tga", page.Picture);
		var info = page.Infobox.ToDictionary(row => row.Label, row => Says(row.Value!));
		Assert.Equal("12 March 1938", info["Date"]);
		Assert.Equal("Austria", info["Country"]);
		Assert.Equal("“Austria shall remain independent”", info["Outcome"]);
		Assert.Equal("The AI", info["Answered by"]);
		Assert.Equal("Anschluss of Austria was an event of 12 March 1938 for Austria. Austria, run by the AI, chose “Austria shall remain independent”.",
			Says(page.Lead));

		// What fires it, from the files: the decision; it fires only when something sets it off.
		string background = Says(Section(page, "Background").Blocks.Single().Paragraph!);
		Assert.StartsWith("It fires only when something sets it off", background);
		Assert.EndsWith("In the game's files it is fired by the decision “The Anschluss”.", background);

		// Its text, a paragraph a line of the file.
		Assert.Equal(new[] { "Demands for the union of Austria and Germany increased.", "Schuschnigg was pressed to resign." },
			Section(page, "The event").Blocks.Select(b => Says(b.Paragraph!)));

		// Its options, the chosen in bold.
		var options = Section(page, "Options").Blocks.Single().List!.Items;
		Assert.Equal(new[] { "Become a part of the Greater Reich", "Austria shall remain independent — chosen" }, options.Select(Says));
		Assert.True(options[1][0].Bold);
		Assert.False(options[0][0].Bold);

		// What the option did, as its script writes it: the war declared though Austria is at war with Poland today; the
		// provinces it owned then, not known, written as the script writes it; the modifier's day counted from the answer's;
		// a country named by FROM, which nothing told, as written.
		Assert.Equal(new[]
		{
			"Declare war on Poland.",
			"any_owned = { … }",
			"Austria gets 'New Deal' until 0:00, 11 April, 1938.",
			"relation = { who = FROM value = 10 }",
		}, Items(Section(page, "Consequences")));
		Assert.DoesNotContain(page.Sections, s => s.Heading == "Firings");
		Assert.Equal("Events of 1938 · Events of Austria", Says(page.Categories));
	}

	[Fact]
	public void An_option_that_fires_another_event_links_to_it_and_that_event_names_it_as_what_fires_it()
	{
		(CGameState state, CWiki wiki) = World();
		state.Events.Single(e => e.Id == 1101).Options.Reverse();
		CWikiRecord r = new(state, wiki.Words);
		// Austria's answer was its second option, now the one that fires Germany's event.
		CWikiPage page = wiki.Page(state, CWikiEventPage.Address(1101))!;
		CWikiSection consequences = Section(page, "Consequences");
		Assert.Equal(new[] { "(Germany): will get the 'Anschluss - Annexation' event." }, Items(consequences));
		List<CWikiRun> fires = consequences.Blocks.Last().Paragraph!;
		Assert.Equal("Events it fires: Anschluss - Annexation.", Says(fires));
		Assert.Equal(new CWikiAddress?[] { CWikiEventPage.Address(1102) }, fires.Where(x => x.Link is not null).Select(x => x.Link).ToArray());

		CWikiPage annexation = wiki.Page(state, CWikiEventPage.Address(1102))!;
		List<CWikiRun> background = Section(annexation, "Background").Blocks.Single().Paragraph!;
		Assert.EndsWith("In the game's files it is fired by the event “Anschluss of Austria”.", Says(background));
		Assert.Equal(CWikiEventPage.Address(1101), background.Single(x => x.Link is not null).Link);
		Assert.True(CWikiEventPage.HasPage(r, 1102));
	}

	[Fact]
	public void A_variable_is_filled_only_where_the_record_gives_it_for_the_day_it_fired()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, CWikiEventPage.Address(1102))!;
		// The country, its adjective, the year and the province's owner that hour - Austria, though Germany's since; its
		// capital and FROM, which the record does not keep, as written.
		Assert.Equal("Germany (German) takes Wien from Austria in 1938; its capital $CAPITAL$, asked by $FROMCOUNTRY$.",
			Says(Section(page, "The event").Blocks.Single().Paragraph!));
		Assert.Equal("A player", page.Infobox.Single(row => row.Label == "Answered by").Value!.Single().Text);
		Assert.Equal("Wien", Says(page.Infobox.Single(row => row.Label == "Location").Value!));
		Assert.Equal("Germany gains 450.0 manpower.", Items(Section(page, "Consequences")).Single());

		// A province an event renamed since: its name then not known, so not filled.
		CWikiPage unrest = wiki.Page(state, CWikiEventPage.Address(1103))!;
		Assert.Equal("Rioting in $PROVINCENAME$.", Says(Section(unrest, "The event").Blocks.Single().Paragraph!));
	}

	[Fact]
	public void An_event_fired_again_and_again_has_a_table_of_its_firings_each_with_its_own_answer()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, CWikiEventPage.Address(5041))!;
		// Its title worded differently for its two countries: its variable as written.
		Assert.Equal("Surge of Volunteers in $COUNTRY$", page.Title);
		var info = page.Infobox.ToDictionary(row => row.Label, row => Says(row.Value!));
		Assert.Equal("four times", info["Fired"]);
		Assert.Equal("10 January 1936", info["First"]);
		Assert.Equal("2 January 1937", info["Last"]);
		Assert.Equal("Germany\nPoland", info["Countries"]);
		Assert.Equal("“Send them home” (2)\n“Welcome them” (1)", info["Outcome"]);
		Assert.Equal("Surge of Volunteers in $COUNTRY$ is an event that has fired four times since 10 January 1936, last on 2 January 1937, "
			+ "for Germany and Poland. The option most chosen was “Send them home” (twice).", Says(page.Lead));

		// A row a firing: the third answered after the fourth fired, while its window was open - its answer, by a record
		// that kept no one, and none for the fourth.
		CWikiTable table = Section(page, "Firings").Blocks.Single().Table!;
		Assert.Equal(15, table.Cap);
		Assert.Equal(new[] { "Date", "Country", "Choice", "Answered by" }, table.Columns.Select(c => c.Header));
		Assert.Equal(new[]
		{
			"10 Jan 1936|Germany|Send them home|The AI",
			"1 Feb 1936|Poland|Welcome them|A player",
			"1 Jan 1937|Germany|Send them home|–",
			"2 Jan 1937|Germany|–|–",
		}, table.Rows.Select(row => string.Join("|", row.Cells.Select(Says))));

		// Each option chosen, under its name, worded for the first that chose it.
		CWikiSection consequences = Section(page, "Consequences");
		Assert.Equal(new[] { "“Welcome them”, chosen once", "“Send them home”, chosen twice" },
			consequences.Blocks.Where(b => b.Subheading is not null).Select(b => b.Subheading));
		Assert.Equal(new[] { "As worded for Poland on 3 February 1936, the first time.", "As worded for Germany on 10 January 1936, the first time." },
			consequences.Blocks.Where(b => b.List is not null).Select(b => b.Note));
		var options = Section(page, "Options").Blocks.Single().List!.Items.Select(Says);
		Assert.Equal(new[] { "Welcome them — chosen once", "Send them home — chosen twice" }, options);
		// Fired for two countries: in both their categories, and the year it first fired in.
		Assert.Equal("Events of 1936 · Events of Germany · Events of Poland", Says(page.Categories));
	}

	[Fact]
	public void A_hidden_event_has_no_page_no_history_entry_no_search_result_and_no_category()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiRecord r = new(state, wiki.Words);
		// One option, its text its title; one option and no text; a title nothing localises.
		foreach (int id in new[] { 9001, 9002, 9003 })
		{
			Assert.False(CWikiEventPage.HasPage(r, id));
			Assert.Null(wiki.Page(state, CWikiEventPage.Address(id)));
		}
		Assert.True(CWikiEventPage.HasPage(r, 1103));

		Assert.DoesNotContain(wiki.Search(state, "whatever"), f => f.Address.Kind == EWikiKind.Event);
		Assert.DoesNotContain(wiki.Search(state, "buildings tech"), f => f.Address.Kind == EWikiKind.Event);
		Assert.Contains(wiki.Search(state, "surge of volunteers"), f => f.Address == CWikiEventPage.Address(5041));

		CWikiPage category = wiki.Page(state, new CWikiAddress(EWikiKind.Category, "events-1936"))!;
		var members = category.Sections.SelectMany(s => s.Blocks).Single(b => b.Table is not null).Table!.Rows.Select(row => Says(row.Cells[0])).ToList();
		Assert.Equal(new[] { "Surge of Volunteers in $COUNTRY$" }, members);

		CWikiPage germany = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		var entries = Section(germany, "History").Blocks.SelectMany(b => b.Fold!.Blocks).SelectMany(b => b.Timeline!.Entries).ToList();
		Assert.DoesNotContain(entries, e => Says(e.Runs).Contains("Whatever") || Says(e.Runs).Contains("buildings") || Says(e.Runs).Contains("EVTNAME"));
	}

	[Fact]
	public void A_countrys_history_has_a_short_line_an_event_linking_to_its_page()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage germany = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		var entries = Section(germany, "History").Blocks.SelectMany(b => b.Fold!.Blocks).SelectMany(b => b.Timeline!.Entries).ToList();

		// Worded for Germany, the choice after it, muted; its text the page's.
		CWikiEntry surge = entries.First(e => Says(e.Runs).StartsWith("Surge", StringComparison.Ordinal));
		Assert.Equal("Surge of Volunteers in Germany — Send them home", Says(surge.Runs));
		Assert.Equal(CWikiEventPage.Address(5041), surge.Runs[0].Link);
		Assert.True(surge.Runs[1].Muted);
		Assert.Null(surge.Detail);

		CWikiEntry annexation = entries.Single(e => Says(e.Runs) == "Anschluss - Annexation");
		Assert.Equal(CWikiEventPage.Address(1102), annexation.Runs.Single().Link);
	}
}
