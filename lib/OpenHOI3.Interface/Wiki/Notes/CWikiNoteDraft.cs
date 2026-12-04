using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Notes;

/// <summary>
/// The text of a page of the player's notes being edited (<c>docs/mechanics/wiki.md</c>, section 8.1), the window's until
/// it is saved or thrown away, and its undo: typing is one step until it pauses for <see cref="Pause"/>, each insertion of
/// the editor's bar one step; at most <see cref="MostSteps"/> kept. The library's own undo is lost each time its box is
/// left - for the preview, for the bar - so the editor keeps its own.
/// </summary>
public sealed class CWikiNoteDraft
{
	/// <summary>How long typing pauses, in milliseconds, before what follows is another step.</summary>
	public const long Pause = 1000;

	/// <summary>The most steps kept to undo.</summary>
	public const int MostSteps = 200;

	private readonly LinkedList<string> _undo = new();
	private readonly Stack<string> _redo = new();
	private long _lastTyped = long.MinValue;

	public CWikiNoteDraft(string key, CWikiAddress page, string text)
	{
		Key = key;
		Page = page;
		Saved = text;
		Text = text;
	}

	/// <summary>The key the note is kept under.</summary>
	public string Key { get; }

	/// <summary>The page of notes it is the text of: an article or a page's talk.</summary>
	public CWikiAddress Page { get; }

	/// <summary>The text as it stands.</summary>
	public string Text { get; private set; }

	/// <summary>The text as last saved, or as the editor was opened on.</summary>
	public string Saved { get; private set; }

	/// <summary>Whether the text differs from the one last saved.</summary>
	public bool Changed => Text != Saved;

	/// <summary>Whether there is a step to undo, or to redo.</summary>
	public bool CanUndo => _undo.Count > 0;

	public bool CanRedo => _redo.Count > 0;

	/// <summary>Whether the page is shown as its preview rather than its source.</summary>
	public bool Previewing { get; set; }

	/// <summary>
	/// The text typed in the box, at <paramref name="ms"/> milliseconds: a new step where the last was longer ago than a
	/// pause, else the same step goes on. Nothing where the text is the same.
	/// </summary>
	public void Typed(string text, long ms)
	{
		if (text == Text)
		{
			return;
		}
		if (_undo.Count == 0 || ms - _lastTyped > Pause)
		{
			Push(Text);
		}
		_lastTyped = ms;
		Text = text;
		_redo.Clear();
	}

	/// <summary>
	/// What the editor's bar writes: <paramref name="before"/> and <paramref name="after"/> around the text from
	/// <paramref name="start"/> to <paramref name="end"/> - the selection, or the caret where they are one - a step of its
	/// own. Answers where the caret goes: after what was selected and <paramref name="before"/>, inside the marks.
	/// </summary>
	public int Wrap(int start, int end, string before, string after, string placeholder = "")
	{
		start = Math.Clamp(start, 0, Text.Length);
		end = Math.Clamp(end, start, Text.Length);
		Push(Text);
		_lastTyped = long.MinValue;
		_redo.Clear();
		// Nothing selected: the words to put there, for the reader to type over.
		string selected = end > start ? Text[start..end] : placeholder;
		Text = Text[..start] + before + selected + after + Text[end..];
		return start + before.Length + selected.Length;
	}

	/// <summary>The step before put back, the text as it stands kept to redo; false where there is none.</summary>
	public bool Undo()
	{
		if (_undo.Count == 0)
		{
			return false;
		}
		_redo.Push(Text);
		Text = _undo.Last!.Value;
		_undo.RemoveLast();
		_lastTyped = long.MinValue;
		return true;
	}

	/// <summary>The step undone done again; false where there is none.</summary>
	public bool Redo()
	{
		if (_redo.Count == 0)
		{
			return false;
		}
		Push(Text);
		Text = _redo.Pop();
		_lastTyped = long.MinValue;
		return true;
	}

	/// <summary>The text saved as it stands: what is now changed is measured from it.</summary>
	public void MarkSaved() => Saved = Text;

	private void Push(string text)
	{
		_undo.AddLast(text);
		if (_undo.Count > MostSteps)
		{
			_undo.RemoveFirst();
		}
	}
}
