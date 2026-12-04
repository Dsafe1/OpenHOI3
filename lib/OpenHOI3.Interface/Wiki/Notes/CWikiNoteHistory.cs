using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Notes;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Notes;

/// <summary>
/// The revisions of a page of the player's notes (<c>docs/mechanics/wiki.md</c>, section 8.1): its history,
/// <c>wiki://history/note/War plan</c>; a revision as it read, <c>wiki://history/rev-3/note/War plan</c>; and two compared,
/// <c>wiki://compare/rev-2/rev-5/note/War plan</c> - the same for a page's talk, <c>…/talk/battle/2206</c>.
/// </summary>
public static class CWikiNoteHistory
{
	/// <summary>What a revision's number is written after in an address.</summary>
	public const string Mark = "rev-";

	/// <summary>A page of notes' address without its scheme: <c>note/War plan</c>.</summary>
	private static string Subject(CWikiAddress page) => page.Present.ToString()[CWikiAddress.Scheme.Length..];

	/// <summary>The history of a page of notes: <c>wiki://history/note/War plan</c>.</summary>
	public static CWikiAddress HistoryOf(CWikiAddress page) => new(EWikiKind.History, Subject(page));

	/// <summary>A revision of a page of notes as it read: <c>wiki://history/rev-3/note/War plan</c>.</summary>
	public static CWikiAddress RevisionOf(CWikiAddress page, int number) =>
		new(EWikiKind.History, Mark + number.ToString(CultureInfo.InvariantCulture) + "/" + Subject(page));

	/// <summary>Two revisions of a page of notes compared: <c>wiki://compare/rev-2/rev-5/note/War plan</c>.</summary>
	public static CWikiAddress CompareOf(CWikiAddress page, int from, int to) => new(EWikiKind.Compare,
		Mark + from.ToString(CultureInfo.InvariantCulture) + "/" + Mark + to.ToString(CultureInfo.InvariantCulture) + "/" + Subject(page));

	/// <summary>The page of notes a history's address is of - an article or a page's talk - or null for any other page's.</summary>
	public static CWikiAddress? Notes(string historyId) =>
		CWikiAddress.Parse(historyId) is { Kind: EWikiKind.Note or EWikiKind.Talk } page ? page.Present : null;

	/// <summary>The revision and the page of notes a history's address names, or null where it names none.</summary>
	public static (int Number, CWikiAddress Page)? Revision(string historyId)
	{
		if (!historyId.StartsWith(Mark, StringComparison.Ordinal))
		{
			return null;
		}
		int slash = historyId.IndexOf('/');
		return slash > Mark.Length && int.TryParse(historyId[Mark.Length..slash], NumberStyles.None, CultureInfo.InvariantCulture, out int number)
			&& number > 0 && Notes(historyId[(slash + 1)..]) is { } page ? (number, page) : null;
	}

	/// <summary>The two revisions, the earlier first, and the page of notes a comparison's address names; null where it names none.</summary>
	public static (int From, int To, CWikiAddress Page)? Compared(string compareId)
	{
		string[] parts = compareId.Split('/', 3);
		if (parts.Length < 3 || !parts[0].StartsWith(Mark, StringComparison.Ordinal) || !parts[1].StartsWith(Mark, StringComparison.Ordinal)
			|| !int.TryParse(parts[0][Mark.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out int from)
			|| !int.TryParse(parts[1][Mark.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out int to)
			|| from < 1 || to < 1 || Notes(parts[2]) is not { } page)
		{
			return null;
		}
		return from <= to ? (from, to, page) : (to, from, page);
	}

	/// <summary>The key a page of notes is kept under: an article's own address, a talk's the page it is of; null for none.</summary>
	public static string? KeyOf(CWikiAddress page) => page.Kind switch
	{
		EWikiKind.Note => CWikiNotes.Key(CWikiNotes.Article(page.Id)),
		EWikiKind.Talk when CWikiNotes.Subject(page) is { } subject => CWikiNotes.Key(subject),
		_ => null,
	};

	/// <summary>The address a page of notes is read at as it stands: an article's by its name as kept, a talk's own.</summary>
	private static CWikiAddress Current(CWikiAddress page, CPlayerNote note) => note.Article ? CWikiNotes.Article(note.Title) : page.Present;

	/// <summary>A revision's name in a list or a column: "Revision 3 (1 May 1940)".</summary>
	public static string Label(CWikiWords w, CPlayerRevision revision) => w.Text("WIKI_REVISION_LABEL", "Revision $N$ ($DATE$)",
		("N", revision.Number.ToString(CultureInfo.InvariantCulture)), ("DATE", w.Date(CDate.FromDayNumber(revision.Day))));

	/// <summary>
	/// The history of a page of notes: every revision kept, the latest first - its number, the day it was saved, its size and
	/// the change from the one before - each a link to the page as it read, and "prev" and "cur" to what changed. Null where
	/// the page has no notes.
	/// </summary>
	public static CWikiPage? HistoryPage(CWikiWords w, CPlayerNotes notes, CWikiAddress page, CDate today)
	{
		if (KeyOf(page) is not { } key || notes.Get(key) is not { } note)
		{
			return null;
		}
		var revisions = notes.Revisions(key);
		CWikiAddress current = Current(page, note);
		string title = note.Article ? note.Title : w.Text("WIKI_TALK_TITLE", "Talk:$TITLE$", ("TITLE", note.Title));
		var history = new CWikiPage(HistoryOf(current), w.Text("WIKI_HISTORY_TITLE", "$NAME$: Revision history", ("NAME", title)))
		{
			Kind = CWikiNotes.Kind(w),
			From = w.Runs("WIKI_NOTE_HISTORY_FROM", "Every revision of $PAGE$ you saved, the latest first; kept in this save, not part of the Wiki's record.",
				("PAGE", new List<CWikiRun> { new(title, current) })),
		};
		history.Lead.AddRange(Plain(w.Text("WIKI_NOTE_HISTORY_LEAD",
			"A revision shows the page as it read when it was saved, its figures as of that day; \"prev\" shows what it changed, \"cur\" what has changed since.")));
		if (revisions.Count > 0 && revisions[0].Number > 1)
		{
			history.Lead.AddRange(Plain(" " + w.Text("WIKI_NOTE_HISTORY_DROPPED", "Revisions before revision $N$ are not kept: a page keeps its last $MOST$.",
				("N", revisions[0].Number.ToString(CultureInfo.InvariantCulture)), ("MOST", CWikiWords.Figure(CPlayerNotes.MostRevisions)))));
		}
		var table = new CWikiTable { Fit = true };
		table.Columns.Add((w.Text("WIKI_COL_REVISION", "Revision"), false));
		table.Columns.Add((w.Text("WIKI_COL_SAVED", "Saved on"), false));
		table.Columns.Add((w.Text("WIKI_COL_SIZE", "Characters"), true));
		table.Columns.Add((w.Text("WIKI_COL_CHANGE", "Change"), true));
		table.Columns.Add((w.Text("WIKI_COL_COMPARE", "Compare"), false));
		CPlayerRevision latest = revisions[^1];
		for (int i = revisions.Count - 1; i >= 0; i--)
		{
			CPlayerRevision revision = revisions[i];
			CWikiAddress shown = revision == latest ? current : RevisionOf(current, revision.Number);
			string change = i == 0 ? "" : (revision.Text.Length - revisions[i - 1].Text.Length) switch
			{
				> 0 and var more => "+" + CWikiWords.Figure(more),
				< 0 and var less => "−" + CWikiWords.Figure(-less),
				_ => "0",
			};
			var compare = new List<CWikiRun>();
			if (i > 0)
			{
				compare.Add(new CWikiRun(w.Text("WIKI_HISTORY_PREV", "prev"), CompareOf(current, revisions[i - 1].Number, revision.Number)));
			}
			if (revision != latest)
			{
				if (compare.Count > 0)
				{
					compare.Add(CWikiRun.Plain(" · "));
				}
				compare.Add(new CWikiRun(w.Text("WIKI_HISTORY_CUR", "cur"), CompareOf(current, revision.Number, latest.Number)));
			}
			table.Rows.Add((new List<List<CWikiRun>>
			{
				new() { new CWikiRun(w.Text("WIKI_REVISION_N", "Revision $N$", ("N", revision.Number.ToString(CultureInfo.InvariantCulture))), shown) },
				Plain(w.Date(CDate.FromDayNumber(revision.Day))),
				Plain(CWikiWords.Figure(revision.Text.Length)),
				Plain(change),
				compare,
			}, false));
		}
		var section = new CWikiSection(w.Text("WIKI_NOTE_REVISIONS", "Revisions"));
		section.Blocks.Add(new CWikiBlock { Table = table });
		history.Sections.Add(section);
		return history;
	}

	/// <summary>
	/// A revision of a page of notes as it read: <paramref name="made"/>, the page its text makes, its templates as of the day
	/// it was saved, given its address and a line saying which revision it is and which is the latest.
	/// </summary>
	public static CWikiPage Revised(CWikiWords w, CWikiPage made, CWikiAddress page, CPlayerRevision revision, CPlayerRevision latest)
	{
		CWikiAddress current = made.Address.Present;
		made.Address = RevisionOf(current, revision.Number);
		made.Hatnotes.Insert(0, w.Runs("WIKI_REVISION_HATNOTE", "$THIS$, saved on $DATE$; its figures are as of that day. The latest is $LATEST$ (see the $PAGE$).",
			("THIS", Plain(w.Text("WIKI_REVISION_N", "Revision $N$", ("N", revision.Number.ToString(CultureInfo.InvariantCulture))))),
			("DATE", Plain(w.Date(CDate.FromDayNumber(revision.Day)))),
			("LATEST", Plain(w.Text("WIKI_REVISION_N_IN_TEXT", "revision $N$", ("N", latest.Number.ToString(CultureInfo.InvariantCulture))))),
			("PAGE", new List<CWikiRun> { new(w.Text("WIKI_REVISION_CURRENT", "page as it stands"), current) })));
		made.Categories.Clear();
		return made;
	}
}
