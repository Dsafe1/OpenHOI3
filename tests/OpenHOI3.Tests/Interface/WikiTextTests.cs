using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Notes;
using OpenHOI3.Sim.Notes;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The markup of the player's pages read into the page model (<c>docs/mechanics/wiki.md</c>, section 8.1,
/// <see cref="CWikiText"/>): each construct, what nests in what, and what is broken shown as typed in red - never thrown.
/// </summary>
public class WikiTextTests
{
	private static readonly CWikiWords Words = new(key => key);
	private static readonly CWikiAddress Here = CWikiNotes.Article("Plan");

	private static CWikiPage Read(string text, CPlayerNotes? notes = null) =>
		CWikiText.Build(Here, "Plan", "Your notes", new List<CWikiRun>(), text, new CWikiTextSource(Words, notes, 1000));

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	[Fact]
	public void A_line_is_a_paragraph_and_the_lead_ends_at_the_first_heading()
	{
		CWikiPage page = Read("The plan.\nIts second line.\n\n== Opening ==\nFirst move.\n\n=== Feint ===\nIn the north.\n==== Detail ====\nSmall.");
		Assert.Equal("The plan.\nIts second line.", Says(page.Lead));
		CWikiSection opening = Assert.Single(page.Sections);
		Assert.Equal("Opening", opening.Heading);
		Assert.Equal("First move.", Says(opening.Blocks[0].Paragraph!));
		Assert.Equal("Feint", opening.Blocks[1].Subheading);
		Assert.Equal("In the north.", Says(opening.Blocks[2].Paragraph!));
		CWikiRun detail = Assert.Single(opening.Blocks[3].Paragraph!);
		Assert.True(detail.Bold);
		Assert.Equal("Detail", detail.Text);
	}

	[Fact]
	public void Bold_and_italic_turn_on_and_off_and_a_mark_left_open_is_shown_in_red()
	{
		var runs = Read("Plain '''bold''' and ''italic'' and '''''both''''' and ''a '''nested''' one''.").Lead;
		Assert.Equal("Plain bold and italic and both and a nested one.", Says(runs));
		Assert.True(runs.Single(r => r.Text == "bold").Bold);
		Assert.True(runs.Single(r => r.Text == "italic").Italic);
		CWikiRun both = runs.Single(r => r.Text == "both");
		Assert.True(both.Bold && both.Italic);
		CWikiRun nested = runs.Single(r => r.Text == "nested");
		Assert.True(nested.Bold && nested.Italic);
		Assert.All(runs.Where(r => r.Text.Contains("Plain") || r.Text.Contains(" and ")), r => Assert.False(r.Bold));

		var open = Read("An '''open mark and ''one closed''.").Lead;
		CWikiRun broken = Assert.Single(open, r => r.Broken is not null);
		Assert.Equal("'''", broken.Text);
		Assert.True(open.Single(r => r.Text == "one closed").Italic);
		Assert.All(open, r => Assert.False(r.Bold));
	}

	[Fact]
	public void Links_name_a_page_or_an_article_and_what_names_nothing_is_red()
	{
		var notes = new CPlayerNotes();
		notes.Write("wiki://note/Alpine plan", "Alpine plan", "", true, 0);
		var runs = Read("See [[wiki://country/GER|the Reich]], [[Alpine plan]], [[alpine plan|the other plan]], [[wiki://war/1]] and [[No such plan]], "
			+ "[[wiki://nothing/1]] and [[wiki://note/Missing]]; also wiki://note/Alpine plan.", notes).Lead;
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER"), runs.Single(r => r.Text == "the Reich").Link);
		Assert.Equal(CWikiNotes.Article("Alpine plan"), runs.Single(r => r.Text == "Alpine plan" && r.Broken is null && r.Link == CWikiNotes.Article("Alpine plan")).Link);
		Assert.Equal(CWikiNotes.Article("Alpine plan"), runs.Single(r => r.Text == "the other plan").Link);
		// With no record to name it, a page's link reads as its address.
		Assert.Equal(new CWikiAddress(EWikiKind.War, "1"), runs.Single(r => r.Text == "wiki://war/1").Link);
		Assert.Equal(new[] { "[[No such plan]]", "[[wiki://nothing/1]]", "[[wiki://note/Missing]]" }, runs.Where(r => r.Broken is not null).Select(r => r.Text));
		Assert.All(runs.Where(r => r.Broken is not null), r => Assert.Null(r.Link));
		// The plain notes' bare address, an article's name with its space taken whole.
		Assert.Equal(new CWikiAddress(EWikiKind.Note, "Alpine plan"), runs.Last(r => r.Link is not null).Link);

		CWikiRun unclosed = Assert.Single(Read("A [[wiki://country/GER never closed").Lead, r => r.Broken is not null);
		Assert.Equal("[[wiki://country/GER never closed", unclosed.Text);
	}

	[Fact]
	public void A_category_link_puts_the_page_in_it_and_shows_nothing()
	{
		CWikiPage page = Read("Diary.[[Category:Campaign diaries]] [[category: Plans ]] [[:Category:Plans|plans]] [[Category:campaign DIARIES]]");
		Assert.Equal("Diary.  plans ", Says(page.Lead));
		Assert.Equal(CWikiNotes.PlayerCategory("Plans"), page.Lead.Single(r => r.Text == "plans").Link);
		Assert.Equal(new[] { "Campaign diaries", "Plans" }, CWikiText.Categories("[[Category:Campaign diaries]] [[category: Plans ]] [[:Category:Plans|plans]] [[Category:campaign DIARIES]]"));
		Assert.Equal("Campaign diaries", CWikiNotes.PlayerCategoryName(CWikiAddress.Parse("wiki://category/your-notes/Campaign%20diaries")!.Value));
	}

	[Fact]
	public void Lists_nest_and_number_at_each_depth()
	{
		CWikiPage page = Read("* one\n** one a\n** one b\n* two\n# first\n## first a\n# second\n*# mixed\n**** too deep");
		CWikiList list = page.Sections.Single().Blocks.Single().List!;
		Assert.Equal(new[] { "one", "one a", "one b", "two", "first", "first a", "second", "mixed", "too deep" },
			list.Items.Select(i => Says(i.Where(r => r.Broken is null)).Trim()));
		Assert.Equal(new[] { 0, 1, 1, 0, 0, 1, 0, 1, 2 }, list.Depths);
		Assert.Equal(new[] { "•", "•", "•", "•", "1.", "1.", "2.", "1.", "•" }, Enumerable.Range(0, list.Items.Count).Select(list.Marker));
		Assert.Equal("****", list.Items[^1].First(r => r.Broken is not null).Text);
		// A list before the first heading opens a section with none, which the lead does not take.
		Assert.Equal("", page.Sections.Single().Heading);
		Assert.Empty(page.Lead);
	}

	[Fact]
	public void A_table_has_its_columns_figures_set_right_and_sorts_where_asked()
	{
		CWikiPage page = Read("{| class=\"wikitable sortable\"\n|+ Losses by front\n! Front !! Men\n|-\n| [[wiki://country/GER|North]] || 1,200\n|-\n| South\n| 300\n|}\nAfter.");
		CWikiBlock block = page.Sections.Single().Blocks[0];
		CWikiTable table = block.Table!;
		Assert.Equal(new[] { ("Front", false), ("Men", true) }, table.Columns);
		Assert.Equal(2, table.Rows.Count);
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER"), table.Rows[0].Cells[0][0].Link);
		Assert.Equal("300", Says(table.Rows[1].Cells[1]));
		Assert.True(table.Sortable);
		Assert.Equal((IComparable)1200m, table.Keys[0][1]);
		Assert.Equal("Losses by front", block.Note);
		Assert.Equal("After.", Says(page.Sections.Single().Blocks[1].Paragraph!));

		// A table left open ends with the text; one with no heading row has columns with none.
		CWikiTable open = Read("{|\n| a || b\n|-\n| c").Sections.Single().Blocks.Single().Table!;
		Assert.Equal(new[] { "", "" }, open.Columns.Select(c => c.Header));
		Assert.Equal(2, open.Rows.Count);
	}

	[Fact]
	public void A_rule_and_headings_that_are_none()
	{
		CWikiPage page = Read("Lead.\n----\n= Too big =\n===== Too small =====\n== Uneven ===");
		var blocks = page.Sections.Single().Blocks;
		Assert.True(blocks[0].Rule);
		Assert.Equal(new[] { "= Too big =", "===== Too small =====", "== Uneven ===" }, blocks.Skip(1).Select(b => b.Paragraph!.Single().Text));
		Assert.All(blocks.Skip(1), b => Assert.NotNull(b.Paragraph!.Single().Broken));
	}

	[Fact]
	public void Templates_with_nothing_to_pull_from_are_their_source_and_one_never_closed_is_red()
	{
		CWikiPage page = Read("Lost {{figure|losses|GER|1941}} men.\n{{map|wiki://war/1|factions}}\nThen {{infobox country|GER and so on.");
		Assert.Equal("Lost {{figure|losses|GER|1941}} men.", Says(page.Lead.TakeWhile(r => r.Text != "\n")));
		Assert.True(page.Lead.Single(r => r.Text.StartsWith("{{figure", StringComparison.Ordinal)).Muted);
		CWikiRun open = Assert.Single(page.Lead, r => r.Broken is not null);
		Assert.Equal("{{infobox country|GER and so on.", open.Text);
		Assert.False(page.HasInfobox);
	}

	[Fact]
	public void Nothing_typed_throws()
	{
		string[] texts = { "", "\n\n", "'''", "''''''''", "[[", "]]", "{{", "}}", "{{}}", "{{|}}", "[[|]]", "{|", "|}", "{|\n|}", "* ", "#", "==", "====", "= =",
			"{{figure}}", "{{infobox}}", "[[Category:]]", "[[:]]", "{| \n|+\n!\n|-\n||\n|}", "wiki://", "wiki://note/", "''[[wiki://country/GER|''x'']]''" };
		foreach (string text in texts)
		{
			_ = Read(text);
		}
	}
}
