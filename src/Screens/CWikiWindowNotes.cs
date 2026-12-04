using System;
using System.Collections.Generic;
using System.Linq;
using ImGuiNET;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim.Notes;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The player's own notes in the Wiki's window (<c>docs/mechanics/wiki.md</c>, section 8): the "Article" and "Talk" tabs
/// over every page, the talk page and the player's articles drawn and written in place, and the bar's "New article". What
/// the player writes goes into the game's notes (<see cref="CPlayerNotes"/>) - no command, the game untouched - as the box
/// is left or on Ctrl+S, and may be written while hours run: the notes are no part of the game and take a lock.
/// </summary>
public sealed partial class CWikiWindow
{
	/// <summary>The note being written - the key of the page it is kept under - and its text as typed; null while none is.</summary>
	private string? _noteEditing;
	private CWikiAddress _noteEditingAt;
	private string _noteBuffer = "";
	private bool _noteFocus;

	/// <summary>Ctrl+S taken while the note's box is typed into: written at once, the box kept.</summary>
	private bool _keySaveNote;

	/// <summary>
	/// Escape taken while the note's box is typed into, before the library sees it - whose box would put back the text it
	/// held as it was entered and then be left, writing that over the note: taken as "Done", the note written as it stands.
	/// </summary>
	private bool _keyNoteDone;

	/// <summary>The name typed into the bar's "New article" and the article page's "Rename", and what is wrong with it.</summary>
	private string _noteName = "";
	private string? _noteNameProblem;

	/// <summary>A note's paragraphs as last made, by its key and the notes' version: made again only when a note changes.</summary>
	private (string Key, int Version, List<List<CWikiRun>> Paragraphs)? _noteParagraphs;

	private const uint NoteLongest = 1 << 16;

	private CPlayerNotes Notes => _simulation.State.Notes;

	/// <summary>
	/// The page's notes as a page saved writes them after the Wiki's own; none on a page of notes. A page as of a past day
	/// has the notes of the page as it stands, as its tabs show them (section 9).
	/// </summary>
	private CWikiSection? TalkOfPage(CWikiPage page) => CWikiNotes.TalkSection(_wiki.Words, Notes, page.Address.Present);

	/// <summary>
	/// A page of notes drawn whole - a talk page or an article of the player's - answering true; for any other page the
	/// "Article" and "Talk" tabs over it, answering false for the page to be drawn under them.
	/// </summary>
	private bool DrawNotes(CWikiPage page)
	{
		// A page as of a past day has the talk of the page as it stands (section 9).
		CWikiAddress address = page.Address.Present;
		if (address.Kind is EWikiKind.Talk or EWikiKind.Note)
		{
			DrawNotePage(page);
			return true;
		}
		if (CWikiNotes.HasTalk(address))
		{
			DrawTalkTabs(address, CWikiNotes.TalkOf(address), onTalk: false, Notes.Get(CWikiNotes.Key(address)));
		}
		return false;
	}

	/// <summary>
	/// The two tabs over a page, as an encyclopedia's: "Article", the page, and "Talk", the player's notes on it - the one
	/// shown underlined, the other a link; a small amber mark beside "Talk" where the page has notes, saying when they were
	/// last written.
	/// </summary>
	private void DrawTalkTabs(CWikiAddress article, CWikiAddress talk, bool onTalk, CPlayerNote? note)
	{
		CWikiWords w = _wiki.Words;
		void TabWord(string word, bool shown, CWikiAddress target)
		{
			Vec2 at = ImGui.GetCursorScreenPos();
			ImGui.TextColored(shown ? ImGui.GetStyle().Colors[(int)ImGuiCol.Text] : LinkColour, word);
			if (shown)
			{
				Vec2 size = ImGui.GetItemRectSize();
				ImGui.GetWindowDrawList().AddLine(at + new Vec2(0, size.Y + 1), at + new Vec2(size.X, size.Y + 1), ImGui.GetColorU32(Amber), 2f);
			}
			else
			{
				Clickable(target, word);
			}
		}
		TabWord(w.Text("WIKI_TAB_ARTICLE", "Article"), !onTalk, article);
		ImGui.SameLine(0, 14 * Em);
		TabWord(w.Text("WIKI_TAB_TALK", "Talk"), onTalk, talk);
		if (note is not null)
		{
			Vec2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
			float radius = 3.5f * Em;
			ImGui.GetWindowDrawList().AddCircleFilled(new Vec2(max.X + radius + 3 * Em, min.Y + radius + 1), radius, ImGui.GetColorU32(Amber));
			if (ImGui.IsItemHovered())
			{
				Tooltip(w.Text("WIKI_TALK_MARK", "You have notes on this page, last written on $DATE$.",
					("DATE", w.Date(OpenHOI3.Sim.CDate.FromDayNumber(note.Day)))));
			}
		}
		ImGui.Dummy(new Vec2(0, 2 * Em));
	}

	/// <summary>
	/// A talk page or an article of the player's: "Your notes" over its title, the line saying whose words they are, then
	/// the text - each address a link - or the box it is written in, and what may be done with it.
	/// </summary>
	private void DrawNotePage(CWikiPage page)
	{
		CWikiWords w = _wiki.Words;
		float width = ImGui.GetContentRegionAvail().X - 12;
		CWikiAddress address = page.Address;
		bool article = address.Kind == EWikiKind.Note;
		CWikiAddress? subject = CWikiNotes.Subject(address);
		CPlayerNote? note = CWikiNotes.Of(Notes, address);
		string key = article ? CWikiNotes.Key(address) : subject is { } of ? CWikiNotes.Key(of) : "";
		if (!article && subject is { } s)
		{
			DrawTalkTabs(s, address, onTalk: true, note);
		}
		Coloured(Amber, page.Kind);
		Title(page);
		ImGui.PushStyleColor(ImGuiCol.Text, Muted);
		DrawRuns(page.From, width);
		ImGui.PopStyleColor();
		Rule(width, 0.35f);
		ImGui.Dummy(new Vec2(0, 4));
		if (article && note is null)
		{
			// Deleted or renamed since the page was made: it is made again.
			Disabled(w.Text("WIKI_NO_PAGE", "There is no page at $ADDRESS$.", ("ADDRESS", address.ToString())));
			return;
		}
		if (_noteEditing == key && key.Length > 0)
		{
			DrawNoteBox(key, width);
		}
		else
		{
			var paragraphs = Paragraphs(key, note);
			if (paragraphs.Count == 0)
			{
				Disabled(article ? w.Text("WIKI_NOTE_EMPTY", "This article is empty.") : w.Text("WIKI_TALK_EMPTY", "You have written nothing here yet."));
			}
			foreach (List<CWikiRun> paragraph in paragraphs)
			{
				_linked.Clear();
				DrawRuns(paragraph, width);
				ImGui.Dummy(new Vec2(0, 3 * Em));
			}
			ImGui.Dummy(new Vec2(0, 4 * Em));
			if (ImGui.Button(w.Text("WIKI_NOTE_EDIT", "Edit") + "##noteedit") && key.Length > 0)
			{
				BeginNote(key, address, note?.Text ?? "");
			}
			if (article && note is not null)
			{
				ImGui.SameLine();
				DrawRename(note);
				ImGui.SameLine();
				DrawDelete(note);
			}
		}
		if (page.Categories.Count > 0)
		{
			ImGui.Dummy(new Vec2(0, 10));
			Rule(width, 0.25f);
			var line = new List<CWikiRun> { new(w.Text("WIKI_CATEGORIES", "Categories: "), Muted: true) };
			line.AddRange(page.Categories);
			DrawRuns(line, width);
		}
	}

	/// <summary>A note's text as paragraphs, made again only when the notes have changed.</summary>
	private List<List<CWikiRun>> Paragraphs(string key, CPlayerNote? note)
	{
		int version = Notes.Version;
		if (_noteParagraphs is not { } made || made.Key != key || made.Version != version)
		{
			made = (key, version, note is null ? new List<List<CWikiRun>>() : CWikiNotes.Paragraphs(note.Text, Notes));
			_noteParagraphs = made;
		}
		return made.Paragraphs;
	}

	/// <summary>The box a note is written in, given the keys at once.</summary>
	private void BeginNote(string key, CWikiAddress at, string text)
	{
		_noteEditing = key;
		_noteEditingAt = at;
		_noteBuffer = text;
		_noteFocus = true;
	}

	/// <summary>
	/// The note's box: the page's width, a good height, the keys its own while it is typed into. Leaving it - a click
	/// anywhere else - writes the note and shows it; Ctrl+S writes it and keeps the box.
	/// </summary>
	private void DrawNoteBox(string key, float width)
	{
		CWikiWords w = _wiki.Words;
		if (_keyNoteDone)
		{
			// Escape: the box not drawn again, so that the library never reverts it - its active box gone, it lets it go.
			_keyNoteDone = false;
			_keySaveNote = false;
			WriteNote();
			_noteEditing = null;
			return;
		}
		if (_noteFocus)
		{
			ImGui.SetKeyboardFocusHere();
			_noteFocus = false;
		}
		float height = Math.Max(200 * Em, Math.Min(480 * Em, ImGui.GetContentRegionAvail().Y - 70 * Em));
		ImGui.InputTextMultiline("##note" + key, ref _noteBuffer, NoteLongest, new Vec2(width, height));
		bool left = ImGui.IsItemDeactivated();
		if (_keySaveNote)
		{
			_keySaveNote = false;
			WriteNote();
			Toast(w.Text("WIKI_NOTE_SAVED", "Notes saved"));
		}
		ImGui.PushStyleColor(ImGuiCol.Text, Muted);
		DrawRuns(CWikiLinks.Plain(w.Text("WIKI_NOTE_HINT",
			"Plain text, for your eyes only. A wiki:// address becomes a link. Saved when you click away, with Done or Escape, or with Ctrl+S.")), width);
		ImGui.PopStyleColor();
		// "Done" is a click away from the box: what it does is the box being left.
		ImGui.Button(w.Text("WIKI_NOTE_DONE", "Done") + "##notedone");
		if (left)
		{
			WriteNote();
			_noteEditing = null;
		}
	}

	/// <summary>
	/// The note being written kept as it stands, where it is no longer drawn: the window hidden, or another page or tab
	/// shown - a box the library no longer draws is never told it was left. After each frame.
	/// </summary>
	private void KeepNoteWritten()
	{
		// The tab shows the note's page where its address was typed otherwise - an article's name in another case, a talk page
		// with a day after it - as long as the page it made is the one the note is of.
		if (_noteEditing is not null && (!_shown || _tabs.Count == 0 || !(Tab.Current.Equals(_noteEditingAt) || Tab.Page?.Address.Equals(_noteEditingAt) == true)))
		{
			WriteNoteNow();
		}
	}

	/// <summary>
	/// The note being written kept as it stands, the box closed: as the session is left or made again around the game, before
	/// its notes go on to the next (<c>CSession.LeaveForLoad</c>, <c>HandOver</c>) - text typed and not yet written is not lost.
	/// </summary>
	public void WriteNoteNow()
	{
		if (_noteEditing is not null)
		{
			WriteNote();
			_noteEditing = null;
		}
		_keySaveNote = false;
		_keyNoteDone = false;
	}

	/// <summary>The note in the box written into the notes - nothing changed where it says what it said - and the pages it shows on made again.</summary>
	private void WriteNote()
	{
		if (_noteEditing is not { } key)
		{
			return;
		}
		bool article = _noteEditingAt.Kind == EWikiKind.Note;
		CPlayerNote? was = Notes.Get(key);
		string title = article ? was?.Title ?? _noteEditingAt.Id : was?.Title ?? SubjectTitle(_noteEditingAt) ?? key;
		// The talk's title is the page's as it stands now, where the page is shown in a tab.
		if (!article && SubjectTitle(_noteEditingAt) is { } now)
		{
			title = now;
		}
		if (Notes.Write(key, title, _noteBuffer, article, Math.Max(0, _today)))
		{
			NotesChanged();
		}
	}

	/// <summary>The title of the page a talk page is of, from the talk page as made: "Talk:" taken off.</summary>
	private string? SubjectTitle(CWikiAddress talk)
	{
		if (_tabs.FirstOrDefault(t => t.Current.Equals(talk) || t.Page?.Address.Equals(talk) == true)?.Page is { } page && page.Address.Equals(talk))
		{
			string prefix = _wiki.Words.Text("WIKI_TALK_TITLE", "Talk:$TITLE$", ("TITLE", ""));
			return page.Title.StartsWith(prefix, StringComparison.Ordinal) ? page.Title[prefix.Length..] : page.Title;
		}
		return null;
	}

	/// <summary>
	/// The notes changed: every page made that shows them - the main page's box, the pages of notes, the category, the
	/// search's results - made again where shown, and dropped where kept.
	/// </summary>
	private void NotesChanged()
	{
		static bool Shows(CWikiAddress a) => a.Kind is EWikiKind.Main or EWikiKind.Note or EWikiKind.Talk or EWikiKind.Search
			|| (a.Kind == EWikiKind.Category && string.Equals(a.Id, CWikiNotes.CategoryKey, StringComparison.OrdinalIgnoreCase));
		_built.RemoveAll(b => Shows(b.Address));
		foreach (CWikiTab tab in _tabs.Where(t => Shows(t.Current)))
		{
			tab.Want();
		}
	}

	/// <summary>The bar's "New article": a name asked for, and the article made empty and opened to be written.</summary>
	private void DrawNewArticle()
	{
		CWikiWords w = _wiki.Words;
		if (ImGui.Button(w.Text("WIKI_BAR_NEW_NOTE", "New article") + "##newnote"))
		{
			_noteName = "";
			_noteNameProblem = null;
			ImGui.OpenPopup("ohp_newnote");
		}
		if (ImGui.IsItemHovered())
		{
			Tooltip(w.Text("WIKI_BAR_NEW_NOTE_TIP", "Write an article of your own - a war plan, a campaign diary - kept in this save and found under Your notes"));
		}
		if (ImGui.BeginPopup("ohp_newnote"))
		{
			if (NameBox(w.Text("WIKI_NOTE_NEW_NAME", "Name of the new article"), w.Text("WIKI_NOTE_CREATE", "Create"), null) is { } name)
			{
				Notes.Write(CWikiNotes.Key(CWikiNotes.Article(name)), name, "", article: true, Math.Max(0, _today));
				NotesChanged();
				CWikiAddress at = CWikiNotes.Article(name);
				Navigate(at, remember: true);
				BeginNote(CWikiNotes.Key(at), at, "");
			}
			ImGui.EndPopup();
		}
	}

	/// <summary>
	/// A name asked for in a popup: its box, what is wrong with it, and the button that takes it. Answers the name, trimmed,
	/// as the button or Enter takes one that will do, the popup shut; else null.
	/// </summary>
	private string? NameBox(string label, string button, string? renaming)
	{
		CWikiWords w = _wiki.Words;
		ImGui.TextUnformatted(label);
		if (ImGui.IsWindowAppearing())
		{
			ImGui.SetKeyboardFocusHere();
		}
		ImGui.SetNextItemWidth(320 * Em);
		bool entered = ImGui.InputText("##notename", ref _noteName, CWikiNotes.LongestName + 8, ImGuiInputTextFlags.EnterReturnsTrue);
		if (_noteNameProblem is { } problem)
		{
			Coloured(Amber, problem);
		}
		bool take = ImGui.Button(button + "##notenametake") || entered;
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_NOTE_CANCEL", "Cancel") + "##notenamecancel"))
		{
			ImGui.CloseCurrentPopup();
		}
		if (!take)
		{
			return null;
		}
		_noteNameProblem = CWikiNotes.NameProblem(w, Notes, _noteName, renaming);
		if (_noteNameProblem is not null)
		{
			return null;
		}
		ImGui.CloseCurrentPopup();
		return _noteName.Trim();
	}

	/// <summary>An article's "Rename": its new name asked for, its notes kept under it, and its tab moved to its new address.</summary>
	private void DrawRename(CPlayerNote note)
	{
		CWikiWords w = _wiki.Words;
		if (ImGui.Button(w.Text("WIKI_NOTE_RENAME", "Rename") + "##noterename"))
		{
			_noteName = note.Title;
			_noteNameProblem = null;
			ImGui.OpenPopup("ohp_renamenote");
		}
		if (ImGui.BeginPopup("ohp_renamenote"))
		{
			if (NameBox(w.Text("WIKI_NOTE_RENAME_NAME", "New name of the article"), w.Text("WIKI_NOTE_RENAME", "Rename"), note.Title) is { } name)
			{
				CWikiAddress at = CWikiNotes.Article(name);
				if (Notes.Rename(note.Page, CWikiNotes.Key(at), name, Math.Max(0, _today)))
				{
					NotesChanged();
					Navigate(at, remember: false);
				}
			}
			ImGui.EndPopup();
		}
	}

	/// <summary>
	/// <c>--wikitry=note:...</c>, for a check by a script: <c>note:edit</c> opens the box of the page of notes shown, its
	/// text as it stands, and <c>note:edit:text</c> with the text added at its end (<c>\n</c> a line break) - added before the
	/// box takes the keys, as the library keeps its own copy of a box being typed into; <c>note:write</c> writes it as
	/// Ctrl+S does; <c>note:new:name</c> makes an article as the bar's "New article" does; <c>note:type:text</c> types into
	/// the box as keys, through the engine's input, and <c>note:escape</c> presses Escape so.
	/// </summary>
	private void TryNote(string step)
	{
		int colon = step.IndexOf(':');
		string verb = colon < 0 ? step : step[..colon], rest = colon < 0 ? "" : step[(colon + 1)..];
		// The page made, as the "Edit" button under it takes it: an address typed otherwise is its page's.
		CWikiAddress at = Tab.Page?.Address ?? Tab.Current;
		string? key = at.Kind == EWikiKind.Note ? CWikiNotes.Key(at) : CWikiNotes.Subject(at) is { } subject ? CWikiNotes.Key(subject) : null;
		switch (verb)
		{
			case "edit" when key is not null:
				BeginNote(key, at, (Notes.Get(key)?.Text ?? "") + rest.Replace("\\n", "\n", StringComparison.Ordinal));
				break;
			case "write":
				_keySaveNote = _noteEditing is not null;
				break;
			case "type":
				// Typed into the box as keys are, through the engine's input: after the box took them.
				foreach (char c in rest)
				{
					Godot.Input.ParseInputEvent(new Godot.InputEventKey { Pressed = true, Unicode = c });
				}
				break;
			case "escape":
				Godot.Input.ParseInputEvent(new Godot.InputEventKey { Pressed = true, Keycode = Godot.Key.Escape });
				Godot.Input.ParseInputEvent(new Godot.InputEventKey { Pressed = false, Keycode = Godot.Key.Escape });
				break;
			case "new" when CWikiNotes.NameProblem(_wiki.Words, Notes, rest) is null:
				string name = rest.Trim();
				Notes.Write(CWikiNotes.Key(CWikiNotes.Article(name)), name, "", article: true, Math.Max(0, _today));
				NotesChanged();
				Navigate(CWikiNotes.Article(name), remember: true);
				break;
		}
	}

	/// <summary>An article's "Delete", asked again before it is done; the tab goes to the main page.</summary>
	private void DrawDelete(CPlayerNote note)
	{
		CWikiWords w = _wiki.Words;
		if (ImGui.Button(w.Text("WIKI_NOTE_DELETE", "Delete") + "##notedelete"))
		{
			ImGui.OpenPopup("ohp_deletenote");
		}
		if (ImGui.BeginPopup("ohp_deletenote"))
		{
			ImGui.TextUnformatted(w.Text("WIKI_NOTE_DELETE_ASK", "Delete your article “$NAME$”? It cannot be brought back.", ("NAME", note.Title)));
			if (ImGui.Button(w.Text("WIKI_NOTE_DELETE", "Delete") + "##notedeleteyes"))
			{
				if (Notes.Remove(note.Page))
				{
					NotesChanged();
					Navigate(CWiki.Home, remember: true);
				}
				ImGui.CloseCurrentPopup();
			}
			ImGui.SameLine();
			if (ImGui.Button(w.Text("WIKI_NOTE_CANCEL", "Cancel") + "##notedeleteno"))
			{
				ImGui.CloseCurrentPopup();
			}
			ImGui.EndPopup();
		}
	}
}
