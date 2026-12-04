using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The player's own notes in the Wiki (<c>docs/mechanics/wiki.md</c>, section 8): the text and its links, a talk page, an
/// article, the category, the main page's box, the search, and a saved page.
/// </summary>
public class WikiNotesTests
{
	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"GER_ADJ" => "German",
		_ => key,
	};

	private static (CGameState State, CWiki Wiki) Game()
	{
		var state = new CGameState(new CDate(1940, 5, 10),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Sedan", isSea: false) { Owner = new CCountryTag("GER"), Controller = new CCountryTag("GER") } },
			new[] { new CCountry { Tag = new CCountryTag("GER"), Name = "Germany", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		state.Playthrough.RunHour(state, state.Date);
		return (state, new CWiki(Localise));
	}

	private static string Text(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	[Fact]
	public void An_address_in_the_text_is_a_link_and_an_articles_name_may_hold_spaces()
	{
		var (state, _) = Game();
		state.Notes.Write("wiki://note/Plan Gelb", "Plan Gelb", "", true, 0);
		var paragraphs = CWikiNotes.Paragraphs("See wiki://country/GER, then (wiki://note/plan gelb).\n\n  \nxwiki://country/GER and wiki://nothing/here stay words.",
			state.Notes);

		Assert.Equal(2, paragraphs.Count);
		Assert.Equal(new[] { "See ", "wiki://country/GER", ", then (", "wiki://note/plan gelb", ")." }, paragraphs[0].Select(r => r.Text));
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER"), paragraphs[0][1].Link);
		Assert.Equal(new CWikiAddress(EWikiKind.Note, "plan gelb"), paragraphs[0][3].Link);
		Assert.All(paragraphs[1], run => Assert.Null(run.Link));
	}

	[Fact]
	public void The_addresses_of_notes_are_read_and_a_talk_names_its_page()
	{
		Assert.Equal(new CWikiAddress(EWikiKind.Note, "Plan Gelb"), CWikiAddress.Parse("wiki://note/Plan%20Gelb"));
		CWikiAddress talk = CWikiAddress.Parse("wiki://talk/battle/12")!.Value;
		Assert.Equal(new CWikiAddress(EWikiKind.Talk, "battle/12"), talk);
		Assert.Equal(new CWikiAddress(EWikiKind.Battle, "12"), CWikiNotes.Subject(talk));
		Assert.Equal(talk, CWikiNotes.TalkOf(new CWikiAddress(EWikiKind.Battle, "12")));
		// No talk of a search, of a note or of a talk.
		Assert.Null(CWikiNotes.Subject(new CWikiAddress(EWikiKind.Talk, "note/Plan")));
		Assert.Null(CWikiNotes.Subject(new CWikiAddress(EWikiKind.Talk, "search/berlin")));
	}

	[Fact]
	public void A_talk_page_is_marked_as_the_players_and_one_with_nothing_yet_takes_its_pages_title()
	{
		var (state, wiki) = Game();
		CWikiAddress talk = CWikiNotes.TalkOf(new CWikiAddress(EWikiKind.Country, "GER"));
		CWikiPage empty = wiki.Page(state, talk)!;
		Assert.Equal("Talk:Germany", empty.Title);
		Assert.Equal("Your notes", empty.Kind);
		Assert.Equal("You have written nothing here yet.", Text(empty.Lead));

		state.Notes.Write("wiki://country/GER", "Germany", "Watch the Ardennes.", false, state.Date.DayNumber);
		CWikiPage page = wiki.Page(state, talk)!;
		Assert.Equal("Watch the Ardennes.", Text(page.Lead));
		Assert.StartsWith("Your own notes on Germany, kept in this save; not part of the Wiki's record. Last written on 10 May 1940.", Text(page.From));
		Assert.Equal("Your notes", Text(page.Categories));
		// A page that is not there has no talk.
		Assert.Null(wiki.Page(state, CWikiNotes.TalkOf(new CWikiAddress(EWikiKind.Battle, "999"))));
	}

	[Fact]
	public void An_article_is_found_in_search_in_its_category_and_on_the_main_page()
	{
		var (state, wiki) = Game();
		int day = state.Date.DayNumber;
		state.Notes.Write("wiki://country/GER", "Germany", "Notes on Germany.", false, day - 2);
		var before = wiki.Search(state, "plan");
		state.Notes.Write("wiki://note/War plan", "War plan", "Through the Ardennes.\nThen the coast.", true, day);

		CWikiPage article = wiki.Page(state, CWikiAddress.Parse("wiki://note/war%20plan")!.Value)!;
		Assert.Equal("War plan", article.Title);
		Assert.Equal("Your notes", article.Kind);
		Assert.Equal("Through the Ardennes.\nThen the coast.", Text(article.Lead));
		Assert.Null(wiki.Page(state, CWikiNotes.Article("Nothing")));

		// The search's index is made again once a note changes.
		Assert.DoesNotContain(before, f => f.Address.Kind == EWikiKind.Note);
		var found = wiki.Search(state, "war plan");
		Assert.Equal((CWikiNotes.Article("War plan"), "War plan", "Your article, 10 May 1940"), found[0]);
		Assert.Contains(wiki.Search(state, "your notes"), f => f.Address == CWikiNotes.Category && f.Kind == "Category, two pages");

		CWikiPage category = wiki.Page(state, CWikiNotes.Category)!;
		Assert.Equal("Your notes", category.Title);
		var rows = category.Sections[0].Blocks[0].Table!.Rows;
		Assert.Equal(new[] { "War plan", "Talk:Germany" }, rows.Select(r => Text(r.Cells[0])));
		Assert.Equal(CWikiNotes.TalkOf(new CWikiAddress(EWikiKind.Country, "GER")), rows[1].Cells[0][0].Link);
		Assert.Equal("8 May 1940", Text(rows[1].Cells[2]));

		CWikiPage main = wiki.Page(state, CWikiAddress.Main, "GER")!;
		CWikiSection box = main.Sections.Single(s => s.Heading == "Your notes");
		var entries = box.Blocks[0].Timeline!.Entries;
		Assert.Equal(new[] { "War plan", "Notes on Germany" }, entries.Select(e => Text(e.Runs)));
		Assert.Equal("10 May 1940", entries[0].When);
		Assert.Equal("All your notes (2)", Text(box.Blocks[1].Paragraph!));
	}

	[Fact]
	public void The_main_page_has_no_box_without_notes()
	{
		var (state, wiki) = Game();
		Assert.DoesNotContain(wiki.Page(state, CWikiAddress.Main, "GER")!.Sections, s => s.Heading == "Your notes");
	}

	[Fact]
	public void A_saved_page_ends_with_the_players_notes_in_a_box_of_their_own()
	{
		var (state, wiki) = Game();
		var country = new CWikiAddress(EWikiKind.Country, "GER");
		Assert.Null(CWikiNotes.TalkSection(wiki.Words, state.Notes, country));
		state.Notes.Write("wiki://country/GER", "Germany", "Watch <the> Ardennes: wiki://country/GER", false, state.Date.DayNumber);
		CWikiSection talk = CWikiNotes.TalkSection(wiki.Words, state.Notes, country)!;
		var html = new CWikiHtml(wiki.Words, _ => null) { Talk = talk }.Write(wiki.Page(state, country)!, "10 May 1940");
		int at = html.IndexOf("<div class=\"talk\"", StringComparison.Ordinal);
		Assert.True(at > 0 && at < html.IndexOf("<div class=\"saved\">", StringComparison.Ordinal));
		Assert.Contains("<h2 id=\"talk\">Your notes</h2>", html);
		Assert.Contains("Your own notes on this page, last written on 10 May 1940; not part of the Wiki's record.", html.Replace("&#39;", "'"));
		Assert.Contains("Watch &lt;the&gt; Ardennes", html);
		Assert.DoesNotContain("<div class=\"talk\"", new CWikiHtml(wiki.Words, _ => null).Write(wiki.Page(state, country)!, "10 May 1940"));
	}
}
