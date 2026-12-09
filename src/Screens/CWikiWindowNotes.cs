using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ImGuiNET;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Notes;
using OpenHOI3.Sim.Notes;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The player's own notes in the Wiki's window (<c>docs/mechanics/wiki.md</c>, sections 8 and 8.1): the "Article" and
/// "Talk" tabs over every page; a page of notes drawn as any page is, with "Read", "Edit" and "View history" over it; and
/// the editor - the markup in a box, its preview made as a page is, Save and Cancel, a small bar and an undo of its own.
/// What the player saves goes into the game's notes (<see cref="CPlayerNotes"/>) as a revision - no command, the game
/// untouched - and may be saved while hours run: the notes are no part of the game and take a lock.
/// </summary>
public sealed partial class CWikiWindow
{
	/// <summary>The pages being edited, by the key their note is kept under: each the window's until saved or cancelled.</summary>
	private readonly Dictionary<string, CWikiNoteDraft> _drafts = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The box to be given the keys next frame, and where its caret is to stand then, in letters of its text.</summary>
	private string? _noteFocus;
	private int? _noteCaret;

	/// <summary>A text to put in the box while it is typed into - an undo, a redo - and where its caret goes.</summary>
	private (string Text, int Caret)? _noteReplace;

	/// <summary>Where the box's selection stood as last typed into, in letters of its text: the bar writes around it.</summary>
	private (int Start, int End) _noteSelection;

	/// <summary>Whether a note's box was typed into last frame: its keys - Ctrl+S, Ctrl+Z, Escape - are the window's then.</summary>
	private bool _noteTyping;

	/// <summary>Ctrl+S taken while the note's box is typed into: saved at once, the box kept.</summary>
	private bool _keySaveNote;

	/// <summary>
	/// Escape taken while the note's box is typed into, before the library sees it - whose box would put back the text it
	/// held as it was entered: the box left for a frame, the text kept as typed.
	/// </summary>
	private bool _keyNoteDone;

	/// <summary>Ctrl+Z, and Ctrl+Y or Ctrl+Shift+Z, taken from the library while the box is typed into: the editor's own undo.</summary>
	private bool _keyUndo, _keyRedo;

	/// <summary>The name typed into the bar's "New article" and the article page's "Rename", and what is wrong with it.</summary>
	private string _noteName = "";
	private string? _noteNameProblem;

	/// <summary>A preview wanted made beside the frame - the draft's key, its page and its text - and the last made.</summary>
	private (string Key, CWikiAddress Page, string Text)? _draftWanted;
	private (string Key, string Text, CWikiPage? Page, string? Failure)? _draftMade;

	/// <summary>The key of the draft whose preview is being made.</summary>
	private string _draftKey = "";

	/// <summary>The library's box calls this each frame it is typed into: kept, so the collector never takes it mid-call.</summary>
	private ImGuiInputTextCallback? _noteCallback;

	private const uint NoteLongest = 1 << 16;

	private CPlayerNotes Notes => _simulation.State.Notes;

	/// <summary>
	/// The page's notes as a page saved writes them after the Wiki's own; none on a page of notes. A page as of a past day
	/// has the notes of the page as it stands, as its tabs show them (section 9), and a view its filters make the page's own.
	/// </summary>
	private CWikiSection? TalkOfPage(CWikiPage page) => CWikiNotes.TalkSection(_wiki.Words, Notes, page.Address.Identity);

	/// <summary>
	/// Over a page: the "Article" and "Talk" tabs; over a page of notes, "Read", "Edit" and "View history". A page of notes
	/// being edited is drawn whole here - its editor or its preview - answering true; any other page is drawn under them.
	/// </summary>
	private bool DrawNotes(CWikiPage page)
	{
		// A page as of a past day has the talk of the page as it stands (section 9), and a filtered view the page's own.
		CWikiAddress address = page.Address.Identity;
		if (address.Kind is not (EWikiKind.Talk or EWikiKind.Note))
		{
			if (CWikiNotes.HasTalk(address))
			{
				DrawTalkTabs(address, CWikiNotes.TalkOf(address), onTalk: false, Notes.Get(CWikiNotes.Key(address)));
			}
			return false;
		}
		bool article = address.Kind == EWikiKind.Note;
		string? key = CWikiNoteHistory.KeyOf(address);
		CPlayerNote? note = key is null ? null : Notes.Get(key);
		if (!article && CWikiNotes.Subject(address) is { } subject)
		{
			DrawTalkTabs(subject, address, onTalk: true, note);
		}
		if (article && note is null)
		{
			// Deleted or renamed since the page was made: it is made again.
			Disabled(_wiki.Words.Text("WIKI_NO_PAGE", "There is no page at $ADDRESS$.", ("ADDRESS", address.ToString())));
			return true;
		}
		if (key is null)
		{
			return false;
		}
		if (_drafts.TryGetValue(key, out CWikiNoteDraft? draft))
		{
			DrawEditor(page, draft);
			return true;
		}
		DrawNoteActions(address, key, note);
		return false;
	}

	/// <summary>A tab's word over a page: the one shown in the text's colour and underlined, the others a link's colour. Answers a click.</summary>
	private bool NoteTab(string word, bool shown)
	{
		Vec2 at = ImGui.GetCursorScreenPos();
		Coloured(shown ? ImGui.GetStyle().Colors[(int)ImGuiCol.Text] : LinkColour, word);
		if (shown)
		{
			Vec2 size = ImGui.GetItemRectSize();
			ImGui.GetWindowDrawList().AddLine(at + new Vec2(0, size.Y + 1), at + new Vec2(size.X, size.Y + 1), ImGui.GetColorU32(MarkInk), 2f);
			return false;
		}
		if (ImGui.IsItemHovered())
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}
		return ImGui.IsItemClicked(ImGuiMouseButton.Left);
	}

	/// <summary>
	/// The two tabs over a page, as an encyclopedia's: "Article", the page, and "Talk", the player's notes on it - the one
	/// shown underlined, the other a link; a small amber mark beside "Talk" where the page has notes, saying when they were
	/// last written. In a browser look the underline and the mark in its accent colour (<see cref="Browser"/>).
	/// </summary>
	private void DrawTalkTabs(CWikiAddress article, CWikiAddress talk, bool onTalk, CPlayerNote? note)
	{
		CWikiWords w = _wiki.Words;
		// The page's right edge, as the article measures it: "View page history" stands there.
		float right = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - 12;
		void TabWord(string word, bool shown, CWikiAddress target)
		{
			Vec2 at = ImGui.GetCursorScreenPos();
			// In a browser look the one shown in the accent colour over a 3-pixel bar of it, rounded at its top, and the
			// other in the muted colour.
			Vec4 ink = Browser ? (shown ? Look.Accent : Look.InkMuted) : (shown ? ImGui.GetStyle().Colors[(int)ImGuiCol.Text] : LinkColour);
			Coloured(ink, word);
			if (!shown)
			{
				Clickable(target, word);
				return;
			}
			Vec2 size = ImGui.GetItemRectSize();
			if (Browser)
			{
				ImGui.GetWindowDrawList().AddRectFilled(at + new Vec2(0, size.Y + 1), at + new Vec2(size.X, size.Y + 4), ImGui.GetColorU32(Look.Accent),
					1.5f, ImDrawFlags.RoundCornersTop);
			}
			else
			{
				ImGui.GetWindowDrawList().AddLine(at + new Vec2(0, size.Y + 1), at + new Vec2(size.X, size.Y + 1), ImGui.GetColorU32(MarkInk), 2f);
			}
		}
		TabWord(w.Text("WIKI_TAB_ARTICLE", "Article"), !onTalk, article);
		ImGui.SameLine(0, 14 * Em);
		TabWord(w.Text("WIKI_TAB_TALK", "Talk"), onTalk, talk);
		if (note is not null)
		{
			Vec2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
			float radius = 3.5f * Em;
			ImGui.GetWindowDrawList().AddCircleFilled(new Vec2(max.X + radius + 3 * Em, min.Y + radius + 1), radius, ImGui.GetColorU32(Browser ? Look.Accent : MarkInk));
			if (ImGui.IsItemHovered())
			{
				Tooltip(w.Text("WIKI_TALK_MARK", "You have notes on this page, last written on $DATE$.",
					("DATE", w.Date(OpenHOI3.Sim.CDate.FromDayNumber(note.Day)))));
			}
		}
		if (!onTalk)
		{
			DrawHistoryLink(article, right);
		}
		ImGui.Dummy(new Vec2(0, 2 * Em));
	}

	/// <summary>
	/// Over a page of notes as it stands: "Read", the page, "Edit", its source in the editor, and "View history" where it has
	/// any; an article's "Rename" and "Delete" beside them.
	/// </summary>
	private void DrawNoteActions(CWikiAddress address, string key, CPlayerNote? note)
	{
		CWikiWords w = _wiki.Words;
		NoteTab(w.Text("WIKI_NOTE_READ", "Read"), shown: true);
		ImGui.SameLine(0, 14 * Em);
		if (NoteTab(w.Text("WIKI_NOTE_EDIT", "Edit"), shown: false))
		{
			BeginNote(key, address, note?.Text ?? "");
		}
		if (note is not null)
		{
			ImGui.SameLine(0, 14 * Em);
			if (NoteTab(w.Text("WIKI_NOTE_VIEW_HISTORY", "View history"), shown: false))
			{
				_go = CWikiNoteHistory.HistoryOf(address);
			}
			if (note.Article)
			{
				ImGui.SameLine(0, 24 * Em);
				DrawRename(note);
				ImGui.SameLine();
				DrawDelete(note);
			}
		}
		ImGui.Dummy(new Vec2(0, 2 * Em));
	}

	/// <summary>The editor opened on a page of notes, its text as given, the keys given to its box at once.</summary>
	private void BeginNote(string key, CWikiAddress at, string text)
	{
		if (!_drafts.TryGetValue(key, out CWikiNoteDraft? draft))
		{
			draft = new CWikiNoteDraft(key, at.Present, text);
			_drafts[key] = draft;
		}
		else if (draft.Text != text)
		{
			draft.Typed(text, Environment.TickCount64);
			// The box may be typed into, the library holding its own copy of the text: put there too.
			_noteReplace = (text, text.Length);
		}
		draft.Previewing = false;
		_noteFocus = key;
		_noteCaret = text.Length;
		_noteSelection = (text.Length, text.Length);
	}

	/// <summary>
	/// The editor: "Editing" and the page's title, "Edit" and "Show preview" over it; then the bar, the box and its hint,
	/// or the preview - the page the text makes, drawn as every page is - and Save and Cancel.
	/// </summary>
	private void DrawEditor(CWikiPage page, CWikiNoteDraft draft)
	{
		CWikiWords w = _wiki.Words;
		float width = ImGui.GetContentRegionAvail().X - 12;
		PushFont(EWikiFont.Title);
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
		ImGui.TextUnformatted(w.Text("WIKI_NOTE_EDITING", "Editing $TITLE$", ("TITLE", page.Title)));
		ImGui.PopTextWrapPos();
		ImGui.PopFont();
		Rule(width, 0.35f);
		if (NoteTab(w.Text("WIKI_NOTE_SOURCE", "Edit"), !draft.Previewing))
		{
			draft.Previewing = false;
			_noteFocus = draft.Key;
			_noteCaret = _noteSelection.End;
		}
		ImGui.SameLine(0, 14 * Em);
		if (NoteTab(w.Text("WIKI_NOTE_PREVIEW", "Show preview"), draft.Previewing))
		{
			ShowPreview(draft);
		}
		ImGui.Dummy(new Vec2(0, 3 * Em));
		if (!draft.Previewing)
		{
			DrawNoteBar(draft);
			DrawNoteBox(draft, width);
			ImGui.PushStyleColor(ImGuiCol.Text, Muted);
			DrawRuns(CWikiLinks.Plain(w.Text("WIKI_NOTE_HINT_MARKUP",
				"'''Bold''', ''italic'', [[wiki://country/GER|a link]], [[an article of yours]], == A heading ==, * a list, # a numbered list, {| a table |}, ---- a rule, {{infobox country|GER}}, {{map|wiki://war/1}}, {{figure|losses|GER|1941}}. Ctrl+S saves and keeps editing, Ctrl+Z undoes, Escape leaves the box.")), width);
			ImGui.PopStyleColor();
			ImGui.Dummy(new Vec2(0, 2 * Em));
			DrawNoteButtons(draft, previewButton: true);
			return;
		}
		Coloured(WarningInk, w.Text("WIKI_NOTE_PREVIEW_SAYS", "This is a preview of your changes: they are not saved yet."));
		DrawNoteButtons(draft, previewButton: false);
		ImGui.Dummy(new Vec2(0, 4 * Em));
		Rule(width, 0.25f);
		ImGui.Dummy(new Vec2(0, 4 * Em));
		if (_draftMade is { } made && made.Key == draft.Key && made.Text == draft.Text)
		{
			if (made.Page is { } preview)
			{
				CWikiPage? drawing = _drawing;
				_drawing = preview;
				DrawArticle(preview);
				_drawing = drawing;
			}
			else
			{
				Disabled(w.Text("WIKI_NOTE_PREVIEW_FAILED", "The preview could not be made: $WHY$", ("WHY", made.Failure ?? "")));
			}
		}
		else
		{
			if (!PreviewPending)
			{
				ShowPreview(draft);
			}
			Disabled(w.Text("WIKI_NOTE_PREVIEW_MAKING", "Making the preview…"));
		}
	}

	/// <summary>The preview of the text as it stands wanted, made beside the frame as a page is (<see cref="TakeMaking"/>).</summary>
	private void ShowPreview(CWikiNoteDraft draft)
	{
		draft.Previewing = true;
		_noteTyping = false;
		if (_draftMade is not { } made || made.Key != draft.Key || made.Text != draft.Text)
		{
			_draftWanted = (draft.Key, draft.Page, draft.Text);
		}
	}

	/// <summary>Save, the preview or the source, and Cancel - which asks first where the text changed.</summary>
	private void DrawNoteButtons(CWikiNoteDraft draft, bool previewButton)
	{
		CWikiWords w = _wiki.Words;
		if (ImGui.Button(w.Text("WIKI_NOTE_SAVE", "Save") + "##notesave"))
		{
			SaveDraft(draft, close: true);
			Toast(w.Text("WIKI_NOTE_SAVED", "Notes saved"));
			return;
		}
		ImGui.SameLine();
		if (previewButton ? ImGui.Button(w.Text("WIKI_NOTE_PREVIEW", "Show preview") + "##notepreview")
			: ImGui.Button(w.Text("WIKI_NOTE_BACK", "Back to the source") + "##notesource"))
		{
			if (previewButton)
			{
				ShowPreview(draft);
			}
			else
			{
				draft.Previewing = false;
				_noteFocus = draft.Key;
				_noteCaret = _noteSelection.End;
			}
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_NOTE_CANCEL", "Cancel") + "##notecancel"))
		{
			if (draft.Changed)
			{
				ImGui.OpenPopup("ohp_notediscard");
			}
			else
			{
				_drafts.Remove(draft.Key);
				_noteTyping = false;
			}
		}
		if (ImGui.BeginPopup("ohp_notediscard"))
		{
			ImGui.TextUnformatted(w.Text("WIKI_NOTE_DISCARD_ASK", "Throw away your changes? They cannot be brought back."));
			if (ImGui.Button(w.Text("WIKI_NOTE_DISCARD", "Throw them away") + "##notediscardyes"))
			{
				_drafts.Remove(draft.Key);
				_noteTyping = false;
				ImGui.CloseCurrentPopup();
			}
			ImGui.SameLine();
			if (ImGui.Button(w.Text("WIKI_NOTE_KEEP_EDITING", "Keep editing") + "##notediscardno"))
			{
				ImGui.CloseCurrentPopup();
			}
			ImGui.EndPopup();
		}
	}

	/// <summary>
	/// The editor's bar: bold, italic, a link and a heading written around what is selected, and a template's form from a
	/// menu, each a step of the editor's undo - the box given the keys again after, its caret inside what was written.
	/// </summary>
	private void DrawNoteBar(CWikiNoteDraft draft)
	{
		CWikiWords w = _wiki.Words;
		void Wrap(string before, string after, string placeholder)
		{
			int caret = draft.Wrap(_noteSelection.Start, _noteSelection.End, before, after, placeholder);
			_noteFocus = draft.Key;
			_noteCaret = caret;
			_noteSelection = (caret, caret);
			_noteReplace = (draft.Text, caret);
		}
		bool Tool(string label, string id, string tip)
		{
			bool pressed = ImGui.Button(label + "##" + id);
			if (ImGui.IsItemHovered())
			{
				Tooltip(tip);
			}
			return pressed;
		}
		if (Tool(w.Text("WIKI_NOTE_BAR_BOLD", "Bold"), "notebold", w.Text("WIKI_NOTE_BAR_BOLD_TIP", "'''Bold''': the words selected, or new ones")))
		{
			Wrap("'''", "'''", w.Text("WIKI_NOTE_BAR_BOLD_WORDS", "bold words"));
		}
		ImGui.SameLine();
		if (Tool(w.Text("WIKI_NOTE_BAR_ITALIC", "Italic"), "noteitalic", w.Text("WIKI_NOTE_BAR_ITALIC_TIP", "''Italic'': the words selected, or new ones")))
		{
			Wrap("''", "''", w.Text("WIKI_NOTE_BAR_ITALIC_WORDS", "italic words"));
		}
		ImGui.SameLine();
		if (Tool(w.Text("WIKI_NOTE_BAR_LINK", "Link"), "notelink", w.Text("WIKI_NOTE_BAR_LINK_TIP", "A link to a page of the Wiki's: put its address after wiki://")))
		{
			Wrap("[[wiki://country/GER|", "]]", w.Text("WIKI_NOTE_BAR_LINK_WORDS", "words"));
		}
		ImGui.SameLine();
		if (Tool(w.Text("WIKI_NOTE_BAR_HEADING", "Heading"), "noteheading", w.Text("WIKI_NOTE_BAR_HEADING_TIP", "A section's heading, on a line of its own")))
		{
			Wrap("\n== ", " ==\n", w.Text("WIKI_NOTE_BAR_HEADING_WORDS", "Heading"));
		}
		ImGui.SameLine();
		if (Tool(w.Text("WIKI_NOTE_BAR_TEMPLATE", "Template…"), "notetemplate", w.Text("WIKI_NOTE_BAR_TEMPLATE_TIP", "An infobox, a map, a chart, a card or a figure, pulled from the Wiki")))
		{
			ImGui.OpenPopup("ohp_notetemplate");
		}
		if (ImGui.BeginPopup("ohp_notetemplate"))
		{
			(string Label, string Form)[] forms =
			{
				(w.Text("WIKI_NOTE_FORM_INFOBOX_COUNTRY", "Infobox of a country"), "{{infobox country|GER}}"),
				(w.Text("WIKI_NOTE_FORM_INFOBOX_BATTLE", "Infobox of a battle"), "{{infobox battle|NUMBER}}"),
				(w.Text("WIKI_NOTE_FORM_INFOBOX_COMMANDER", "Infobox of a commander"), "{{infobox commander|NUMBER}}"),
				(w.Text("WIKI_NOTE_FORM_INFOBOX_UNIT", "Infobox of a unit"), "{{infobox unit|NUMBER}}"),
				(w.Text("WIKI_NOTE_FORM_MAP", "Map of a page"), "{{map|wiki://war/1|factions|caption=}}"),
				(w.Text("WIKI_NOTE_FORM_CHART", "Chart of a page"), "{{chart|wiki://country/GER|1|caption=}}"),
				(w.Text("WIKI_NOTE_FORM_CARD", "Card of a page"), "{{card|wiki://country/GER}}"),
				(w.Text("WIKI_NOTE_FORM_LOSSES", "Figure: a country's losses in a year"), "{{figure|losses|GER|1941}}"),
				(w.Text("WIKI_NOTE_FORM_CASUALTIES", "Figure: a battle's casualties"), "{{figure|casualties|NUMBER}}"),
				(w.Text("WIKI_NOTE_FORM_WAR_LOSSES", "Figure: a country's losses in a war"), "{{figure|war losses|1|GER}}"),
				(w.Text("WIKI_NOTE_FORM_IC", "Figure: a country's industry"), "{{figure|ic|GER}}"),
				(w.Text("WIKI_NOTE_FORM_DAYS", "Figure: how long a battle lasted"), "{{figure|days|NUMBER}}"),
				(w.Text("WIKI_NOTE_FORM_HINT", "A note behind a [?]"), "{{note|TEXT}}"),
				(w.Text("WIKI_NOTE_FORM_TABLE", "A table"), "\n{| class=\"wikitable\"\n! Heading !! Heading\n|-\n| cell || cell\n|}\n"),
			};
			foreach ((string label, string form) in forms)
			{
				if (ImGui.Selectable(label + "##" + form))
				{
					Wrap(form, "", "");
				}
			}
			ImGui.EndPopup();
		}
		ImGui.SameLine(0, 14 * Em);
		ImGui.BeginDisabled(!draft.CanUndo);
		if (Tool(w.Text("WIKI_NOTE_UNDO", "Undo"), "noteundo", w.Text("WIKI_NOTE_UNDO_TIP", "Ctrl+Z")) && draft.Undo())
		{
			_noteFocus = draft.Key;
			_noteCaret = Math.Min(_noteSelection.Start, draft.Text.Length);
			_noteReplace = (draft.Text, _noteCaret.Value);
		}
		ImGui.EndDisabled();
		ImGui.SameLine();
		ImGui.BeginDisabled(!draft.CanRedo);
		if (Tool(w.Text("WIKI_NOTE_REDO", "Redo"), "noteredo", w.Text("WIKI_NOTE_REDO_TIP", "Ctrl+Y or Ctrl+Shift+Z")) && draft.Redo())
		{
			_noteFocus = draft.Key;
			_noteCaret = Math.Min(_noteSelection.Start, draft.Text.Length);
			_noteReplace = (draft.Text, _noteCaret.Value);
		}
		ImGui.EndDisabled();
	}

	/// <summary>
	/// The box the source is written in: the page's width, a good height, the keys its own while it is typed into; Ctrl+S,
	/// Ctrl+Z and Escape taken by the window first. What is typed goes into the draft and its undo.
	/// </summary>
	private unsafe void DrawNoteBox(CWikiNoteDraft draft, float width)
	{
		CWikiWords w = _wiki.Words;
		if (_keyNoteDone)
		{
			// Escape: the box not drawn this frame, so that the library never reverts it - its active box gone, it lets it go.
			_keyNoteDone = false;
			_noteTyping = false;
			ImGui.Dummy(new Vec2(width, NoteBoxHeight()));
			return;
		}
		if (_keySaveNote)
		{
			_keySaveNote = false;
			SaveDraft(draft, close: false);
			Toast(w.Text("WIKI_NOTE_SAVED", "Notes saved"));
		}
		if (_keyUndo || _keyRedo)
		{
			bool done = _keyUndo ? draft.Undo() : draft.Redo();
			_keyUndo = _keyRedo = false;
			if (done)
			{
				_noteReplace = (draft.Text, Math.Min(_noteSelection.Start, draft.Text.Length));
			}
		}
		if (_noteFocus == draft.Key)
		{
			ImGui.SetKeyboardFocusHere();
			_noteFocus = null;
		}
		_noteCallback ??= NoteBoxCalled;
		string text = draft.Text;
		ImGui.InputTextMultiline("##notebox" + draft.Key, ref text, NoteLongest, new Vec2(width, NoteBoxHeight()),
			ImGuiInputTextFlags.CallbackAlways, _noteCallback);
		CImGuiText.Typed(text);
		_noteTyping = ImGui.IsItemActive();
		if (!_noteTyping)
		{
			_noteReplace = null;
		}
		draft.Typed(text, Environment.TickCount64);
		Coloured(Muted, w.Text("WIKI_NOTE_SIZE", "$N$ of $MOST$ bytes", ("N", CWikiWords.Figure(Encoding.UTF8.GetByteCount(draft.Text))),
			("MOST", CWikiWords.Figure(NoteLongest))));
	}

	/// <summary>The box's height: most of what the page shows, at least a few lines.</summary>
	private float NoteBoxHeight() => Math.Max(220 * Em, Math.Min(560 * Em, ImGui.GetContentRegionAvail().Y - 90 * Em));

	/// <summary>
	/// Each frame the box is typed into: a text to put in it - an undo's - with its caret, or a caret to place as it is
	/// given the keys; and where its selection stands, in letters, for the bar to write around.
	/// </summary>
	private unsafe int NoteBoxCalled(ImGuiInputTextCallbackData* raw)
	{
		var data = new ImGuiInputTextCallbackDataPtr(raw);
		if (_noteReplace is { } replace)
		{
			_noteReplace = null;
			data.DeleteChars(0, data.BufTextLen);
			data.InsertChars(0, replace.Text);
			_noteCaret = replace.Caret;
		}
		byte* buffer = (byte*)data.Buf;
		if (_noteCaret is { } caret)
		{
			_noteCaret = null;
			string now = Encoding.UTF8.GetString(buffer, data.BufTextLen);
			int bytes = Encoding.UTF8.GetByteCount(now.AsSpan(0, Math.Clamp(caret, 0, now.Length)));
			data.CursorPos = data.SelectionStart = data.SelectionEnd = bytes;
		}
		int start = Math.Min(data.SelectionStart, data.SelectionEnd), end = Math.Max(data.SelectionStart, data.SelectionEnd);
		if (start == end)
		{
			start = end = data.CursorPos;
		}
		_noteSelection = (Encoding.UTF8.GetCharCount(buffer, Math.Clamp(start, 0, data.BufTextLen)), Encoding.UTF8.GetCharCount(buffer, Math.Clamp(end, 0, data.BufTextLen)));
		return 0;
	}

	/// <summary>
	/// The draft saved into the notes as a revision - nothing changed where it says what it said - and the pages it shows on
	/// made again; the editor closed, or kept for Ctrl+S.
	/// </summary>
	private void SaveDraft(CWikiNoteDraft draft, bool close)
	{
		bool article = draft.Page.Kind == EWikiKind.Note;
		CPlayerNote? was = Notes.Get(draft.Key);
		string title = article ? was?.Title ?? draft.Page.Id : was?.Title ?? SubjectTitle(draft.Page) ?? draft.Key;
		// The talk's title is the page's as it stands now, where the page is shown in a tab.
		if (!article && SubjectTitle(draft.Page) is { } now)
		{
			title = now;
		}
		if (Notes.Write(draft.Key, title, draft.Text, article, Math.Max(0, _today)))
		{
			NotesChanged();
		}
		draft.MarkSaved();
		if (close)
		{
			_drafts.Remove(draft.Key);
			_noteTyping = false;
		}
	}

	/// <summary>
	/// The pages being edited saved as they stand and their editors closed: as the session is left or made again around the
	/// game, before its notes go on to the next (<c>CSession.LeaveForLoad</c>, <c>HandOver</c>) - text typed and not yet
	/// saved is not lost.
	/// </summary>
	public void WriteNoteNow()
	{
		foreach (CWikiNoteDraft draft in _drafts.Values.ToList())
		{
			if (draft.Changed)
			{
				SaveDraft(draft, close: true);
			}
		}
		_drafts.Clear();
		_keySaveNote = _keyNoteDone = _keyUndo = _keyRedo = false;
		_noteTyping = false;
		_draftWanted = null;
		_draftMade = null;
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
	/// The notes changed: every page made that shows them - the main page's box, the pages of notes, their histories and
	/// comparisons, the categories, the search's results - made again where shown, and dropped where kept.
	/// </summary>
	private void NotesChanged()
	{
		static bool Shows(CWikiAddress a) => a.Kind is EWikiKind.Main or EWikiKind.Note or EWikiKind.Talk or EWikiKind.Search
			|| (a.Kind == EWikiKind.Category && (string.Equals(a.Id, CWikiNotes.CategoryKey, StringComparison.OrdinalIgnoreCase) || CWikiNotes.PlayerCategoryName(a) is not null))
			|| (a.Kind == EWikiKind.History && (CWikiNoteHistory.Notes(a.Id) is not null || CWikiNoteHistory.Revision(a.Id) is not null))
			|| (a.Kind == EWikiKind.Compare && CWikiNoteHistory.Compared(a.Id) is not null);
		_built.RemoveAll(b => Shows(b.Address));
		foreach (CWikiTab tab in _tabs.Where(t => Shows(t.Current)))
		{
			tab.Want();
		}
	}

	// ---- The preview, made beside the frame (section 5) ---------------------------------------------------------------

	/// <summary>
	/// The preview wanted, made beside the frame in the hours' place as a page is - the page of notes made with the draft's
	/// text in the stead of the text kept - or null with none wanted, or where it is made at once: one not made beside the
	/// frame (<see cref="CWiki.MadeBeside"/>) is made here, called as this is with no hour running.
	/// </summary>
	private Action? TakePreviewMaking()
	{
		if (!_shown || _draftWanted is not { } wanted)
		{
			return null;
		}
		_draftWanted = null;
		CWikiMaking making;
		try
		{
			making = _wiki.Prepare(_simulation.State, wanted.Page, _player);
			making.Preview = true;
			making.Draft = wanted.Text;
		}
		catch (Exception failed)
		{
			_draftMade = (wanted.Key, wanted.Text, null, failed.Message);
			return null;
		}
		_draftKey = wanted.Key;
		if (!CWiki.MadeBeside(wanted.Page))
		{
			// The talk of a mod's page is made here, on the frame's thread with no hour running, as the mods' pages are: its
			// subject's title may run the mods' Lua, which is this thread's.
			try
			{
				_wiki.Make(making);
			}
			catch (Exception failed)
			{
				making.Failure = failed.ToString();
			}
			TakePreviewMade(making);
			return null;
		}
		_making = making;
		_makingDay = _today;
		CWiki wiki = _wiki;
		return () =>
		{
			try
			{
				wiki.Make(making);
			}
			catch (Exception failed)
			{
				making.Failure = failed.ToString();
			}
		};
	}

	/// <summary>A preview made beside the frame taken, once the game is no longer held: finished here and kept for its draft's text.</summary>
	private void TakePreviewMade(CWikiMaking making)
	{
		CWikiPage? page = null;
		string? failure = making.Failure;
		if (failure is null)
		{
			try
			{
				page = _wiki.Finish(making);
			}
			catch (Exception failed)
			{
				failure = failed.ToString();
			}
		}
		if (failure is not null)
		{
			Godot.GD.PushError($"Wiki: the preview of {making.Address} could not be made: {failure}");
		}
		_draftMade = (_draftKey, making.Draft!, page, failure is null ? null : FailureText(failure));
	}

	/// <summary>Whether a preview is wanted or being made: a script's next step waits for it.</summary>
	private bool PreviewPending => _draftWanted is not null || _making?.Draft is not null;

	// ---- New, Rename, Delete ------------------------------------------------------------------------------------------

	/// <summary>Whether the menu's "New article" was chosen: its popup opened from the bar, outside the menu, which shuts as it is chosen.</summary>
	private bool _newArticleWanted;

	/// <summary>The menu's "New article", in the bar's menu: chosen, the name is asked for at the bar (<see cref="DrawNewArticle"/>).</summary>
	private void DrawNewArticleItem()
	{
		CWikiWords w = _wiki.Words;
		if (ImGui.Selectable(w.Text("WIKI_BAR_NEW_NOTE", "New article") + "##newnote"))
		{
			_newArticleWanted = true;
		}
		if (ImGui.IsItemHovered())
		{
			Tooltip(w.Text("WIKI_BAR_NEW_NOTE_TIP", "Write an article of your own - a war plan, a campaign diary - kept in this save and found under Your notes"));
		}
	}

	/// <summary>"New article", chosen in the bar's menu: a name asked for, and the article made empty and opened to be written.</summary>
	private void DrawNewArticle()
	{
		CWikiWords w = _wiki.Words;
		if (_newArticleWanted)
		{
			_newArticleWanted = false;
			_noteName = "";
			_noteNameProblem = null;
			ImGui.OpenPopup("ohp_newnote");
		}
		if (BeginChromePopup("ohp_newnote", dialog: true))
		{
			// Material's field and buttons in a browser look.
			(int, int) controls = PushDialogControls();
			string? name = NameBox(w.Text("WIKI_NOTE_NEW_NAME", "Name of the new article"), w.Text("WIKI_NOTE_CREATE", "Create"), null);
			Pop(controls);
			if (name is not null)
			{
				NewArticle(name);
			}
			ImGui.EndPopup();
		}
	}

	/// <summary>An article made empty, opened in its tab and its editor.</summary>
	private void NewArticle(string name)
	{
		CWikiAddress at = CWikiNotes.Article(name);
		Notes.Write(CWikiNotes.Key(at), name, "", article: true, Math.Max(0, _today));
		NotesChanged();
		Navigate(at, remember: true);
		BeginNote(CWikiNotes.Key(at), at, "");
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
		CImGuiText.Typed(_noteName);
		if (_noteNameProblem is { } problem)
		{
			Coloured(WarningInk, problem);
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

	/// <summary>An article's "Rename": its new name asked for, its notes and revisions kept under it, and its tab moved to its new address.</summary>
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
					_drafts.Remove(note.Page);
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

	// ---- A card in a page (section 8.1) -------------------------------------------------------------------------------

	/// <summary>
	/// A page's card where a page of notes puts it (<c>{{card|…}}</c>): its kind, its infobox, its lead's first sentence, a
	/// rule and its footer, in a frame at most a card's width - drawn as the card is painted, in the page.
	/// </summary>
	private void DrawCardBlock(CWikiPage card, string footer, float width)
	{
		float pad = 10 * Em, outer = Math.Min(width, CardWidth * Em), inner = outer - 2 * pad;
		Vec2 corner = ImGui.GetCursorScreenPos();
		float left = ImGui.GetCursorPosX();
		ImGui.SetCursorPos(new Vec2(left + pad, ImGui.GetCursorPosY() + pad));
		ImGui.BeginGroup();
		if (card.Kind.Length > 0)
		{
			Coloured(Muted, card.Kind);
		}
		DrawInfobox(card, inner);
		ImGui.Dummy(new Vec2(0, 4 * Em));
		_linked.Clear();
		DrawRuns(CWikiCard.LeadSentence(card.Lead), inner, prose: true);
		_linked.Clear();
		ImGui.Dummy(new Vec2(0, 4 * Em));
		Rule(inner, 0.2f);
		Coloured(Muted, footer);
		ImGui.EndGroup();
		float bottom = ImGui.GetItemRectMax().Y + pad;
		ImGui.GetWindowDrawList().AddRect(corner, new Vec2(corner.X + outer, bottom), ImGui.GetColorU32(Look.EdgeInk(0.3f)));
		ImGui.SetCursorScreenPos(new Vec2(corner.X, bottom + 4 * Em));
		ImGui.Dummy(Vec2.Zero);
		ImGui.SetCursorPosX(left);
	}

	// ---- Steps for a script (--wikitry=note:...) ----------------------------------------------------------------------

	/// <summary>
	/// <c>--wikitry=note:...</c>, for a check by a script: <c>note:edit</c> opens the editor of the page of notes shown, its
	/// text as it stands, and <c>note:edit:text</c> with the text added at its end (<c>\n</c> a line break, <c>\s</c> a
	/// semicolon, which parts the steps); <c>note:preview</c> and <c>note:source</c> switch the editor; <c>note:write</c>
	/// saves as Ctrl+S does and <c>note:save</c> as Save does; <c>note:cancel</c> throws the text away unasked;
	/// <c>note:undo</c> and <c>note:redo</c> step the editor's undo; <c>note:bold</c> is the bar's Bold on the selection;
	/// <c>note:history</c> opens the page's history; <c>note:new:name</c> makes an article as the bar's "New article"
	/// does; <c>note:type:text</c> types into the box as keys, through the engine's input, and <c>note:escape</c> presses
	/// Escape so.
	/// </summary>
	private void TryNote(string step)
	{
		int colon = step.IndexOf(':');
		string verb = colon < 0 ? step : step[..colon], rest = colon < 0 ? "" : step[(colon + 1)..];
		// The page made, as the "Edit" over it takes it: an address typed otherwise is its page's.
		CWikiAddress at = (Tab.Page?.Address ?? Tab.Current).Present;
		string? key = CWikiNoteHistory.KeyOf(at);
		CWikiNoteDraft? draft = key is null ? null : _drafts.GetValueOrDefault(key);
		switch (verb)
		{
			case "edit" when key is not null:
				BeginNote(key, at, (draft?.Text ?? Notes.Get(key)?.Text ?? "")
					+ rest.Replace("\\n", "\n", StringComparison.Ordinal).Replace("\\s", ";", StringComparison.Ordinal));
				break;
			case "preview" when draft is not null:
				ShowPreview(draft);
				break;
			case "source" when draft is not null:
				draft.Previewing = false;
				break;
			case "write":
				_keySaveNote = draft is not null && !draft.Previewing;
				break;
			case "save" when draft is not null:
				SaveDraft(draft, close: true);
				break;
			case "cancel" when draft is not null:
				_drafts.Remove(draft.Key);
				break;
			case "undo" when draft is not null && draft.Undo():
			case "redo" when draft is not null && draft.Redo():
				_noteReplace = (draft.Text, draft.Text.Length);
				break;
			case "bold" when draft is not null:
				int boldCaret = draft.Wrap(_noteSelection.Start, _noteSelection.End, "'''", "'''", _wiki.Words.Text("WIKI_NOTE_BAR_BOLD_WORDS", "bold words"));
				_noteReplace = (draft.Text, boldCaret);
				break;
			case "history":
				Navigate(CWikiNoteHistory.HistoryOf(at), remember: true);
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
				NewArticle(rest.Trim());
				break;
		}
	}
}
