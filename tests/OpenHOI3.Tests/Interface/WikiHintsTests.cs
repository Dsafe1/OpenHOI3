using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Notes;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The texts behind a "[?]" (<c>docs/mechanics/wiki.md</c>, section 4, <i>Notes and hints</i>): a section's, a block's and a
/// run's hint found in page and numbered among the parts that open, written in a saved page as a footnote's marker with
/// the list of notes at the foot, a section's second rule joined to its first, and the player's <c>{{note|…}}</c>.
/// </summary>
public class WikiHintsTests
{
	private static readonly CWikiWords Words = new(key => key);

	/// <summary>A page with a hint beside a heading, one on a table, and one after a figure in the lead; and a printed note.</summary>
	private static (CWikiPage Page, CWikiSection Section, CWikiBlock Block, CWikiRun Run) Page()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Battle, "7"), "Battle of Kiev");
		var run = new CWikiRun("66 men") { Hint = "A point of a brigade's strength is a hundred men." };
		page.Lead.Add(CWikiRun.Plain("The Italians lost "));
		page.Lead.Add(run);
		page.Lead.Add(CWikiRun.Plain("."));
		var section = new CWikiSection("Result");
		section.Text(new List<CWikiRun> { CWikiRun.Plain("The victory is graded close.") });
		section.Explain("A land battle's victory is graded by the first rule that holds.");
		page.Statistics.Add(section);
		var table = new CWikiTable();
		table.Columns.Add(("Unit", false));
		table.Rows.Add((new List<List<CWikiRun>> { new() { CWikiRun.Plain("19a Divisione") } }, false));
		var block = new CWikiBlock { Table = table, Hint = "Inflicted: the men the enemy lost to the unit's fire.", Note = "The first 25 by when they came." };
		var box = new CWikiSection("Box score");
		box.Blocks.Add(block);
		page.Trivia.Add(box);
		return (page, section, block, run);
	}

	[Fact]
	public void A_hint_is_found_in_page_and_its_holder_is_a_part_that_opens()
	{
		(CWikiPage page, CWikiSection section, CWikiBlock block, CWikiRun run) = Page();
		CWikiFindMatch men = Assert.Single(CWikiFind.Find(page, "hundred men"));
		Assert.Equal(EWikiFindIn.Hint, men.In);
		Assert.Same(run, men.Holder);
		CWikiFindMatch rule = Assert.Single(CWikiFind.Find(page, "first rule"));
		Assert.Same(section, rule.Holder);
		Assert.Equal(EWikiFindIn.Hint, rule.In);
		// A block's hint, drawn pinned before its printed note, is found before it.
		List<CWikiFindMatch> both = CWikiFind.Find(page, "the ");
		Assert.True(both.FindIndex(m => m.Holder == block && m.In == EWikiFindIn.Hint) < both.FindIndex(m => m.Holder == block && m.In == EWikiFindIn.Note));

		Dictionary<object, int> parts = CWikiFind.Parts(page);
		Assert.True(parts.ContainsKey(run) && parts.ContainsKey(section) && parts.ContainsKey(block));
		// In the order find walks the page: the lead, the statistics, the trivia.
		Assert.True(parts[run] < parts[section] && parts[section] < parts[block]);
	}

	[Fact]
	public void A_sections_second_rule_is_a_paragraph_after_its_first_and_none_is_no_hint()
	{
		var section = new CWikiSection("Strength");
		section.Explain(null).Explain("");
		Assert.Null(section.Hint);
		section.Explain("On the first of each month.").Explain("Shaded: the battles it lost strength in.");
		Assert.Equal("On the first of each month.\n\nShaded: the battles it lost strength in.", section.Hint);
	}

	[Fact]
	public void A_saved_page_writes_each_hint_as_a_footnote_with_its_text_on_hover_and_in_the_notes_at_the_foot()
	{
		(CWikiPage page, _, _, _) = Page();
		page.Statistics[0].Explain("Men <& \"them\">.");
		string html = new CWikiHtml(Words, _ => null).Write(page, "1 October 1939");
		// Three markers, numbered in the order written - the lead's, the heading's, the table's - each linking to its note.
		Assert.Contains("66 men<sup class=\"hint\" id=\"hint-ref-1\"><a href=\"#hint-1\" title=\"A point of a brigade&#39;s strength is a hundred men.\">[?]</a></sup>", html);
		Assert.Contains("Result<sup class=\"hint\" id=\"hint-ref-2\">", html);
		Assert.Contains("title=\"A land battle&#39;s victory is graded by the first rule that holds.\n\nMen &lt;&amp; &quot;them&quot;&gt;.\"", html);
		Assert.Contains("<div class=\"hint-at\"><sup class=\"hint\" id=\"hint-ref-3\">", html);
		// The notes at the foot, before the categories, each linking back; the printed note stays as it was.
		int notes = html.IndexOf("<h2 id=\"notes\">Notes</h2>", System.StringComparison.Ordinal);
		Assert.True(notes > html.IndexOf("Box score", System.StringComparison.Ordinal));
		Assert.True(notes < html.IndexOf("<div class=\"saved\">", System.StringComparison.Ordinal));
		Assert.Contains("<li id=\"hint-3\"><a href=\"#hint-ref-3\">^</a> Inflicted: the men the enemy lost to the unit&#39;s fire.</li>", html);
		Assert.Contains("<li id=\"hint-2\"><a href=\"#hint-ref-2\">^</a> A land battle&#39;s victory is graded by the first rule that holds.<br><br>Men &lt;&amp;", html);
		Assert.Contains("<div class=\"note\">The first 25 by when they came.</div>", html);
		Assert.DoesNotContain("<div class=\"note\">Inflicted", html);
	}

	[Fact]
	public void A_page_without_hints_has_no_notes_at_its_foot()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Battle, "8"), "Battle of Lodz");
		page.Lead.Add(CWikiRun.Plain("A battle."));
		string html = new CWikiHtml(Words, _ => null).Write(page, "1 October 1939");
		Assert.DoesNotContain("id=\"hint-ref-", html, System.StringComparison.Ordinal);
		Assert.DoesNotContain("id=\"notes\"", html, System.StringComparison.Ordinal);
	}

	[Fact]
	public void The_players_note_template_is_a_hint_where_it_is_written()
	{
		CWikiPage page = CWikiText.Build(CWikiNotes.Article("Plan"), "Plan", "Your notes", new List<CWikiRun>(),
			"The Germans lost 4,000 men{{note|Counted from the war's first day; [[wiki://war/1|the war]] as a whole.}} in the north{{efn|An aside}}. {{note|}}",
			new CWikiTextSource(Words, null, 1000));
		List<CWikiRun> lead = page.Lead;
		CWikiRun[] marks = lead.Where(r => r.Hint is not null).ToArray();
		Assert.Equal(2, marks.Length);
		// The text as typed, bars and all, behind a mark of no words of its own.
		Assert.Equal("Counted from the war's first day; [[wiki://war/1|the war]] as a whole.", marks[0].Hint);
		Assert.Equal("", marks[0].Text);
		Assert.Equal("An aside", marks[1].Hint);
		Assert.Equal("The Germans lost 4,000 men in the north. ", string.Concat(lead.Where(r => r.Broken is null).Select(r => r.Text)));
		// A note with nothing in it is red, with why.
		Assert.Equal("{{note|}}", Assert.Single(lead, r => r.Broken is not null).Text);
	}
}
