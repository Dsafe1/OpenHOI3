using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Notes;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The player's own notes in the Wiki (<c>docs/mechanics/wiki.md</c>, section 8): the talk of a page, <c>wiki://talk/</c>
/// and the page's address (<c>wiki://talk/battle/2206</c>), and the player's own articles, <c>wiki://note/</c> and a name.
/// Plain text, each <c>wiki://</c> address in it a link. Every page of them is marked as the player's own - "Your notes"
/// above its title and a line under it saying so - so that nothing the player wrote is ever read as the Wiki's.
/// </summary>
public static class CWikiNotes
{
	/// <summary>The category of every note: <c>wiki://category/your-notes</c>.</summary>
	public const string CategoryKey = "your-notes";

	/// <summary>The longest name an article may have.</summary>
	public const int LongestName = 80;

	/// <summary>How many notes the main page's box names, the last written first.</summary>
	public const int OnMainPage = 5;

	public static CWikiAddress Category => new(EWikiKind.Category, CategoryKey);

	/// <summary>An article's address by its name: <c>wiki://note/War plan</c>.</summary>
	public static CWikiAddress Article(string name) => new(EWikiKind.Note, name);

	/// <summary>The talk of a page: <c>wiki://talk/battle/2206</c>.</summary>
	public static CWikiAddress TalkOf(CWikiAddress page) => new(EWikiKind.Talk, page.ToString()[CWikiAddress.Scheme.Length..]);

	/// <summary>The page a talk address is the talk of; null where it names none that may have talk.</summary>
	public static CWikiAddress? Subject(CWikiAddress talk) =>
		talk.Kind == EWikiKind.Talk && CWikiAddress.Parse(talk.Id) is { } page && HasTalk(page) ? page : null;

	/// <summary>
	/// Whether a page has a talk page: every page of the Wiki's own, and not a search, a talk, a note, a redirect, a
	/// disambiguation or the category of the notes themselves.
	/// </summary>
	public static bool HasTalk(CWikiAddress page) =>
		page.Kind is not (EWikiKind.Talk or EWikiKind.Note or EWikiKind.Search or EWikiKind.Redirect or EWikiKind.Disambiguation or EWikiKind.History or EWikiKind.Compare)
		&& !(page.Kind == EWikiKind.Category && string.Equals(page.Id, CategoryKey, StringComparison.OrdinalIgnoreCase));

	/// <summary>What a note is kept under: the address of the page it is the talk of, or of the article.</summary>
	public static string Key(CWikiAddress page) => page.ToString();

	/// <summary>The note a page of notes shows - a talk page's or an article's - or null where there is none yet.</summary>
	public static CPlayerNote? Of(CPlayerNotes notes, CWikiAddress address) => address.Kind switch
	{
		EWikiKind.Talk => Subject(address) is { } page ? notes.Get(Key(page)) : null,
		_ => notes.Get(Key(address)),
	};

	/// <summary>The address a note is read at: an article's own, or the talk page of the page it is kept under.</summary>
	public static CWikiAddress AddressOf(CPlayerNote note) =>
		note.Article ? Article(note.Title) : CWikiAddress.Parse(note.Page) is { } page ? TalkOf(page) : CWikiAddress.Main;

	/// <summary>
	/// Why a name will not do for an article, or null where it will: empty, too long, holding a slash or a line break, ending
	/// in @ and a date, or another article's already, case aside - <paramref name="renaming"/> the article's own name, which it may keep.
	/// </summary>
	public static string? NameProblem(CWikiWords w, CPlayerNotes notes, string name, string? renaming = null)
	{
		string trimmed = name.Trim();
		if (trimmed.Length == 0)
		{
			return w.Text("WIKI_NOTE_NAME_EMPTY", "Give the article a name.");
		}
		if (trimmed.Length > LongestName)
		{
			return w.Text("WIKI_NOTE_NAME_LONG", "A name may be at most $N$ letters long.", ("N", CWikiWords.Figure(LongestName)));
		}
		if (trimmed.IndexOfAny(new[] { '/', '\n', '\r', '\t' }) >= 0)
		{
			return w.Text("WIKI_NOTE_NAME_SLASH", "A name may not hold a slash.");
		}
		// "Diary@1940-05-10": an address would read the end as the day a page is shown as of (section 9), not as the name.
		if (System.Text.RegularExpressions.Regex.IsMatch(trimmed, @"@\d{4}-\d{1,2}-\d{1,2}$"))
		{
			return w.Text("WIKI_NOTE_NAME_DATED", "A name may not end in @ and a date, which an address reads as a past day.");
		}
		if (notes.Get(Key(Article(trimmed))) is not null && !string.Equals(trimmed, renaming, StringComparison.OrdinalIgnoreCase))
		{
			return w.Text("WIKI_NOTE_NAME_TAKEN", "You have an article of that name already.");
		}
		return null;
	}

	// ---- The text ----------------------------------------------------------------------------------------------------

	/// <summary>
	/// A note's text as paragraphs, a line each, the empty lines left out: plain text, each <c>wiki://</c> address in it a
	/// link reading as it was typed. An article's name may hold spaces, so after <c>wiki://note/</c> the longest name of an
	/// article the player has is taken, where one follows; any other address runs to the next space, without a stop or a
	/// bracket at its end. A word that names no page is left as words.
	/// </summary>
	public static List<List<CWikiRun>> Paragraphs(string text, CPlayerNotes? notes = null)
	{
		var names = notes?.All().Where(n => n.Article).Select(n => n.Title).OrderByDescending(n => n.Length).ToList() ?? new List<string>();
		var paragraphs = new List<List<CWikiRun>>();
		foreach (string line in text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
		{
			if (line.Trim().Length > 0)
			{
				paragraphs.Add(Runs(line.TrimEnd(), names));
			}
		}
		return paragraphs;
	}

	/// <summary>One line's runs: its words, and a link for each address in it.</summary>
	private static List<CWikiRun> Runs(string line, IReadOnlyList<string> names)
	{
		var runs = new List<CWikiRun>();
		int at = 0, plain = 0;
		while (at < line.Length)
		{
			int found = line.IndexOf(CWikiAddress.Scheme, at, StringComparison.OrdinalIgnoreCase);
			if (found < 0)
			{
				break;
			}
			// Only an address that begins a word: "xwiki://" is words.
			if (found > 0 && !char.IsWhiteSpace(line[found - 1]) && line[found - 1] is not ('(' or '[' or '"' or '\'' or '“'))
			{
				at = found + CWikiAddress.Scheme.Length;
				continue;
			}
			int end = AddressEnd(line, found, names);
			if (end > found && CWikiAddress.Parse(line[found..end]) is { } address)
			{
				if (found > plain)
				{
					runs.Add(CWikiRun.Plain(line[plain..found]));
				}
				runs.Add(new CWikiRun(line[found..end], address));
				plain = at = end;
			}
			else
			{
				at = found + CWikiAddress.Scheme.Length;
			}
		}
		if (plain < line.Length)
		{
			runs.Add(CWikiRun.Plain(line[plain..]));
		}
		return runs;
	}

	/// <summary>Where an address that begins at <paramref name="start"/> ends.</summary>
	private static int AddressEnd(string line, int start, IReadOnlyList<string> names)
	{
		const string note = CWikiAddress.Scheme + "note/";
		if (string.Compare(line, start, note, 0, note.Length, StringComparison.OrdinalIgnoreCase) == 0)
		{
			int from = start + note.Length;
			foreach (string name in names)
			{
				int end = from + name.Length;
				if (end <= line.Length && string.Compare(line, from, name, 0, name.Length, StringComparison.OrdinalIgnoreCase) == 0
					&& (end == line.Length || !char.IsLetterOrDigit(line[end])))
				{
					return end;
				}
			}
		}
		int stop = start;
		while (stop < line.Length && !char.IsWhiteSpace(line[stop]))
		{
			stop++;
		}
		while (stop > start && line[stop - 1] is '.' or ',' or ';' or ':' or '!' or '?' or ')' or ']' or '"' or '\'' or '”')
		{
			stop--;
		}
		return stop;
	}

	/// <summary>The paragraphs as one run of text, a line break between each: a page's lead, as the saved page writes it.</summary>
	private static List<CWikiRun> Joined(List<List<CWikiRun>> paragraphs)
	{
		var runs = new List<CWikiRun>();
		foreach (List<CWikiRun> paragraph in paragraphs)
		{
			if (runs.Count > 0)
			{
				runs.Add(CWikiRun.Plain("\n"));
			}
			runs.AddRange(paragraph);
		}
		return runs;
	}

	// ---- The pages ---------------------------------------------------------------------------------------------------

	/// <summary>The line every page of notes has above its title, and the one under it saying whose words they are.</summary>
	public static string Kind(CWikiWords w) => w.Text("WIKI_KIND_NOTES", "Your notes");

	private static List<CWikiRun> Whose(CWikiWords w, CPlayerNote? note, List<CWikiRun> what)
	{
		var runs = new List<CWikiRun>(what);
		if (note is not null)
		{
			runs.Add(CWikiRun.Plain(" " + w.Text("WIKI_NOTE_WRITTEN", "Last written on $DATE$.", ("DATE", w.Date(CDate.FromDayNumber(note.Day))))));
		}
		return runs;
	}

	/// <summary>
	/// An article of the player's, <c>wiki://note/</c> and its name: its text, under a line saying it is the player's own,
	/// in the category of the player's notes. Null where there is no article of that name.
	/// </summary>
	public static CWikiPage? ArticlePage(CWikiRecord r, string name)
	{
		CWikiWords w = r.Words;
		if (r.State.Notes.Get(Key(Article(name))) is not { Article: true } note)
		{
			return null;
		}
		var page = new CWikiPage(Article(note.Title), note.Title)
		{
			Kind = Kind(w),
			From = Whose(w, note, Plain(w.Text("WIKI_NOTE_FROM", "Your own article, written by you and kept in this save; not part of the Wiki's record."))),
		};
		page.Lead.AddRange(Joined(Paragraphs(note.Text, r.State.Notes)));
		page.Categories.Add(new CWikiRun(w.Text("WIKI_CAT_NOTES", "Your notes"), Category));
		return page;
	}

	/// <summary>
	/// The talk of a page, <c>wiki://talk/</c> and its address: "Talk:" and the page's title, a line saying the notes are the
	/// player's own, and the notes - none yet on a page nobody wrote on. <paramref name="subjectTitle"/> gives the title of
	/// a page with no notes, which nothing kept says; null where the address names no page that has talk, or no page.
	/// </summary>
	public static CWikiPage? TalkPage(CWikiRecord r, CWikiAddress talk, Func<CWikiAddress, string?> subjectTitle)
	{
		CWikiWords w = r.Words;
		if (Subject(talk) is not { } subject)
		{
			return null;
		}
		CPlayerNote? note = r.State.Notes.Get(Key(subject));
		if ((note?.Title ?? subjectTitle(subject)) is not { } title)
		{
			return null;
		}
		var page = new CWikiPage(TalkOf(subject), w.Text("WIKI_TALK_TITLE", "Talk:$TITLE$", ("TITLE", title)))
		{
			Kind = Kind(w),
			From = Whose(w, note, w.Runs("WIKI_TALK_FROM", "Your own notes on $PAGE$, kept in this save; not part of the Wiki's record.",
				("PAGE", new List<CWikiRun> { new(title, subject) }))),
		};
		if (note is not null)
		{
			page.Lead.AddRange(Joined(Paragraphs(note.Text, r.State.Notes)));
		}
		else
		{
			page.Lead.Add(new CWikiRun(w.Text("WIKI_TALK_EMPTY", "You have written nothing here yet."), Muted: true));
		}
		page.Categories.Add(new CWikiRun(w.Text("WIKI_CAT_NOTES", "Your notes"), Category));
		return page;
	}

	/// <summary>
	/// The category of the player's notes, <c>wiki://category/your-notes</c>: every article and every page with notes, the
	/// last written first, each with when.
	/// </summary>
	public static CWikiPage CategoryPage(CWikiRecord r)
	{
		CWikiWords w = r.Words;
		var notes = r.State.Notes.All().OrderByDescending(n => n.Order).ToList();
		var page = new CWikiPage(Category, w.Text("WIKI_CAT_NOTES", "Your notes"))
		{
			Kind = w.Text("WIKI_KIND_CATEGORY", "Category"),
			From = Plain(w.Text("WIKI_CAT_NOTES_FROM", "Your own notes, kept in this save; not part of the Wiki's record.")),
		};
		page.Lead.AddRange(Plain(w.Text("WIKI_CAT_SAYS_NOTES", "The articles you have written and the pages you have written notes on, the last written first.")
			+ " " + (notes.Count switch
			{
				0 => w.Text("WIKI_CAT_EMPTY", "No page is in it yet."),
				1 => w.Text("WIKI_CAT_ONE", "One page is in it."),
				_ => w.Text("WIKI_CAT_N", "$N$ pages are in it.", ("N", CWikiWords.Capital(w.Count(notes.Count)))),
			})));
		if (notes.Count > 0)
		{
			var table = new CWikiTable { Fit = true, Sortable = true };
			table.Columns.Add((w.Text("WIKI_COL_NAME", "Name"), false));
			table.Columns.Add((w.Text("WIKI_COL_NOTE_KIND", "Kind"), false));
			table.Columns.Add((w.Text("WIKI_COL_WRITTEN", "Last written"), false));
			foreach (CPlayerNote note in notes)
			{
				string name = note.Article ? note.Title : w.Text("WIKI_TALK_TITLE", "Talk:$TITLE$", ("TITLE", note.Title));
				table.Rows.Add((new List<List<CWikiRun>>
				{
					new() { new CWikiRun(name, AddressOf(note)) },
					Plain(note.Article ? w.Text("WIKI_NOTE_ARTICLE", "Article") : w.Text("WIKI_NOTE_TALK", "Talk")),
					Plain(w.ShortDate((long)note.Day * CGameState.HoursPerDay)),
				}, false));
				table.Keys.Add(new IComparable[] { name, note.Article ? 0 : 1, note.Order });
			}
			var section = new CWikiSection(w.Text("WIKI_CAT_PAGES", "Pages in this category"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>
	/// The main page's box of the player's notes, at the foot of its right column: the last few written, each with its day,
	/// and a link to them all. Nothing where there are none.
	/// </summary>
	public static void AddMainBox(CWikiRecord r, CWikiPage page)
	{
		CWikiWords w = r.Words;
		var notes = r.State.Notes.All();
		if (notes.Count == 0)
		{
			return;
		}
		var box = new CWikiSection(w.Text("WIKI_MAIN_NOTES", "Your notes"));
		var timeline = new CWikiTimeline();
		foreach (CPlayerNote note in notes.OrderByDescending(n => n.Order).Take(OnMainPage))
		{
			var link = new List<CWikiRun> { new(note.Title, AddressOf(note)) };
			timeline.Entries.Add(new CWikiEntry(w.ShortDate((long)note.Day * CGameState.HoursPerDay), note.Article ? link
				: w.Runs("WIKI_MAIN_NOTE_TALK", "Notes on $PAGE$", ("PAGE", link))));
		}
		box.Blocks.Add(new CWikiBlock { Timeline = timeline });
		box.Text(new List<CWikiRun> { new(w.Text("WIKI_MAIN_ALL_NOTES", "All your notes ($N$)", ("N", CWikiWords.Figure(notes.Count))), Category) });
		page.Sections.Add(box);
	}

	/// <summary>
	/// A page's notes as a saved page writes them, after everything of the Wiki's: a section headed "Your notes", a line
	/// saying they are the player's own, and the text. Null where the page has none, or is a page of notes itself.
	/// </summary>
	public static CWikiSection? TalkSection(CWikiWords w, CPlayerNotes notes, CWikiAddress page)
	{
		if (!HasTalk(page) || notes.Get(Key(page)) is not { } note || note.Article)
		{
			return null;
		}
		var section = new CWikiSection(w.Text("WIKI_KIND_NOTES", "Your notes"));
		section.Blocks.Add(new CWikiBlock
		{
			Note = w.Text("WIKI_TALK_SAVED", "Your own notes on this page, last written on $DATE$; not part of the Wiki's record.",
				("DATE", w.Date(CDate.FromDayNumber(note.Day)))),
		});
		foreach (List<CWikiRun> paragraph in Paragraphs(note.Text, notes))
		{
			section.Blocks.Add(new CWikiBlock { Paragraph = paragraph });
		}
		return section;
	}
}
