using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Text;

/// <summary>
/// What an edit box holds and does with what is typed, as the original's: its text, the caret and the line the box
/// shows, the characters it refuses, its cap of 250, the six keys and the caret's blink - and, ours, a selection and the
/// steps and erasing by word. The engine draws it and hands it keys; nothing here knows of either. See
/// <c>docs/mechanics/interface.md</c>, section 8, and <c>reversing/findings/FINDINGS-editbox.md</c>.
/// </summary>
public sealed class CEditText
{
	/// <summary>The most a box holds [exe]: a character is refused once the text already holds this many.</summary>
	public const int MaxLength = 250;

	/// <summary>What a box refuses where its font's <c>effect</c> is on, the default [exe]: <c>" § ¤ £ @ { }</c>.</summary>
	public const string EffectRefused = "\"§¤£@{}";

	/// <summary>Backspace and Enter as the characters the box is handed.</summary>
	public const char Backspace = '\b';

	/// <summary>What this box refuses besides, as a name's box refuses a quotation mark.</summary>
	public string AlsoRefused { get; set; } = "";

	/// <summary>
	/// Where set, the only characters the box takes besides Backspace and Enter - ours, for a box of ours that holds a
	/// number, as the game options' port does (<c>docs/mechanics/gameoptions.md</c>, section 3). One it does not take goes
	/// on, as a refused character does.
	/// </summary>
	public Func<char, bool>? Accepts { get; set; }

	/// <summary>Where set, the most characters this box holds in the place of <see cref="MaxLength"/> - ours, as <see cref="Accepts"/>.</summary>
	public int? MostCharacters { get; set; }

	/// <summary>
	/// The most lines the box holds as it wraps, or none: a character typed that makes the text wrap past it is erased again
	/// at once, as the original's layout backspaces after every insert while its lines are more than its most - the unit
	/// panel's name holds one (<c>reversing/findings/FINDINGS-unitrename.md</c>, section 5). Text set by code is not fitted.
	/// </summary>
	public int? MaxLines { get; set; }

	/// <summary>The caret to the text's start, as the unit panel's name box puts it when it is filled.</summary>
	public void CaretToStart()
	{
		_caret = 0;
		_anchor = 0;
		StoreLineLength();
	}
	public const char Enter = '\r';
	private const char Tab = '\t';

	/// <summary>Half a second on and half off [exe].</summary>
	private const double HalfPeriod = 0.5;

	private readonly Func<string, float> _width;
	private float _innerWidth;
	private readonly bool _fontEffect;
	private string _text = "";
	private int _caret;

	/// <summary>Where the selection was begun - ours: the selection runs between it and the caret, none where they meet.</summary>
	private int _anchor;
	private int _storedLineLength;
	private double _clock;
	private int _phase;

	/// <param name="width">The width of a text in the box's font.</param>
	/// <param name="innerWidth">The box's <c>size</c> across less twice its <c>borderSize</c>: what a line is wrapped to.</param>
	/// <param name="fontEffect">The box's font's <c>effect</c>, on unless the font says <c>effect = no</c>.</param>
	public CEditText(Func<string, float> width, float innerWidth, bool fontEffect)
	{
		_width = width;
		_innerWidth = innerWidth;
		_fontEffect = fontEffect;
	}

	/// <summary>
	/// A line's room in a box laid out wider or narrower than its file has it, as the interface language does: what is typed
	/// wraps there, and a box of one line takes as much as it shows.
	/// </summary>
	public float InnerWidth
	{
		get => _innerWidth;
		set
		{
			if (_innerWidth != value)
			{
				_innerWidth = value;
				StoreLineLength();
			}
		}
	}

	/// <summary>
	/// The text. Set by code it is never cut at the cap, and the caret goes to its end (*not established*: where the
	/// original's leaves it was not read), nothing selected.
	/// </summary>
	public string Text
	{
		get => _text;
		set
		{
			_text = value;
			_caret = value.Length;
			_anchor = _caret;
			StoreLineLength();
		}
	}

	/// <summary>The caret, as a place in the text: before the character of that index.</summary>
	public int Caret => _caret;

	/// <summary>Whether some of the text is selected - ours, as all of the selection is (<c>interface.md</c>, section 8).</summary>
	public bool HasSelection => _anchor != _caret;

	/// <summary>Where the selection starts in the text: the caret or where it was begun, whichever is first.</summary>
	public int SelectionStart => Math.Min(_anchor, _caret);

	/// <summary>Where the selection ends in the text, after its last character.</summary>
	public int SelectionEnd => Math.Max(_anchor, _caret);

	/// <summary>The text selected; empty with none.</summary>
	public string SelectedText => _text.Substring(SelectionStart, SelectionEnd - SelectionStart);

	/// <summary>Whether the caret is drawn now: by its blink, and hidden from a key taken until it next comes on.</summary>
	public bool CaretShown { get; private set; } = true;

	/// <summary>
	/// The text's lines as the box's layout breaks them, the original's text layout's rule
	/// (<see cref="CTextLayoutLineBreak"/>): at each newline, and where a line with one <c>O</c> more is wider than the
	/// box, at the last space before the first character at which it reaches the box less the <c>O</c> - the space
	/// belonging to neither line - else after that character. Each line by its start and its length.
	/// </summary>
	public IReadOnlyList<(int Start, int Length)> Lines()
	{
		return CTextLayoutLineBreak.Ranges(_text, _innerWidth, _width);
	}

	/// <summary>The line the caret is on, by its place among the lines: the last that begins at or before it.</summary>
	public int CaretRow
	{
		get
		{
			IReadOnlyList<(int Start, int Length)> lines = Lines();
			int row = 0;
			for (int i = 1; i < lines.Count; i++)
			{
				if (lines[i].Start <= _caret)
				{
					row = i;
				}
			}
			return row;
		}
	}

	/// <summary>What the box shows: the line the caret is on, and only that line [exe].</summary>
	public string ShownLine
	{
		get
		{
			(int start, int length) = Lines()[CaretRow];
			return _text.Substring(start, length);
		}
	}

	/// <summary>The caret's place across its line, in characters.</summary>
	public int CaretColumn => _caret - Lines()[CaretRow].Start;

	/// <summary>
	/// The part of the selection on the line the box shows, as columns of that line - from and to - or none where the
	/// selection does not reach into it.
	/// </summary>
	public (int From, int To)? ShownSelection
	{
		get
		{
			if (!HasSelection)
			{
				return null;
			}
			(int start, int length) = Lines()[CaretRow];
			int from = Math.Max(SelectionStart, start);
			int to = Math.Min(SelectionEnd, start + length);
			return from < to ? (from - start, to - start) : null;
		}
	}

	/// <summary>
	/// A character typed: inserted at the caret, the caret after it - or Backspace, or Enter, which the box takes and
	/// does nothing with. Answers whether the box took it; one it refuses - Tab, the font's seven where its
	/// <c>effect</c> is on - goes on to whatever else takes keys. Past the cap a character is taken and not inserted.
	/// With Ctrl held no character reaches a box, but for Backspace, which then erases the word before the caret (ours).
	/// A typed <c>'</c> also moves the caret right, and a <c>%</c> with no Shift left, the original's key test taking
	/// their codes for the arrows'. Ours: what is selected goes before a character goes in, and is all Backspace erases.
	/// </summary>
	public bool Type(char character, bool shift, bool ctrl)
	{
		bool wordBack = ctrl && character == Backspace;
		if ((ctrl && !wordBack) || character == Tab || AlsoRefused.Contains(character)
			|| (_fontEffect && EffectRefused.Contains(character))
			|| (Accepts is { } accepts && character is not Backspace and not Enter && !accepts(character)))
		{
			return false;
		}
		Typed();
		switch (character)
		{
			case Backspace when HasSelection:
				EraseSelection();
				return true;
			case Backspace when wordBack:
				Erase(WordLeft(_caret), _caret);
				return true;
			case Backspace:
				EraseBack();
				return true;
			case Enter:
				return true;
		}
		if (HasSelection)
		{
			EraseSelection();
		}
		if (_text.Length < (MostCharacters ?? MaxLength))
		{
			_text = _text.Insert(_caret, character.ToString());
			_caret++;
			_anchor = _caret;
			StoreLineLength();
			// Backspace while the text wraps past the most lines it may have: the character just typed goes again, and at
			// the very start - a name set too wide for the box - the one after the caret, eating it from the front [exe].
			while (MaxLines is { } most && _text.Length > 0 && Lines().Count > most)
			{
				EraseBack();
			}
		}
		if (!shift)
		{
			if (character == '\'')
			{
				Key(EEditKey.Right, shift, ctrl);
			}
			else if (character == '%')
			{
				Key(EEditKey.Left, shift, ctrl);
			}
		}
		return true;
	}

	/// <summary>
	/// Text pasted at the caret, a character at a time by the rules of typing: one the box refuses is left out, a line
	/// break and any other control character with it, and past the cap nothing more goes in. What is selected goes
	/// first. The two characters that move the caret when typed do not when pasted. Answers how many characters went in.
	/// *Ours* - the original's box has no clipboard (<c>docs/mechanics/interface.md</c>, section 8).
	/// </summary>
	public int Paste(string text)
	{
		if (HasSelection)
		{
			EraseSelection();
		}
		int before = _text.Length;
		foreach (char character in text)
		{
			// Not char.IsControl: the text is held as its Windows-1252 bytes, which have letters at 0x80 to 0x9F.
			if (character is < ' ' or '\x7F')
			{
				continue;
			}
			// As typed with Shift held: the apostrophe's and the per cent's steps of the caret are a typed key's alone.
			Type(character, shift: true, ctrl: false);
		}
		return _text.Length - before;
	}

	/// <summary>
	/// A key. The original's: Left and Right a character either way, Home to its line's start, End to the line's length
	/// as last stored by an edit, Delete erasing the character after the caret. Ours: Ctrl makes Left and Right a word's
	/// step and Delete erase to where Ctrl and Right would go; Shift with Left, Right, Home or End selects as the caret
	/// moves; without Shift, Left and Right leave a selection at its start or its end, and Delete erases it. Answers
	/// whether the box took it; any other key, and Delete with Shift, goes on.
	/// </summary>
	public bool Key(EEditKey key, bool shift, bool ctrl)
	{
		switch (key)
		{
			case EEditKey.Left or EEditKey.Right:
				bool left = key == EEditKey.Left;
				if (!shift && !ctrl && HasSelection)
				{
					_caret = left ? SelectionStart : SelectionEnd;
				}
				else if (ctrl)
				{
					_caret = left ? WordLeft(_caret) : WordRight(_caret);
				}
				else
				{
					_caret = Math.Clamp(_caret + (left ? -1 : 1), 0, _text.Length);
				}
				Moved(shift);
				break;
			case EEditKey.Home:
				_caret = Lines()[CaretRow].Start;
				Moved(shift);
				break;
			case EEditKey.End:
				_caret = Math.Min(_text.Length, Lines()[CaretRow].Start + _storedLineLength);
				Moved(shift);
				break;
			case EEditKey.Delete when !shift:
				if (HasSelection)
				{
					EraseSelection();
				}
				else if (ctrl)
				{
					Erase(_caret, WordRight(_caret));
				}
				else if (_caret < _text.Length)
				{
					_text = _text.Remove(_caret, 1);
					StoreLineLength();
				}
				break;
			default:
				return false;
		}
		Typed();
		return true;
	}

	/// <summary>The whole text selected, the caret at its end - Ctrl and A's, ours.</summary>
	public void SelectAll()
	{
		_anchor = 0;
		_caret = _text.Length;
	}

	/// <summary>
	/// The caret put at a column of the line the box shows, as a click puts it - ours, the original's click leaving the
	/// caret where it was: with <paramref name="extend"/> the selection runs on from where it was begun, as a drag or a
	/// click with Shift held does; without it nothing is selected.
	/// </summary>
	public void PlaceCaret(int column, bool extend)
	{
		(int start, int length) = Lines()[CaretRow];
		_caret = start + Math.Clamp(column, 0, length);
		Moved(extend);
	}

	/// <summary>The run the caret stands at selected - a double click's, ours: a run of letters and digits, of spaces or of the rest.</summary>
	public void SelectWord()
	{
		// The run of the character after the caret, or at the text's end of the one before it.
		int at = _caret < _text.Length ? _caret : _caret - 1;
		if (at < 0)
		{
			return;
		}
		int kind = Kind(_text[at]);
		int from = at;
		int to = at + 1;
		while (from > 0 && Kind(_text[from - 1]) == kind)
		{
			from--;
		}
		while (to < _text.Length && Kind(_text[to]) == kind)
		{
			to++;
		}
		_anchor = from;
		_caret = to;
	}

	/// <summary>
	/// Where Ctrl and Left goes from a place: back over the spaces before it, then over the run of one kind before them -
	/// letters and digits, or the other characters.
	/// </summary>
	public int WordLeft(int from)
	{
		int at = from;
		while (at > 0 && Kind(_text[at - 1]) == 0)
		{
			at--;
		}
		if (at > 0)
		{
			int kind = Kind(_text[at - 1]);
			while (at > 0 && Kind(_text[at - 1]) == kind)
			{
				at--;
			}
		}
		return at;
	}

	/// <summary>
	/// Where Ctrl and Right goes from a place, as a Windows box steps: over the run of one kind after it, then over the
	/// spaces after that, to the next word's start.
	/// </summary>
	public int WordRight(int from)
	{
		int at = from;
		if (at < _text.Length && Kind(_text[at]) is var kind and not 0)
		{
			while (at < _text.Length && Kind(_text[at]) == kind)
			{
				at++;
			}
		}
		while (at < _text.Length && Kind(_text[at]) == 0)
		{
			at++;
		}
		return at;
	}

	/// <summary>A character's kind, for the steps by word: a space, a letter or digit or underscore, or anything else.</summary>
	private static int Kind(char character)
	{
		if (char.IsWhiteSpace(character))
		{
			return 0;
		}
		return char.IsLetterOrDigit(character) || character == '_' ? 1 : 2;
	}

	/// <summary>The caret moved: selecting from where the selection was begun, or with nothing selected.</summary>
	private void Moved(bool extend)
	{
		if (!extend)
		{
			_anchor = _caret;
		}
	}

	/// <summary>The byte before the caret, the caret back one - and at the very start the byte after it.</summary>
	private void EraseBack()
	{
		if (_caret > 0)
		{
			_caret--;
			_text = _text.Remove(_caret, 1);
		}
		else if (_text.Length > 0)
		{
			_text = _text.Remove(0, 1);
		}
		_anchor = _caret;
		StoreLineLength();
	}

	/// <summary>What is selected erased, the caret where it began.</summary>
	private void EraseSelection()
	{
		Erase(SelectionStart, SelectionEnd);
	}

	/// <summary>The text from one place to another erased, the caret at the first, nothing selected.</summary>
	private void Erase(int from, int to)
	{
		_text = _text.Remove(from, to - from);
		_caret = from;
		_anchor = from;
		StoreLineLength();
	}

	/// <summary>The caret's line's length, kept as an edit leaves it: what End goes by, though the caret moves on.</summary>
	private void StoreLineLength()
	{
		_storedLineLength = Lines()[CaretRow].Length;
	}

	/// <summary>A key taken hides the caret until its blink next brings it back.</summary>
	private void Typed()
	{
		CaretShown = false;
	}

	/// <summary>Ours, for a declared window's box: the caret shown now, its blink begun anew.</summary>
	public void ShowCaret()
	{
		_clock = 0;
		_phase = 0;
		CaretShown = true;
	}

	/// <summary>
	/// A frame's time for the blink, while the box has the keyboard: under half a second the first phase, between half
	/// a second and one the second, and at exactly a half or at one or more the clock starts again. Into the second
	/// phase the caret hides, back into the first it shows.
	/// </summary>
	public void Tick(double seconds)
	{
		_clock += seconds;
		int phase;
		if (_clock < HalfPeriod)
		{
			phase = 0;
		}
		else if (_clock > HalfPeriod && _clock < 2 * HalfPeriod)
		{
			phase = 1;
		}
		else
		{
			_clock = 0;
			phase = 0;
		}
		if (phase != _phase)
		{
			CaretShown = phase == 0;
			_phase = phase;
		}
	}
}
