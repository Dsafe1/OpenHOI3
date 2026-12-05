using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Script;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A decision's page, <c>wiki://decision/anschluss</c> (<c>docs/mechanics/wiki.md</c>, section 4, <i>Decision</i>): its
/// infobox with the flag of the country that took it, lead, text and consequences as its script writes them; every taking
/// of one taken again, each with who took it where the record kept that; a decision with no title in words nowhere but
/// counted; the list of every decision taken; a country's section; and the links to it from the day's page, the country's
/// history, the event it fires and search.
/// </summary>
public class WikiDecisionTests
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
		"EVTNAME1101" => "Anschluss of Austria",
		"EVTDESC1101" => "Demands for the union of Austria and Germany increased.",
		"EVTOPTA1101" => "Accept",
		"EVTOPTB1101" => "Refuse",
		"anschluss_title" => "Anschluss of Austria",
		"anschluss_desc" => "Austria is a German land.\nIts people wish to join the Reich.",
		"volunteers_title" => "Call for Volunteers.",
		"old_one_title" => "An Old Decision",
		"ADD_MANPOWER_EFFECT" => "Gain $VALUE$ manpower.\n",
		"SPAWN_EVENT" => "will get the '$WHICH$' event.\n",
		_ => key,
	};

	private const string Script = @"
		country_event = {
			id = 1101
			is_triggered_only = yes
			title = ""EVTNAME1101""
			desc = ""EVTDESC1101""
			option = { name = ""EVTOPTA1101"" }
			option = { name = ""EVTOPTB1101"" }
		}";

	private static List<CEffect> Effects(string text)
	{
		CScriptContext context = ScriptFixture.Context();
		context.Names.AddCountry(Aus);
		context.Names.AddCountry(Pol);
		var effects = new List<CEffect>();
		CEffectReader.ReadInto(effects, ScriptFixture.Parse(text, context), context);
		return effects;
	}

	/// <summary>
	/// Germany, Austria and Poland; the Anschluss as an event and as the decision that fires it, under the same title; a
	/// major decision taken three times, by a person and the AI; a mod's bookkeeping with no title; one recorded before the
	/// record kept who took it; and a record of their takings written row by row.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World()
	{
		CScriptContext context = ScriptFixture.Context();
		context.Names.AddCountry(Aus);
		context.Names.AddCountry(Pol);
		var events = new List<CEvent>();
		CEventReader.ReadFile(ScriptFixture.Parse(Script, context), events, context);
		var anschluss = new CDecision("anschluss", EDecisionGroup.Diplomatic, "decisions/test.txt", 1);
		anschluss.Effects.AddRange(Effects("AUS = { country_event = 1101 }"));
		var volunteers = new CDecision("volunteers", EDecisionGroup.Diplomatic, "decisions/test.txt", 10) { Major = true };
		volunteers.Effects.AddRange(Effects("manpower = 10"));
		var bookkeeping = new CDecision("flag_bookkeeping", EDecisionGroup.Diplomatic, "decisions/test.txt", 20);
		var old = new CDecision("old_one", EDecisionGroup.Diplomatic, "decisions/test.txt", 30);
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Wien", isSea: false) { Owner = Aus, Controller = Aus },
				new CProvince(3, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Aus, Name = "Austria", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 3 },
			})
		{
			Events = events,
			Decisions = new[] { anschluss, volunteers, bookkeeping, old },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), aus = Of("AUS"), pol = Of("POL");
		// Written in time order, as the record keeps its rows.
		Row("decision", Hour(1936, 2, 1), ger, Of("volunteers"), (int)EDecisionTaker.Person);
		Row("decision", Hour(1936, 3, 1), ger, Of("flag_bookkeeping"), (int)EDecisionTaker.Ai);
		Row("decision", Hour(1936, 3, 2), ger, Of("flag_bookkeeping"), (int)EDecisionTaker.Ai);
		Row("decision", Hour(1936, 4, 1), ger, Of("old_one"));
		Row("decision", Hour(1936, 5, 1), pol, Of("volunteers"), (int)EDecisionTaker.Ai);
		Row("decision", Hour(1937, 1, 1), ger, Of("volunteers"), (int)EDecisionTaker.Ai);
		Row("decision", Hour(1938, 3, 12), ger, Of("anschluss"), (int)EDecisionTaker.Ai);
		Row("event", Hour(1938, 3, 12), aus, 1101, 0);
		Row("event_answer", Hour(1938, 3, 12), aus, 1101, 0, (int)EEventAnswerer.Ai);
		// Today: the end of 1938, the day pages up to it.
		state.SetClock(Hour(1938, 12, 31));
		return (state, new CWiki(Localise));
	}

	private static CWikiSection Section(CWikiPage page, string heading) => page.Sections.Single(s => s.Heading == heading);

	private static List<string> Items(CWikiSection section) => section.Blocks.Where(b => b.List is not null).SelectMany(b => b.List!.Items).Select(Says).ToList();

	private static List<string> Rows(CWikiTable table) => table.Rows.Select(row => string.Join("|", row.Cells.Select(Says))).ToList();

	[Fact]
	public void A_decisions_page_has_the_takers_flag_its_infobox_lead_text_and_what_it_did()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, CWikiAddress.Parse("wiki://decision/anschluss")!.Value)!;

		Assert.Equal("Anschluss of Austria", page.Title);
		Assert.Equal("GER", page.InfoboxFlag);
		var info = page.Infobox.ToDictionary(row => row.Label, row => Says(row.Value!));
		Assert.Equal("12 March 1938", info["Taken"]);
		Assert.Equal("Germany", info["Country"]);
		Assert.Equal("The AI", info["Taken by"]);
		Assert.Equal("Anschluss of Austria was a decision taken by Germany, run by the AI, on 12 March 1938.", Says(page.Lead));

		Assert.Equal(new[] { "Austria is a German land.", "Its people wish to join the Reich." },
			Section(page, "The decision").Blocks.Select(b => Says(b.Paragraph!)));
		CWikiSection consequences = Section(page, "Consequences");
		Assert.Equal(new[] { "(Austria): will get the 'Anschluss of Austria' event." }, Items(consequences));
		List<CWikiRun> fires = consequences.Blocks.Last().Paragraph!;
		Assert.Equal("Events it fires: Anschluss of Austria.", Says(fires));
		Assert.Equal(CWikiEventPage.Address(1101), fires.Single(x => x.Link is not null).Link);
		Assert.DoesNotContain(page.Sections, s => s.Heading == "Times taken");
		Assert.Equal("Decisions of 1938 · Decisions of Germany", Says(page.Categories));
	}

	[Fact]
	public void A_decision_taken_again_and_again_has_a_table_of_its_takings_each_with_who_took_it()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiRecord r = new(state, wiki.Words);
		CWikiPage page = wiki.Page(state, CWikiDecisionPage.Address("volunteers"))!;
		// Its title without the full stop its file ends it with.
		Assert.Equal("Call for Volunteers", page.Title);
		var info = page.Infobox.ToDictionary(row => row.Label, row => Says(row.Value!));
		Assert.Equal("three times", info["Taken"]);
		Assert.Equal("1 February 1936", info["First"]);
		Assert.Equal("1 January 1937", info["Last"]);
		Assert.Equal("Germany\nPoland", info["Countries"]);
		Assert.False(info.ContainsKey("Taken by"));
		Assert.Equal($"Call for Volunteers is a decision that has been taken three times since {wiki.Words.Date(r.Began)}, by Germany and Poland, "
			+ "first on 1 February 1936 and last on 1 January 1937. A player took it once, the AI twice. "
			+ "It is a major decision, which the game announces to every country when it is taken.", Says(page.Lead));

		CWikiTable table = Section(page, "Times taken").Blocks.Single().Table!;
		Assert.Equal(new[] { "Date", "Country", "Taken by" }, table.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "1 Feb 1936|Germany|A player", "1 May 1936|Poland|The AI", "1 Jan 1937|Germany|The AI" }, Rows(table));
		// Worded for the first that took it.
		CWikiBlock effects = Section(page, "Consequences").Blocks.Single(b => b.List is not null);
		Assert.Equal(new[] { "Germany gains 10.0 manpower." }, effects.List!.Items.Select(Says));
		Assert.Equal("As worded for Germany on 1 February 1936, the first time.", effects.Note);
	}

	[Fact]
	public void A_decision_recorded_before_who_was_kept_says_nothing_of_who_took_it()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, CWikiDecisionPage.Address("old_one"))!;
		Assert.Equal("An Old Decision was a decision taken by Germany on 1 April 1936.", Says(page.Lead));
		Assert.DoesNotContain(page.Infobox, row => row.Label == "Taken by");
	}

	[Fact]
	public void A_decision_with_no_title_has_no_page_and_is_counted_where_decisions_are_listed()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiRecord r = new(state, wiki.Words);
		Assert.False(CWikiDecisionPage.HasPage(r, "flag_bookkeeping"));
		Assert.Null(wiki.Page(state, CWikiDecisionPage.Address("flag_bookkeeping")));
		Assert.Null(wiki.Page(state, CWikiDecisionPage.Address("no_such_decision")));
		Assert.DoesNotContain(wiki.Search(state, "flag_bookkeeping"), f => f.Address.Kind == EWikiKind.Decision);

		CWikiPage list = wiki.Page(state, CWikiAddress.Parse("wiki://decisions")!.Value)!;
		Assert.Equal("List of decisions taken", list.Title);
		Assert.StartsWith("The decisions with a title that countries have taken since ", Says(list.Lead));
		Assert.EndsWith(": three decisions, taken five times in all. Each links to its page.", Says(list.Lead));
		CWikiSection section = Section(list, "Decisions");
		CWikiTable table = section.Blocks.Single(b => b.Table is not null).Table!;
		Assert.True(table.Sortable);
		Assert.Equal(new[] { "Decision", "Country", "First taken", "Last taken", "Times", "Major" }, table.Columns.Select(c => c.Header));
		Assert.Equal(new[]
		{
			"Call for Volunteers|two countries|1 Feb 1936|1 Jan 1937|3|Yes",
			"An Old Decision|Germany|1 Apr 1936|1 Apr 1936|1|–",
			"Anschluss of Austria|Germany|12 Mar 1938|12 Mar 1938|1|–",
		}, Rows(table));
		Assert.Equal(CWikiDecisionPage.Address("volunteers"), table.Rows[0].Cells[0].Single().Link);
		Assert.Equal("And one decision with no title, taken twice in all.", Says(section.Blocks.Last().Paragraph!));

		// The lists' index links to it.
		CWikiPage index = wiki.Page(state, new CWikiAddress(EWikiKind.Lists, ""))!;
		Assert.Contains(index.Sections.SelectMany(s => s.Blocks).Where(b => b.List is not null).SelectMany(b => b.List!.Items).SelectMany(i => i),
			run => run.Link == CWikiDecisionPage.ListAddress);
	}

	[Fact]
	public void A_countrys_page_has_a_section_of_its_decisions_and_its_history_links_to_their_pages()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage germany = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		CWikiSection section = Section(germany, "Decisions");
		CWikiTable table = section.Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal(new[] { "Decision", "First taken", "Times", "Taken by" }, table.Columns.Select(c => c.Header));
		Assert.Equal(new[]
		{
			"Call for Volunteers|1 Feb 1936|2|A player and the AI",
			"An Old Decision|1 Apr 1936|1|–",
			"Anschluss of Austria|12 Mar 1938|1|The AI",
		}, Rows(table));
		Assert.Contains(section.Blocks.Where(b => b.Paragraph is not null), b => Says(b.Paragraph!) == "And one decision with no title, taken twice in all.");

		var entries = Section(germany, "History").Blocks.SelectMany(b => b.Fold!.Blocks).SelectMany(b => b.Timeline!.Entries).ToList();
		CWikiEntry volunteers = entries.First(e => Says(e.Runs).StartsWith("Decision: Call", StringComparison.Ordinal));
		Assert.Equal(CWikiDecisionPage.Address("volunteers"), volunteers.Runs.Single(x => x.Link is not null).Link);
		Assert.DoesNotContain(entries, e => Says(e.Runs).Contains("flag_bookkeeping"));
	}

	[Fact]
	public void The_day_the_event_it_fires_and_search_lead_to_a_decisions_page()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage day = wiki.Page(state, CWikiAddress.Parse("wiki://day/1938-03-12")!.Value)!;
		var entries = day.Sections.SelectMany(s => s.Blocks).Where(b => b.Timeline is not null).SelectMany(b => b.Timeline!.Entries).ToList();
		CWikiEntry taken = entries.Single(e => Says(e.Runs).Contains("took the decision"));
		Assert.Equal("Germany took the decision “Anschluss of Austria”.", Says(taken.Runs));
		Assert.Contains(taken.Runs, x => x.Link == CWikiDecisionPage.Address("anschluss"));

		CWikiPage fired = wiki.Page(state, CWikiEventPage.Address(1101))!;
		List<CWikiRun> background = Section(fired, "Background").Blocks.Single().Paragraph!;
		Assert.EndsWith("In the game's files it is fired by the decision “Anschluss of Austria”.", Says(background));
		Assert.Equal(CWikiDecisionPage.Address("anschluss"), background.Single(x => x.Link is not null).Link);

		// The event and the decision share a title: the name leads to the page that tells them apart.
		var found = wiki.Search(state, "anschluss of austria");
		Assert.Contains(found, f => f.Address == CWikiDecisionPage.Address("anschluss"));
		Assert.Contains(found, f => f.Address.Kind == EWikiKind.Disambiguation);
		CWikiPage apart = wiki.Page(state, new CWikiAddress(EWikiKind.Disambiguation, "Anschluss of Austria"))!;
		string told = string.Join("\n", apart.Sections.SelectMany(s => s.Blocks).Where(b => b.List is not null).SelectMany(b => b.List!.Items).Select(Says));
		Assert.Contains("a decision of Germany, 1938", told);
		Assert.Contains("an event of Austria, 1938", told);

		CWikiPage category = wiki.Page(state, new CWikiAddress(EWikiKind.Category, "decisions-1936"))!;
		var members = category.Sections.SelectMany(s => s.Blocks).Single(b => b.Table is not null).Table!.Rows.Select(row => Says(row.Cells[0])).ToList();
		Assert.Equal(new[] { "Call for Volunteers", "An Old Decision" }, members);
	}
}
