using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Ui.Styles;

namespace OpenHOI3.FrontEnd;

/// <summary>
/// The front end's credits (<c>docs/mechanics/frontend.md</c>, section 10;
/// <c>reversing/findings/FINDINGS-frontend.md</c>, "The credits screen"): <c>credits.gui</c>'s <c>CreditsWindow</c>,
/// which is nothing but its Back button, and thirty-five text boxes of its <c>CreditsText</c> and
/// <c>CreditsTextBold</c> that are no part of the window, rolling the lines of <c>interface/credits.txt</c> up over
/// whatever the front end shows behind them. Only Back leaves it.
/// </summary>
public sealed partial class CCreditsScreen : Control
{
	private const string WindowName = "CreditsWindow";
	private const string PlainBox = "CreditsText";
	private const string BoldBox = "CreditsTextBold";

	/// <summary>The styles a theme may write its lines and its headings in.</summary>
	private const string LineStyle = "credits_line";
	private const string HeadStyle = "credits_head";

	private readonly CGuiContext _context;
	private readonly Func<byte[]?> _readFile;

	/// <summary>Every line read so far: the original adds the file again at each visit and never empties them.</summary>
	private readonly List<CCreditsLine> _lines = new();

	private readonly CGuiTextBox?[] _boxes = new CGuiTextBox?[CCreditsScroll.SlotCount];
	private readonly int[] _shownLine = new int[CCreditsScroll.SlotCount];
	private CGuiWindow? _window;
	private CCreditsScroll? _scroll;

	/// <param name="readFile">Reads the credits' file, or answers null where there is none.</param>
	public CCreditsScreen(CGuiContext context, Func<byte[]?> readFile)
	{
		_context = context;
		_readFile = readFile;
		Name = "Credits";
		MouseFilter = MouseFilterEnum.Ignore;
		Visible = false;
	}

	/// <summary>Back was pressed, and the view is hidden again.</summary>
	public event Action? BackPressed;

	/// <summary>Whether the install's files declare the window at all.</summary>
	public bool Exists => _context.Types.FindWindow(WindowName) is not null;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	/// <summary>
	/// The view shown, made anew as the original makes it at every visit: the file read and its lines added, the boxes
	/// below the band, the window with its Back button. Ours: with no file, or an empty one, the window is still made, where
	/// the original leaves the player with nothing to press.
	/// </summary>
	public void Open() => Open(inPlace: false);

	/// <summary>Whether the credits are rolling.</summary>
	public bool IsOpen => Visible;

	/// <summary>
	/// The credits rolled; <paramref name="inPlace"/>, over the main menu as it stands - ours, for a mod's section beside
	/// its entries (frontendlook.md, section 4.5): no window, so no Back, and put away by <see cref="Hide"/>.
	/// </summary>
	public void Open(bool inPlace)
	{
		Clear();
		if (_readFile() is { Length: > 0 } file)
		{
			CCreditsText.Append(_lines, file);
		}
		else
		{
			CDiagnostics.Problem($"interface: {CCreditsText.File} could not be read or is empty");
		}
		_scroll = new CCreditsScroll(_lines.Count);
		_window = inPlace ? null : CGuiWindow.Create(_context, WindowName);
		if (_window is not null)
		{
			AddChild(_window);
			if (_window.TryFindButton("back_button") is { } back)
			{
				back.Pressed += Close;
			}
		}
		Array.Fill(_shownLine, -2);
		Visible = true;
		Place();
	}

	/// <summary>The credits put away where they were rolled in place: nothing else is told.</summary>
	public new void Hide()
	{
		Visible = false;
		Clear();
	}

	private void Close()
	{
		Visible = false;
		Clear();
		BackPressed?.Invoke();
	}

	private void Clear()
	{
		for (int i = 0; i < _boxes.Length; i++)
		{
			_boxes[i]?.QueueFree();
			_boxes[i] = null;
		}
		_window?.QueueFree();
		_window = null;
		_scroll = null;
	}

	public override void _Process(double delta)
	{
		if (!Visible || _scroll is null)
		{
			return;
		}
		_scroll.Step((float)delta);
		Place();
	}

	/// <summary>Each box given its line, put at its place below the screen's middle and shown or hidden.</summary>
	private void Place()
	{
		if (_scroll is null)
		{
			return;
		}
		for (int i = 0; i < _boxes.Length; i++)
		{
			CCreditsSlot slot = _scroll.Slots[i];
			if (slot.Line != _shownLine[i])
			{
				// A box that left at the top is let go, and a new one made by its line's kind.
				_boxes[i]?.QueueFree();
				_boxes[i] = slot.Line >= 0 && slot.Line < _lines.Count ? Box(_lines[slot.Line]) : null;
				_shownLine[i] = slot.Line;
			}
			if (_boxes[i] is not { } box)
			{
				continue;
			}
			var type = (CGuiTextBoxType)box.GuiType;
			box.OffsetTop = slot.BoxY;
			box.OffsetBottom = slot.BoxY + type.MaxHeight;
			box.Visible = slot.Shown;
		}
	}

	/// <summary>
	/// Ours: a line in the letters and the colour a theme of the declared interface gives it, by a style of this name
	/// (<c>frontend.md</c>, section 10); in its box's own font where no theme has one. Answers whether it is in capitals.
	/// </summary>
	private bool TakeStyle(CGuiTextBox box, string name)
	{
		if (_context.UiLanguage is not { } look)
		{
			return false;
		}
		var sheet = new CUiStyleSheet(look.Look);
		if (sheet.Chain(name).Count == 0)
		{
			return false;
		}
		CUiTextStyle style = sheet.Compute(name).Text;
		Font face = look.Faces.For(style.Font);
		int size = Math.Max(1, (int)Math.Round(style.Size));
		box.ChangeFont(new CGuiFont
		{
			Name = name, Font = face, Size = size, SharedColours = look.Colours,
			// Its letters stand on the line the box's own stood on, one row over the next.
			Ascent = box.Font?.Ascent ?? CGuiFonts.OwnAscent(face, size), LineHeight = box.Font?.LineHeight ?? CGuiFonts.OwnHeight(face, size),
			Color = new Color((float)style.Colour.R, (float)style.Colour.G, (float)style.Colour.B, (float)style.Colour.A),
		});
		return style.Upper;
	}

	private CGuiTextBox? Box(CCreditsLine line)
	{
		if (_context.Types.Find(line.Bold ? BoldBox : PlainBox) is not CGuiTextBoxType type)
		{
			return null;
		}
		var box = new CGuiTextBox();
		box.Initialise(type, _context);
		bool upper = TakeStyle(box, line.Bold ? HeadStyle : LineStyle);
		box.Text = upper ? line.Text.ToUpperInvariant() : line.Text;
		box.Visible = false;
		AddChild(box);
		return box;
	}
}
