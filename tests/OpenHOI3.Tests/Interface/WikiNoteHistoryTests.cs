using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Notes;
using OpenHOI3.Sim.Notes;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The player's pages kept and written out (<c>docs/mechanics/wiki.md</c>, section 8.1): revisions as saves make them, the
/// fifty kept, a rename and a talk emptied; the editor's own undo; and a page of the markup saved as a web page.
/// </summary>
public class WikiNoteHistoryTests
{
	private static readonly CWikiWords Words = new(key => key);

	[Fact]
	public void Each_save_that_changes_the_text_is_a_revision_and_fifty_are_kept()
	{
		var notes = new CPlayerNotes();
		const string page = "wiki://note/Plan";
		notes.Write(page, "Plan", "", true, 10);
		notes.Write(page, "Plan", "", true, 11);
		notes.Write(page, "Plan", "a", true, 12);
		Assert.Equal(new[] { (1, 10, ""), (2, 12, "a") }, notes.Revisions(page).Select(r => (r.Number, r.Day, r.Text)));
		for (int i = 0; i < 60; i++)
		{
			notes.Write(page, "Plan", "text " + i, true, 20 + i);
		}
		var kept = notes.Revisions(page);
		Assert.Equal(CPlayerNotes.MostRevisions, kept.Count);
		Assert.Equal(13, kept[0].Number);
		Assert.Equal(62, kept[^1].Number);
		Assert.Equal("text 59", kept[^1].Text);
		Assert.Equal(notes.Get(page)!.Text, kept[^1].Text);

		// Renamed, the revisions go with it; a talk emptied goes with its own.
		Assert.True(notes.Rename(page, "wiki://note/Other", "Other", 90));
		Assert.Equal(CPlayerNotes.MostRevisions, notes.Revisions("wiki://note/Other").Count);
		Assert.Empty(notes.Revisions(page));
		notes.Write("wiki://battle/1", "Battle", "x", false, 1);
		notes.Write("wiki://battle/1", "Battle", "", false, 2);
		Assert.Empty(notes.Revisions("wiki://battle/1"));
		notes.Write("wiki://battle/1", "Battle", "y", false, 3);
		Assert.Equal((1, "y"), notes.Revisions("wiki://battle/1").Select(r => (r.Number, r.Text)).Single());
	}

	[Fact]
	public void A_note_loaded_without_revisions_is_its_own_first()
	{
		var notes = new CPlayerNotes();
		notes.Load(new CPlayerNote("wiki://note/Old", "Old", "plain\ntext", true, 700, 4));
		Assert.Equal((1, 700, "plain\ntext"), notes.Revisions("wiki://note/Old").Select(r => (r.Number, r.Day, r.Text)).Single());
		notes.Write("wiki://note/Old", "Old", "new", true, 710);
		Assert.Equal(new[] { 1, 2 }, notes.Revisions("wiki://note/Old").Select(r => r.Number));
	}

	[Fact]
	public void The_editors_undo_takes_typing_as_a_step_until_it_pauses_and_each_insertion_as_one()
	{
		var draft = new CWikiNoteDraft("k", CWikiNotes.Article("Plan"), "Start");
		Assert.False(draft.Changed);
		draft.Typed("Start.", 1000);
		draft.Typed("Start. A", 1500);
		draft.Typed("Start. AB", 1900);
		// A pause of more than a second: the next is a step of its own.
		draft.Typed("Start. ABC", 3500);
		int caret = draft.Wrap(7, 9, "'''", "'''");
		Assert.Equal("Start. '''AB'''C", draft.Text);
		Assert.Equal(12, caret);
		Assert.Equal(7, draft.Wrap(0, 0, "''", "''", "words"));
		Assert.Equal("''words''Start. '''AB'''C", draft.Text);

		Assert.True(draft.Undo());
		Assert.Equal("Start. '''AB'''C", draft.Text);
		Assert.True(draft.Undo());
		Assert.Equal("Start. ABC", draft.Text);
		Assert.True(draft.Undo());
		Assert.Equal("Start. AB", draft.Text);
		Assert.True(draft.Undo());
		Assert.Equal("Start", draft.Text);
		Assert.False(draft.Undo());
		Assert.True(draft.Redo());
		Assert.Equal("Start. AB", draft.Text);
		// Typing after an undo forgets what was undone.
		draft.Typed("Start. ABX", 9000);
		Assert.False(draft.CanRedo);
		Assert.True(draft.Changed);
		draft.MarkSaved();
		Assert.False(draft.Changed);
	}

	[Fact]
	public void A_page_of_the_markup_saved_as_a_web_page()
	{
		var notes = new CPlayerNotes();
		var source = new CWikiTextSource(Words, notes, 1000);
		CWikiPage page = CWikiText.Build(CWikiNotes.Article("Plan"), "Plan", "Your notes", new List<CWikiRun>(),
			"''Lead'' in '''bold'''.\n== Moves ==\n* one\n** one a\n# first\n----\n{|\n! A !! B\n|-\n| 1 || x\n|}\n{{nope}} and [[Missing]]", source);
		string html = new CWikiHtml(Words, _ => null).Write(page, "1 May 1940");
		Assert.Contains("<i>Lead</i> in <b>bold</b>.", html);
		Assert.Contains("<h2 id=\"s1\">Moves</h2>", html);
		Assert.Contains("<ul>\n<li>one<ul>\n<li>one a</li></ul>\n</li></ul>\n<ol>\n<li>first</li></ol>\n", html);
		Assert.Contains("<hr>", html);
		Assert.Contains("<th>A</th>", html.Replace(" class=\"figure\"", "", StringComparison.Ordinal));
		// With nothing to pull from, a template is its source, muted; a link to nothing is red, why on hover.
		Assert.Contains("<span class=\"muted\">{{nope}}</span>", html);
		Assert.Contains("<span class=\"broken\" title=\"You have no article of this name.\">[[Missing]]</span>", html);

		// A section with no heading writes none, and is not in the contents.
		CWikiPage headless = CWikiText.Build(CWikiNotes.Article("Plan"), "Plan", "Your notes", new List<CWikiRun>(), "* item\n== One ==\nx\n== Two ==\ny", source);
		string written = new CWikiHtml(Words, _ => null).Write(headless, "1 May 1940");
		Assert.DoesNotContain("<h2 id=\"s1\">", written);
		Assert.Contains("<span class=\"toc-number\">1</span>One", written);
	}
}
