using System.Collections.Generic;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;
using OpenHOI3.Interface;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;

namespace OpenHOI3.Gui;

/// <summary>
/// A <c>textBoxType</c> or an <c>instantTextBoxType</c>: text in one of the fonts the
/// interface files name, with its colour escapes obeyed.
///
/// It draws its own glyphs rather than using a label, because a run of text changes
/// colour in the middle and the font's own colour is the tint of the whole.
/// </summary>
public partial class CGuiTextBox : CGuiObject
{
	private CGuiFont? _font;
	private string _text = "";
	private readonly List<List<CTextRun>> _lines = new();

	/// <summary>
	/// The colour its text is drawn in where no colour escape says otherwise, in place of the font's:
	/// what the original sets on a box, as the diplomacy screen's relation figures.
	/// </summary>
	public Color? Colour
	{
		get => _colour;
		set
		{
			if (_colour != value)
			{
				_colour = value;
				Redraw();
			}
		}
	}

	private Color? _colour;
	private CGuiContext? _context;

	/// <summary>The size of a textBoxType's picture behind its text, where it has one that could be loaded.</summary>
	private (int Width, int Height)? _background;

	/// <summary>The picture behind the text - a textBoxType's or an edit box's textureFile - where it could be loaded.</summary>
	private Texture2D? _picture;

	/// <summary>
	/// What a textBoxType's lines are drawn on, cut off where the original's picture of them ends; none for the other kinds.
	/// An instantTextBoxType's letters are drawn whole wherever they fall, past its box and its list as the original's
	/// (<c>interface.md</c>, sections 2 and 6).
	/// </summary>
	private Control? _clip;

	/// <summary>The font the text is drawn in: its file's, or another a page gave it; null where it could not be loaded.</summary>
	public CGuiFont? Font => _font;

	/// <summary>
	/// The text drawn in another font from now on, and laid out again in it - an edit box's typing too, its text kept: for
	/// a page that inspects the interface (<c>docs/mechanics/modwindows.md</c>, section 6.9). The screen's alone; the box
	/// made again is in its file's font.
	/// </summary>
	public void ChangeFont(CGuiFont font)
	{
		_font = font;
		if (Editor is { } typed)
		{
			Editor = null;
			MakeEditable();
			if (Editor is { } editor)
			{
				// What stands in it, and what its screen has it take and refuse, stay.
				editor.Text = typed.Text;
				(editor.AlsoRefused, editor.Accepts, editor.MostCharacters, editor.MaxLines) = (typed.AlsoRefused, typed.Accepts, typed.MostCharacters, typed.MaxLines);
			}
		}
		Relayout();
	}

	/// <summary>Draws the text again, wherever it is drawn.</summary>
	private void Redraw()
	{
		QueueRedraw();
		_clip?.QueueRedraw();
	}

	public void Initialise(CGuiTextBoxType type, CGuiContext context)
	{
		_context = context;
		Place(type, new Vector2(type.MaxWidth, type.MaxHeight));
		MouseFilter = MouseFilterEnum.Ignore;

		_font = context.Fonts.Find(type.Font);
		if (_font is null)
		{
			CDiagnostics.Problem(type.File, type.Line, $"interface: '{type.Name}' names the font '{type.Font}', which could not be loaded");
		}

		// The box's textureFile, drawn behind its text in nine parts (CTextBoxPicture; interface.md, sections 6 and 8).
		if (!type.IsInstant && type.TextureFile.Length > 0)
		{
			_picture = context.Textures.LoadFromGamePath(type.TextureFile, type.File, type.Line);
		}

		// A textBoxType's font draws it into a picture of its own, of which only part is shown: its lines and its picture
		// are drawn on a child that cuts them off there. Having a picture centres the lines up and down (interface.md,
		// section 6).
		if (!type.IsInstant && !type.IsEdit)
		{
			if (_picture is { } picture)
			{
				_background = (picture.GetWidth(), picture.GetHeight());
			}
			if (!Faced)
			{
				MakeClip();
			}
		}

		// Until something sets it, a box shows what its file wrote in it - its picture with nothing on it where it wrote
		// nothing, as the original's draws a picture under an empty text.
		_text = context.Localisation.Localise(type.Text);
		if (_text.Length > 0)
		{
			Relayout();
		}
		else
		{
			Clip();
		}

		// Every edit box takes typing, as the original's does, whether or not a screen asks anything of it
		// (interface.md, section 8).
		if (type.IsEdit)
		{
			MakeEditable();
		}
	}

	/// <summary>
	/// An edit box no interface file declares, a <c>field</c> of a declared window's (<c>docs/mechanics/uilanguage.md</c>, section
	/// 10.2): whole figures alone are typed in it, in the letters given. The press that gives it the keyboard selects what stands in
	/// it; while it has it no key goes past it; Enter and a press anywhere else leave it with what was typed, Escape without.
	/// </summary>
	public void InitialiseField(CGuiContext context, CGuiFont font)
	{
		_context = context;
		_font = font;
		_isField = true;
		Place(new CGuiTextBoxType { Keyword = "field", IsEdit = true, Format = EGuiTextFormat.Left }, Vector2.Zero);
		MakeEditable();
		Editor!.Accepts = char.IsAsciiDigit;
		GivesUpKeyboard = true;
		DrawsPicture = false;
		CentresLine = true;
	}

	private bool _isField;

	/// <summary>A field given the keyboard by a press.</summary>
	public event System.Action? Begun;

	/// <summary>A field that had the keyboard left: whether with what was typed.</summary>
	public event System.Action<bool>? Left;

	/// <summary>Leaves a field, where it has the keyboard.</summary>
	public void Leave(bool takes)
	{
		if (_isField && _context?.KeyboardFocus == this)
		{
			_dragging = false;
			LeaveKeyboard();
			Left?.Invoke(takes);
		}
	}

	/// <summary>A field's room at its left and its right, and where its line stands in what is between: nought at the left, one at the right.</summary>
	public (float Left, float Right, float Share)? Insets
	{
		get => _insets;
		set
		{
			if (_insets != value)
			{
				_insets = value;
				QueueRedraw();
			}
		}
	}

	private (float Left, float Right, float Share)? _insets;

	private void MakeClip()
	{
		_clip = new Control { Name = "Text", ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
		_clip.Draw += DrawClipped;
		AddChild(_clip);
	}

	internal override void MakePicture()
	{
		if (!Faced)
		{
			return;
		}
		base.MakePicture();
		if (GuiType is CGuiTextBoxType { IsInstant: false, IsEdit: false })
		{
			MakeClip();
			Clip();
		}
		Redraw();
	}

	/// <summary>
	/// A box's picture, in the nine parts the original's font cuts it in (<see cref="CTextBoxPicture"/>), from a point of
	/// what draws it: as large as what the box shows less two each way its border is not nought.
	/// </summary>
	public static void DrawPicture(CanvasItem item, Texture2D picture, Vector2 at, float shownWidth, float shownHeight,
		int borderX, int borderY)
	{
		(float width, float height) = CTextBoxPicture.Size(shownWidth, shownHeight, borderX, borderY);
		foreach (CPicturePart part in CTextBoxPicture.Parts(width, height, borderX, borderY, picture.GetWidth(),
			picture.GetHeight()))
		{
			item.DrawTextureRectRegion(picture, new Rect2(at.X + part.X, at.Y + part.Y, part.Width, part.Height),
				new Rect2(part.SourceX, part.SourceY, part.SourceWidth, part.SourceHeight));
		}
	}

	/// <summary>
	/// What an edit box holds and does with keys - every edit box has one, but where its font could not be loaded; none
	/// for a box that only shows text.
	/// </summary>
	public CEditText? Editor { get; private set; }

	/// <summary>Whether an edit box draws its picture: a declared window's style may draw what lies behind it instead.</summary>
	public bool DrawsPicture { get; set; } = true;

	/// <summary>
	/// The original's <c>read_only</c>: the box still takes the keyboard on a click, but types nothing, shows no caret and
	/// lets every key go on - as a row of several selected units' name is marked (<c>interface.md</c>, section 8).
	/// </summary>
	public bool ReadOnly
	{
		get => _readOnly;
		set
		{
			_readOnly = value;
			QueueRedraw();
		}
	}

	private bool _readOnly;

	/// <summary>Raised when what the box holds is changed by typing.</summary>
	public event System.Action? Typed;

	/// <summary>Enter pressed while the box has the keyboard. The box takes the key, so nothing behind it sees it.</summary>
	public event System.Action? Entered;

	/// <summary>
	/// An edit box made to take typing: a click on it, or <see cref="TakeKeyboard"/>, gives it the keyboard, and it then
	/// takes characters and its six keys before anything else, as the original's (<c>interface.md</c>, section 8). Every
	/// edit box is made so as it is made; a second call does nothing.
	/// </summary>
	public void MakeEditable()
	{
		var type = (CGuiTextBoxType)GuiType;
		if (!type.IsEdit || _font is null || Editor is not null)
		{
			return;
		}
		CGuiFont font = _font;
		Editor = new CEditText(font.Width, type.MaxWidth - 2f * type.BorderSize.X, font.Effect) { Text = _text };
		MouseFilter = MouseFilterEnum.Stop;
		SetProcess(true);
	}

	/// <summary>
	/// Only an edit box is called each frame - its caret is the frame's: a box with no editor never has the keyboard, and
	/// the engine's call each frame of every box of every window, shut or not, was the most of a paused frame on a long
	/// game's screens (docs/performance.md, section 14). The engine turns processing on as the box is ready, for the
	/// <c>_Process</c> it has.
	/// </summary>
	public override void _Ready()
	{
		SetProcess(Editor is not null);
	}

	/// <summary>The keyboard given to the box by code, as the original's request is granted at the end of its frame.</summary>
	public void TakeKeyboard()
	{
		if (_context is not null && Editor is not null)
		{
			_context.KeyboardFocus = this;
			QueueRedraw();
		}
	}

	/// <summary>
	/// A box no longer seen has not the keyboard, and its frames stop with its window's: said here, or the box shown again would find
	/// nothing changed (<see cref="ProcessBox"/>), whatever its window was laid out as meanwhile.
	/// </summary>
	public override void _Notification(int what)
	{
		if (what == NotificationVisibilityChanged && _hadKeyboard && !IsVisibleInTree())
		{
			_hadKeyboard = false;
			TellSurface();
			Leave(takes: false);
		}
	}

	/// <summary>A box that goes gives up the keyboard, so that nothing asks it afterwards.</summary>
	public override void _ExitTree()
	{
		if (_context?.KeyboardFocus == this)
		{
			_context.KeyboardFocus = null;
		}
	}

	/// <summary>Whether the box is typing: it has the keyboard, is shown and is not read-only.</summary>
	public bool HasKeyboard => Editor is not null && !_readOnly && _context?.KeyboardFocus == this && IsVisibleInTree();

	/// <summary>Whether the left button went down on the box and is still held: a drag selects.</summary>
	private bool _dragging;

	/// <summary>
	/// A press of the left button over the box gives it the keyboard. The original's leaves the caret where it was; ours
	/// puts it where the box was pressed - with Shift held selecting to there - a drag selects, and a double click selects
	/// the word pressed (<c>interface.md</c>, section 8). A read-only box's caret is not moved.
	/// </summary>
	public override void _GuiInput(InputEvent @event)
	{
		if (Editor is not { } editor)
		{
			return;
		}
		switch (@event)
		{
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press:
				bool begins = _isField && _context?.KeyboardFocus != this;
				TakeKeyboard();
				AcceptEvent();
				if (_readOnly)
				{
					return;
				}
				if (begins)
				{
					editor.SelectAll();
					QueueRedraw();
					Begun?.Invoke();
					return;
				}
				editor.PlaceCaret(ColumnAt(press.Position.X), extend: press.ShiftPressed && !press.DoubleClick);
				if (press.DoubleClick)
				{
					editor.SelectWord();
				}
				_dragging = !press.DoubleClick;
				QueueRedraw();
				break;
			case InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left }:
				_dragging = false;
				break;
			case InputEventMouseMotion motion when _dragging && !_readOnly:
				if ((motion.ButtonMask & MouseButtonMask.Left) == 0)
				{
					_dragging = false;
					return;
				}
				editor.PlaceCaret(ColumnAt(motion.Position.X), extend: true);
				AcceptEvent();
				QueueRedraw();
				break;
		}
	}

	/// <summary>Where a line of the edit box is drawn from across: the border in twice (CEditLinePlacement), a field's by its insets.</summary>
	private float EditLeft(string shown) => _insets is { } room && _font is not null
		? room.Left + Mathf.Max(0f, Size.X - room.Left - room.Right - ShownWidth(shown, shown.Length)) * room.Share
		: CEditLinePlacement.Left(((CGuiTextBoxType)GuiType).BorderSize.X);

	/// <summary>How wide the first characters of the shown line are drawn, colour escapes taking no room.</summary>
	private float ShownWidth(string shown, int column)
	{
		return LineWidth(CColouredText.Parse(_font!.Shown(shown[..column])));
	}

	/// <summary>The column of the shown line nearest a point across the box: between the two characters it falls between.</summary>
	private int ColumnAt(float x)
	{
		if (Editor is not { } editor || _font is null)
		{
			return 0;
		}
		string shown = editor.ShownLine;
		float left = EditLeft(shown);
		int best = 0;
		float nearest = float.MaxValue;
		for (int column = 0; column <= shown.Length; column++)
		{
			float distance = Mathf.Abs(left + ShownWidth(shown, column) - x);
			if (distance < nearest)
			{
				nearest = distance;
				best = column;
			}
		}
		return best;
	}

	/// <summary>
	/// A key, before any button's shortcut or the map sees it: the six keys and the characters the box takes go no
	/// further; what it refuses - Escape, Tab, the font's seven, anything with Ctrl but the arrows, Backspace, Delete,
	/// Home, End and the clipboard's four - goes on.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		// A press elsewhere, seen before whatever it lands on: the keyboard is given up and the press goes on.
		if (GivesUpKeyboard && HasKeyboard && @event is InputEventMouseButton { Pressed: true } press
			&& !GetGlobalRect().HasPoint(press.Position) && KeepsKeyboardOver?.Invoke(press.Position) != true && _context is not null)
		{
			if (_isField)
			{
				Leave(takes: true);
			}
			_context.KeyboardFocus = null;
			QueueRedraw();
		}
		if (!HasKeyboard || @event is not InputEventKey { Pressed: true } key || _context?.TypingElsewhere?.Invoke() == true)
		{
			return;
		}
		CEditText editor = Editor!;
		bool shift = key.ShiftPressed;
		bool ctrl = key.CtrlPressed;
		// Ours: the clipboard and the selection. Ctrl and A selects the whole text; Ctrl and C copies what is selected, or
		// the whole text where nothing is, Ctrl and X copies the same and erases it, Ctrl and V pastes at the caret, over
		// what is selected, by the rules of typing (interface.md, section 8).
		if (ctrl && !key.AltPressed && key.Keycode is Key.A or Key.C or Key.X or Key.V)
		{
			if (key.Keycode == Key.A)
			{
				editor.SelectAll();
			}
			else if (key.Keycode == Key.V)
			{
				var pasted = new System.Text.StringBuilder();
				foreach (char character in DisplayServer.ClipboardGet())
				{
					if (CWindows1252.FromUnicode(character) is { } held)
					{
						pasted.Append(held);
					}
				}
				editor.Paste(pasted.ToString());
			}
			else if (editor.HasSelection)
			{
				DisplayServer.ClipboardSet(CWindows1252.ToDisplay(editor.SelectedText));
				if (key.Keycode == Key.X)
				{
					editor.Key(EEditKey.Delete, shift: false, ctrl: false);
				}
			}
			else
			{
				DisplayServer.ClipboardSet(CWindows1252.ToDisplay(editor.Text));
				if (key.Keycode == Key.X)
				{
					editor.Text = "";
				}
			}
			GetViewport().SetInputAsHandled();
			if (editor.Text != _text)
			{
				_text = editor.Text;
				TellSurface();
				Typed?.Invoke();
			}
			QueueRedraw();
			return;
		}
		if (Searches && key.Keycode == Key.Escape)
		{
			GetViewport().SetInputAsHandled();
			LeaveSearch();
			return;
		}
		if (_isField && key.Keycode is (Key.Escape or Key.Enter or Key.KpEnter))
		{
			GetViewport().SetInputAsHandled();
			Leave(takes: key.Keycode != Key.Escape);
			return;
		}
		bool taken = key.Keycode switch
		{
			Key.Left => editor.Key(EEditKey.Left, shift, ctrl),
			Key.Right => editor.Key(EEditKey.Right, shift, ctrl),
			Key.Home => editor.Key(EEditKey.Home, shift, ctrl),
			Key.End => editor.Key(EEditKey.End, shift, ctrl),
			Key.Delete => editor.Key(EEditKey.Delete, shift, ctrl),
			Key.Backspace => editor.Type(CEditText.Backspace, shift, ctrl),
			Key.Enter or Key.KpEnter => editor.Type(CEditText.Enter, shift, ctrl),
			Key.Escape => false,
			_ => key.Unicode is > 0 and <= 0xFFFF && CWindows1252.FromUnicode((char)key.Unicode) is { } typed
				&& editor.Type(typed, shift, ctrl),
		};
		if (!taken)
		{
			if (_isField)
			{
				GetViewport().SetInputAsHandled();          // the space that stops the clock, a map mode's key, a tab's letter
			}
			return;
		}
		GetViewport().SetInputAsHandled();
		if (editor.Text != _text)
		{
			_text = editor.Text;
			TellSurface();
			Typed?.Invoke();
		}
		if (key.Keycode is Key.Enter or Key.KpEnter)
		{
			Entered?.Invoke();
		}
		if (CentresLine)
		{
			editor.ShowCaret();                             // the original's hides from a key; a declared window's stays with what is typed
		}
		QueueRedraw();
	}

	/// <summary>
	/// Whether what is looked for in a list is typed in it: a press anywhere else takes the keyboard from it, and Escape empties
	/// it and leaves it, and goes no further (<c>docs/mechanics/uilanguage.md</c>, section 10.3). Every search box of ours is one.
	/// </summary>
	public bool Searches
	{
		get => _searches;
		set
		{
			_searches = value;
			GivesUpKeyboard = value;
		}
	}

	private bool _searches;

	/// <summary>Where on the screen a press leaves the keyboard with the box though it is not on it: the list that comes up under a search.</summary>
	public System.Func<Vector2, bool>? KeepsKeyboardOver { get; set; }

	/// <summary>The keyboard given up by the box, where it has it.</summary>
	public void LeaveKeyboard()
	{
		if (_context?.KeyboardFocus == this)
		{
			_context.KeyboardFocus = null;
			QueueRedraw();
		}
	}

	/// <summary>Nothing looked for any more: the box empty, the keyboard no longer its.</summary>
	private void LeaveSearch()
	{
		LeaveKeyboard();
		if (_text.Length > 0)
		{
			Text = "";
			Typed?.Invoke();
		}
	}

	/// <summary>The colour of a caret the engine draws itself (<see cref="CGuiTextBoxType.BuiltInCaret"/>).</summary>
	private static readonly Color BuiltInCaretColour = new(0.1f, 0.08f, 0.05f);

	/// <summary>How wide the caret of a box a declared window's style draws the ground of is.</summary>
	private const float CaretWidth = 2f;

	/// <summary>What is selected in a box is drawn over, under its letters - ours, the original's box having no selection.</summary>
	private static readonly Color SelectionColour = new(0.25f, 0.45f, 0.85f, 0.45f);

	/// <summary>
	/// Whether a press of the mouse anywhere but on the box takes the keyboard from it. The original's boxes keep it;
	/// a mod's native page's give it up (<c>docs/mechanics/nativepages.md</c>, section 4).
	/// </summary>
	public bool GivesUpKeyboard { get; set; }

	private bool _hadKeyboard;

	public override void _Process(double delta)
	{
		var started = Debug.CFrameSections.Start();
		ProcessBox(delta);
		Debug.CFrameSections.Stop(ProcessSection, started);
	}

	private void ProcessBox(double delta)
	{
		// The keyboard come or gone - another box took it - the caret is drawn or taken away.
		if (HasKeyboard != _hadKeyboard)
		{
			_hadKeyboard = HasKeyboard;
			if (_hadKeyboard && CentresLine)
			{
				Editor!.ShowCaret();                        // there at once, and not wherever its blink was left
			}
			QueueRedraw();
			TellSurface();                                  // the state `focus` of a declared window's style
		}
		if (HasKeyboard)
		{
			bool shown = Editor!.CaretShown;
			Editor.Tick(delta);
			if (shown != Editor.CaretShown)
			{
				QueueRedraw();
			}
		}
	}

	/// <summary>What the box shows. Setting it to what it already shows does nothing.</summary>
	public string Text
	{
		get => _text;
		set
		{
			if (value == _text)
			{
				return;
			}
			_text = value;
			if (Editor is not null)
			{
				Editor.Text = value;
			}
			Relayout();
			TellSurface();
		}
	}

	/// <summary>
	/// A text as this box would break it into lines, each carrying on the colour the one before ended in: for a caller
	/// that gives a line a row of its own, as the connect log does.
	/// </summary>
	public List<string> Broken(string text)
	{
		return new List<string>(CColouredText.CarryColour(Lines(text), _font is null ? null : _font.ChangesColour));
	}

	/// <summary>The text laid out again, and what its lines are drawn on sized to it.</summary>
	private void Relayout()
	{
		_lines.Clear();
		foreach (string line in CColouredText.CarryColour(Lines(_text), _font is null ? null : _font.ChangesColour))
		{
			_lines.Add(CColouredText.Parse(line));
		}
		// Ours: a box a mod keeps to one line draws a line wider than its room smaller (CGuiType.OneLine).
		_squeeze = 1f;
		var type = (CGuiTextBoxType)GuiType;
		if (type.OneLine && _font is not null)
		{
			float room = (LaidOutWidth ?? type.MaxWidth) - 2f * type.BorderSize.X;
			float widest = Widest();
			_squeeze = room > 0f && widest > room ? room / widest : 1f;
		}
		Clip();
		Redraw();
	}

	/// <summary>The width a screen that lays a box out itself gives it, for breaking, cutting and placing its lines, in place of its file's: the Statistics screen's cells.</summary>
	public float? LaidOutWidth
	{
		get => _laidOutWidth;
		set
		{
			_laidOutWidth = value;
			if (Editor is { } editor && value is { } wide)
			{
				editor.InnerWidth = wide - 2f * ((CGuiTextBoxType)GuiType).BorderSize.X;
			}
			Clip();
		}
	}

	private float? _laidOutWidth;

	/// <summary>
	/// Whether an edit box's line stands in the middle of the room the box has, its caret on it, and not by the original's
	/// arithmetic of its file's height and border: one the interface language lays out.
	/// </summary>
	public bool CentresLine
	{
		get => _centresLine;
		set
		{
			if (_centresLine != value)
			{
				_centresLine = value;
				if (value && _watch is null)
				{
					AddChild(_watch = new CPixelWatch { Shifted = QueueRedraw }, false, InternalMode.Back);
				}
				QueueRedraw();
			}
		}
	}

	private bool _centresLine;

	/// <summary>Has the line set on the pixels again where its window has moved under it: one a declared window lays out, which slide in.</summary>
	private CPixelWatch? _watch;

	/// <summary>
	/// A textBoxType's width and height as its font takes them: its file's, or the screen's width, with a box of fixed
	/// size given its picture's where it gives nought (<see cref="CTextBoxPlacement.Size"/>).
	/// </summary>
	private (int Width, int Height) FontSize()
	{
		var type = (CGuiTextBoxType)GuiType;
		int width = LaidOutWidth is { } laidOut ? (int)laidOut : type.MaxWidth;
		return CTextBoxPlacement.Size(width, type.MaxHeight, type.FixedSize, type.BorderSize.X, type.BorderSize.Y,
			_background?.Width, _background?.Height);
	}

	/// <summary>Whether a textBoxType's lines are laid out in a picture of the box's size (<see cref="CTextBoxPlacement.Fits"/>).</summary>
	private bool Fits()
	{
		(int width, int height) = FontSize();
		return CTextBoxPlacement.Fits(width, height, ((CGuiTextBoxType)GuiType).FixedSize);
	}

	/// <summary>Sizes what a textBoxType's lines are drawn on to the part of the original's picture of them that is shown.</summary>
	private void Clip()
	{
		if (_clip is null || _font is null)
		{
			return;
		}
		var type = (CGuiTextBoxType)GuiType;
		(int width, int height) = FontSize();
		(float shownWidth, float shownHeight) = CTextBoxPlacement.Shown(Fits(), width, height, type.BorderSize.X,
			type.BorderSize.Y, Widest(), _lines.Count, _font.LineHeight);
		_clip.Position = Vector2.Zero;
		_clip.Size = new Vector2(Mathf.Max(0f, shownWidth), Mathf.Max(0f, shownHeight));
	}

	/// <summary>How wide a laid-out line is drawn.</summary>
	private float LineWidth(List<CTextRun> line)
	{
		float width = 0f;
		foreach (CTextRun run in line)
		{
			width += CTextIcons.Measure(run.Text, _font!.Width);
		}
		return width * _squeeze;
	}

	/// <summary>
	/// Ours: how much smaller than its font the text of a box kept to one line is drawn so that it fits its room, 1 where
	/// it fits as it is (<see cref="CGuiType.OneLine"/>).
	/// </summary>
	private float _squeeze = 1f;

	/// <summary>The widest of the laid-out lines.</summary>
	private float Widest()
	{
		float widest = 0f;
		foreach (List<CTextRun> line in _lines)
		{
			widest = Mathf.Max(widest, LineWidth(line));
		}
		return widest;
	}

	/// <summary>
	/// The width an <c>instantTextBoxType</c> of no <c>maxWidth</c> is given by the object that draws it, after the cut
	/// of a box of fixed size and before its font breaks the text (<c>reversing/findings/FINDINGS-textdraw.md</c>,
	/// section 1). No file in the base game has one.
	/// </summary>
	public const float InstantDefaultWidth = 200f;

	/// <summary>
	/// The text as the original's font lays it out (<c>docs/mechanics/interface.md</c>, section 6): a box of fixed size
	/// cut first (<see cref="CFixedSizeCut"/>), then broken at its width whatever its height, the lines running on down
	/// past it - an <c>instantTextBoxType</c>'s by <see cref="CFontLineBreak"/>, a <c>textBoxType</c>'s by
	/// <see cref="CTextBoxLineBreak"/>. An edit box shows one line of its text layout's (<see cref="EditLines"/>).
	/// </summary>
	private List<string> Lines(string text)
	{
		var type = (CGuiTextBoxType)GuiType;
		if (_font is null)
		{
			return new List<string>(text.Split('\n'));
		}
		// The box holds its text as the game holds it; it is laid out as it is drawn (CGuiFont.Shown).
		text = _font.Shown(text);
		if (type.IsEdit)
		{
			return EditLines(text);
		}
		// Ours: a box a mod keeps to one line is not broken; it is drawn smaller where too wide (Relayout).
		if (type.OneLine)
		{
			return new List<string> { text.Replace('\n', ' ') };
		}
		CGuiFont font = _font;
		float Measure(string run) => CTextIcons.Measure(run, font.Width);
		if (type.IsInstant)
		{
			float width = LaidOutWidth ?? type.MaxWidth;
			if (type.FixedSize)
			{
				text = CFixedSizeCut.Cut(text, width, type.MaxHeight, type.BorderSize.X, font.LineHeight, Measure);
			}
			return CFontLineBreak.Break(text, width == 0f ? InstantDefaultWidth : width, type.BorderSize.X, Measure);
		}

		// A textBoxType is cut only where it has a height, its picture's where it gives none and is of fixed size.
		(int boxWidth, int boxHeight) = FontSize();
		if (type.FixedSize && boxHeight != 0)
		{
			text = CFixedSizeCut.Cut(text, boxWidth, boxHeight, type.BorderSize.X, font.LineHeight, Measure);
		}
		return CTextBoxLineBreak.Break(text, boxWidth, type.BorderSize.X, Measure);
	}

	/// <summary>
	/// How tall the box's text is drawn: its lines and its border above and below. A box of no
	/// height in its file - a popup's lines - is as tall as this, and the next placed under it.
	/// </summary>
	public float DrawnHeight => _font is null ? 0f : _lines.Count * _font.LineHeight + 2f * ((CGuiTextBoxType)GuiType).BorderSize.Y;

	/// <summary>How many lines the box's text is drawn in.</summary>
	public int LineCount => _lines.Count;

	/// <summary>
	/// How many lines a text would come to in this box were none dropped: a <c>textBoxType</c> reads its text for 55
	/// lines and no further (<see cref="CTextBoxLineBreak.MostLines"/>), so what it draws does not say how much there was.
	/// </summary>
	public int LinesInAll(string text)
	{
		var type = (CGuiTextBoxType)GuiType;
		if (_font is null || type.IsEdit || type.IsInstant)
		{
			return Lines(text).Count;
		}
		CGuiFont font = _font;
		(int boxWidth, int boxHeight) = FontSize();
		if (type.FixedSize && boxHeight != 0)
		{
			return Lines(text).Count;
		}
		return CTextBoxLineBreak.Break(font.Shown(text), boxWidth, type.BorderSize.X, run => CTextIcons.Measure(run, font.Width), int.MaxValue).Count;
	}

	/// <summary>How tall one line of the box's text is; nought with no font.</summary>
	public float LineHeight => _font is null ? 0f : _font.LineHeight;

	/// <summary>The border the box keeps above its text, and as much below.</summary>
	public float BorderHeight => ((CGuiTextBoxType)GuiType).BorderSize.Y;

	/// <summary>
	/// What an edit box that takes no typing shows of a text a screen sets: the line of its text layout the caret is on,
	/// the box's width less twice its border the layout's room (<see cref="CTextLayoutLineBreak"/>) - and a set text leaves
	/// the caret at its end, so the last line (<c>interface.md</c>, section 8).
	/// </summary>
	private List<string> EditLines(string text)
	{
		var type = (CGuiTextBoxType)GuiType;
		CGuiFont font = _font!;
		float inside = (LaidOutWidth ?? type.MaxWidth) - 2f * type.BorderSize.X;
		List<string> lines = CTextLayoutLineBreak.Break(text, inside, run => CTextIcons.Measure(run, font.Width));
		return new List<string> { lines[^1] };
	}

	/// <summary>
	/// The whole text of an edit box the interface language lays out, where it is not on one line and nobody types in it: it is
	/// drawn cut then, with three dots, and not by the line its caret was left on. Null where all of it is seen.
	/// </summary>
	public string? CutText => CentresLine && !HasKeyboard && Editor is { } editor && _font is not null && editor.Lines().Count > 1
		&& _text.Length > 0 ? _text : null;

	private string Shortened(string text, float room)
	{
		text = text.Replace('\n', ' ');
		for (int keep = text.Length; keep > 0; keep--)
		{
			string tried = keep == text.Length ? text : text[..Interface.Ui.Layout.CUiTextPictures.Cut(text, keep)].TrimEnd() + "...";
			if (LineWidth(CColouredText.Parse(_font!.Shown(tried))) <= room)
			{
				return tried;
			}
		}
		return "";
	}

	/// <summary>The box's <c>maxWidth</c> as its file gives it, border and all.</summary>
	public float MaxWidth => ((CGuiTextBoxType)GuiType).MaxWidth;

	/// <summary>How wide a text is in the box's font, colour escapes and all as given; nought with no font.</summary>
	public float Measure(string text) => _font is null ? 0f : CTextIcons.Measure(_font.Shown(text), _font.Width);

	/// <summary>
	/// A paragraph laid out by the original's text layout in the box's font at the box's <c>maxWidth</c>, however tall the
	/// box (<see cref="CTextLayoutLineBreak"/>): for a list that makes a row of each piece, as the diplomacy screen's
	/// status list does.
	/// </summary>
	public IEnumerable<string> Pieces(string paragraph)
	{
		var type = (CGuiTextBoxType)GuiType;
		if (_font is null || type.MaxWidth <= 0)
		{
			return new[] { paragraph };
		}
		CGuiFont font = _font;
		return CTextLayoutLineBreak.Break(font.Shown(paragraph), type.MaxWidth, text => CTextIcons.Measure(text, font.Width));
	}

	private static readonly int DrawSection = Debug.CFrameSections.Register("text boxes drawn");
	private static readonly int ProcessSection = Debug.CFrameSections.Register("text boxes processed");

	public override void _Draw()
	{
		if (IsBare)
		{
			return;
		}
		var started = Debug.CFrameSections.Start();
		DrawBox();
		Debug.CFrameSections.Stop(DrawSection, started);
	}

	private void DrawBox()
	{
		if (_font is null)
		{
			return;
		}
		_watch?.Drawn();
		var type = (CGuiTextBoxType)GuiType;
		// An edit box's picture: drawn where the original puts the object that draws its line, the border in, and as large
		// as that object shows - the box less the border once (interface.md, section 8).
		if (type.IsEdit && DrawsPicture && _picture is { } picture)
		{
			(float shownWidth, float shownHeight) = CTextBoxPlacement.Shown(true, type.MaxWidth, type.MaxHeight,
				type.BorderSize.X, type.BorderSize.Y, 0f, 0, 0f);
			DrawPicture(this, picture, new Vector2(type.BorderSize.X, type.BorderSize.Y), shownWidth, shownHeight,
				type.BorderSize.X, type.BorderSize.Y);
		}
		// An edit box's line stands as the original's object that draws it places a textBoxType's line that fits: the
		// border in twice across, and down the border twice or, with a picture behind it, the border and half of what the
		// box's height leaves the line - a unit lower here where there is no picture (CEditLinePlacement; interface.md,
		// section 8). A font = { } entry's routine never centres it: the border twice down too. It shows one line, set left
		// whatever the box's format.
		if (type.IsEdit)
		{
			bool hasPicture = _picture is not null;
			float left = CEditLinePlacement.Left(type.BorderSize.X);
			float top = CentresLine ? CEditLinePlacement.CentredTop(Size.Y, _font.LineHeight)
				: _font.TrueType ? CEditLinePlacement.TrueTypeTop(type.BorderSize.Y)
				: CEditLinePlacement.Top(type.MaxWidth, type.MaxHeight, type.BorderSize.Y, _font.LineHeight, hasPicture);

			// A box that takes typing shows the line its caret is on and only that, and the caret while it has the
			// keyboard: the `cursor` sprite past the border by the width before it and 3, a line's height down for each
			// line above.
			if (Editor is not null)
			{
				// The line is drawn by the font as a textBoxType's text is, its colour escapes obeyed and taking no room - a
				// brigade's name of BlackICE's, `§RBenito Mussolini§W`, red on the brigade card (section 8).
				// The box edits its text as the game holds it, a byte at a time; what it draws is that text as it is drawn,
				// so a Chinese name shows as itself and the caret, counted in bytes, may stand inside a character.
				string shown = CutText is null ? Editor.ShownLine : Shortened(_text, Size.X - left - type.BorderSize.X);
				left = _insets is null ? left : EditLeft(shown);
				// Ours: what is selected of the line, behind its letters, while the box has the keyboard.
				if (HasKeyboard && Editor.ShownSelection is var (from, to))
				{
					float start = left + ShownWidth(shown, from);
					DrawRect(new Rect2(start, top, ShownWidth(shown, to) + left - start, _font.LineHeight), SelectionColour);
				}
				DrawLine(this, CColouredText.Parse(_font.Shown(shown)), left, top);
				if (HasKeyboard && Editor.CaretShown && !DrawsPicture)
				{
					// On a ground of a style's own, light or dark: in the colour the letters are read in there, where the other
					// two are brown ones for paper.
					float at = left + LineWidth(CColouredText.Parse(_font.Shown(shown[..Editor.CaretColumn]))) + 1f;
					DrawRect(new Rect2(at, top, CaretWidth, _font.LineHeight), Colour ?? _font.Color);
				}
				else if (HasKeyboard && Editor.CaretShown && type.BuiltInCaret)
				{
					// An enhanced game's own: a line at the end of what stands before the caret, the text's line tall.
					float at = left + LineWidth(CColouredText.Parse(_font.Shown(shown[..Editor.CaretColumn]))) + 1f;
					DrawRect(new Rect2(at, top + 1f, 1f, _font.LineHeight - 2f), BuiltInCaretColour);
				}
				else if (HasKeyboard && Editor.CaretShown && _context?.Sprites.Find("cursor") is { } sprite
					&& _context.Textures.Load(sprite) is { } caret)
				{
					float across = type.BorderSize.X + LineWidth(CColouredText.Parse(_font.Shown(shown[..Editor.CaretColumn]))) + 3f;
					float down = CEditLinePlacement.CaretTop(type.BorderSize.Y, _font.LineHeight, Editor.CaretRow, hasPicture);
					if (CentresLine)
					{
						across += left - type.BorderSize.X - 2f;
						down = top + Mathf.Floor((_font.LineHeight - caret.GetHeight()) / 2f);
					}
					DrawTexture(caret, new Vector2(across, down), Colour ?? Colors.White);
				}
				return;
			}
			foreach (List<CTextRun> line in _lines)
			{
				DrawLine(this, line, left, top);
				top += _font.LineHeight;
			}
			return;
		}

		// A textBoxType's lines are drawn on the child that cuts them off (DrawClipped).
		if (_clip is not null)
		{
			return;
		}
		float y = type.BorderSize.Y;
		float widest = Widest();
		foreach (List<CTextRun> line in _lines)
		{
			float x = CGuiLayout.TextStart(type.Format, type.Orientation, type.BorderSize.X, type.MaxWidth, LineWidth(line), widest);
			DrawLine(this, line, x, y);
			y += _font.LineHeight;
		}
	}

	/// <summary>One laid-out line, its colour escapes obeyed, from its left end and its top.</summary>
	private void DrawLine(CanvasItem item, List<CTextRun> line, float x, float top)
	{
		Color plain = Colour ?? _font!.Color;
		Color colour = plain;
		float s = _squeeze;
		if (s < 1f)
		{
			// Drawn smaller about the box's corner, the line kept in the middle of its own height.
			item.DrawSetTransform(Vector2.Zero, 0f, new Vector2(s, s));
			x /= s;
			top = (top + (1f - s) * _font!.LineHeight * 0.5f) / s;
		}
		foreach (CTextRun run in line)
		{
			colour = _font!.RunColour(run.Colour, colour, plain);
			x = _context is null ? x : _context.TextIcons.Draw(item, _font!, run.Text, x, top, colour);
		}
		if (s < 1f)
		{
			item.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
		}
	}

	/// <summary>
	/// A textBoxType's lines, placed as the original's font places them in the picture it draws them into
	/// (<see cref="CTextBoxPlacement"/>), on the child that is as large as the part of that picture shown.
	/// </summary>
	private void DrawClipped()
	{
		if (_font is null || _clip is null)
		{
			return;
		}
		var type = (CGuiTextBoxType)GuiType;
		if (_picture is { } picture)
		{
			DrawPicture(_clip, picture, Vector2.Zero, _clip.Size.X, _clip.Size.Y, type.BorderSize.X, type.BorderSize.Y);
		}
		(int width, int height) = FontSize();
		bool fits = Fits();
		float top = CTextBoxPlacement.Top(fits, _background is not null, height, type.BorderSize.Y, _lines.Count, _font.LineHeight);
		foreach (List<CTextRun> line in _lines)
		{
			float x = CTextBoxPlacement.LineStart(type.Format, fits, width, type.BorderSize.X, LineWidth(line));
			DrawLine(_clip, line, x, top);
			top += _font.LineHeight;
		}
	}
}
