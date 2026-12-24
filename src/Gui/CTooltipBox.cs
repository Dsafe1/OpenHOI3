using System.Collections.Generic;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;
using OpenHOI3.Interface;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Interface.Tooltips.Tables;
using OpenHOI3.Sim;

namespace OpenHOI3.Gui;

/// <summary>
/// The one box every tooltip is shown in: the <c>ToolTip</c> text box of
/// <c>interface/core.gui</c>, its picture behind it. It grows to its text, which is laid
/// out at its most less three borders by the original's text layout
/// (<see cref="CTextLayoutLineBreak"/>). See <c>docs/mechanics/tooltips.md</c>,
/// sections 1 and 3.
/// </summary>
public partial class CTooltipBox : Control
{
	/// <summary>The name the interface files give the box.</summary>
	public const string TypeName = "ToolTip";

	/// <summary>The style of a mod's interface language its ground is drawn in, where the mod declares one.</summary>
	public const string StyleName = "tooltip";

	/// <summary>
	/// The style of it a divider is drawn in, a unit high and as wide as the text, where the mod has a style for the box; a
	/// quiet line of the words' own colour where it has none for this.
	/// </summary>
	public const string DividerStyleName = "tooltip_divider";

	/// <summary>How much of the words' colour a divider has where the mod has no style for it.</summary>
	private const float PlainDivider = 0.3f;

	private CGuiTextBoxType _type = null!;
	private CGuiFont? _font;

	/// <summary>The font its box is declared with; <see cref="_font"/> is the look's in its place where the style sets one.</summary>
	private CGuiFont? _declared;

	/// <summary>The look <see cref="_font"/> was taken from.</summary>
	private Interface.Ui.Tokens.CUiLook? _fontOf;

	private CGuiContext _context = null!;
	private string _text = "";
	private readonly List<CLine> _lines = new();
	private readonly List<CTooltipTableLayout> _tables = new();
	private CTooltipWindow _window;
	private List<CTextRun>? _above;
	private List<CTextRun>? _below;
	private string _aboveText = "";
	private string _belowText = "";
	private float _widest;
	private Ui.CUiClient? _look;
	private readonly List<Control> _dividers = new();

	/// <summary>
	/// A line of the box: a line of text in its runs, or a row of one of the text's tables
	/// (<see cref="CTooltipTableText"/>), or a divider (<see cref="CTooltipDivider"/>), each a line high like any other.
	/// </summary>
	private readonly record struct CLine(List<CTextRun>? Runs, int Table, int Row)
	{
		public bool Divides => Runs is null && Table < 0;
	}

	/// <summary>The box the install declares, or null - said once - where it declares none.</summary>
	public static CTooltipBox? Create(CGuiContext context)
	{
		if (context.Types.Find(TypeName) is not CGuiTextBoxType type)
		{
			CDiagnostics.Problem($"interface: no text box '{TypeName}' is declared, so there are no tooltips");
			return null;
		}
		var box = new CTooltipBox { Name = "TooltipBox" };
		box.Initialise(type, context);
		return box;
	}

	private void Initialise(CGuiTextBoxType type, CGuiContext context)
	{
		_type = type;
		_context = context;
		MouseFilter = MouseFilterEnum.Ignore;
		Visible = false;
		_font = _declared = context.Fonts.Find(type.Font);
		if (_font is null)
		{
			CDiagnostics.Problem(type.File, type.Line, $"interface: '{type.Name}' names the font '{type.Font}', which could not be loaded");
		}

		// A mod's style of the interface language behind the text in the picture's place (uilanguage.md, section 16).
		if (context.UiLanguage is { } language && language.Set.Styles.ContainsKey(StyleName))
		{
			_look = language;
			AddChild(new Ui.CUiPlate(language, StyleName));
			return;
		}

		// Its picture, drawn behind the text in nine parts as the original's font draws a textBoxType's (_Draw) - or, where a
		// mod names a scene for the box in its scenes.txt, that scene behind the text in the picture's place.
		if (context.WindowScenes.Find(TypeName) is { } declared && MakeBackdrop(declared))
		{
			return;
		}
		if (type.TextureFile.Length > 0)
		{
			_picture = context.Textures.LoadFromGamePath(type.TextureFile, type.File, type.Line);
		}
	}

	/// <summary>
	/// A mod's scene drawn behind the tooltip's text in place of its picture (frontendlook.md, section 10): laid over the
	/// whole box as the box grows and shrinks with its text, taking no mouse, its script told the box by
	/// <c>openhoi_ready(box)</c>, and run while the interface is held - it reads nothing of the game. False where it will
	/// not load, the picture then drawn.
	/// </summary>
	private bool MakeBackdrop(Content.Frontend.CWindowScene declared)
	{
		Node? root = null;
		try
		{
			root = ResourceLoader.Load<PackedScene>(declared.Path, "PackedScene", ResourceLoader.CacheMode.Reuse)?.Instantiate();
		}
		catch (System.Exception e)
		{
			CDiagnostics.Problem($"interface: the tooltip's scene '{declared.Scene}' could not be loaded: {e.Message}; its picture is drawn");
			return false;
		}
		if (root is not Control backdrop)
		{
			root?.QueueFree();
			CDiagnostics.Problem($"interface: the tooltip's scene '{declared.Scene}' could not be loaded as a control; its picture is drawn");
			return false;
		}
		backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		backdrop.ShowBehindParent = true;
		backdrop.MouseFilter = MouseFilterEnum.Ignore;
		backdrop.ProcessMode = ProcessModeEnum.Always;
		AddChild(backdrop);
		if (backdrop.HasMethod("openhoi_ready"))
		{
			backdrop.Call("openhoi_ready", this);
		}
		return true;
	}

	/// <summary>For the tooltip's scene: a mod file on disk, as a window's <c>ModFile</c>.</summary>
	public string ModFile(string gameRelative) => _context.Directories?.Resolve(gameRelative) ?? gameRelative;

	private Texture2D? _picture;

	/// <summary>The theme's ground its style begins (<c>uilanguage.md</c>, section 8.6), whose colours its words' escapes have.</summary>
	private string _ground = "";

	/// <summary>
	/// How high the box may be on a screen so high: a share of it where a mod declares the box's look - its theme's, or
	/// <see cref="CTooltipScroll.Share"/> - and null, the whole screen, where none does.
	/// </summary>
	public float? Tallest(float screen) => _look is null ? null
		: (float)CTooltipScroll.Tallest(screen, _look.Look.Number(CTooltipScroll.ShareToken, CTooltipScroll.Share));

	/// <summary>
	/// Its words in the typeface, the size and the leading the style's <c>text</c> gives, as the mod's windows are written:
	/// at the typeface's own widths, where the font a <c>.gui</c> file names is narrowed to the widths of its descriptor
	/// (<see cref="CGuiFont.Narrowing"/>). The declared font where the style says nothing of the words, and in a game whose
	/// texts are read in another charset. True where that changed since the text was laid out: another density, another theme.
	/// </summary>
	private bool TakeFont()
	{
		if (_look is not { } client || ReferenceEquals(_fontOf, client.Look) || _declared is { Reads: not null } or { WrittenAdvance: not null })
		{
			return false;
		}
		_fontOf = client.Look;
		var node = new Interface.Ui.Tree.CUiTreeNode(client.Set.Registry.Kinds["free"], Content.Ui.Values.CUiProps.Empty, "", 0,
			System.Array.Empty<Content.Ui.CUiWhen>());
		Interface.Ui.Styles.CUiTextStyle words = new Interface.Ui.Styles.CUiStyleSheet(client.Look, null, client.StyleChains)
			.Compute(StyleName, null, null, node).Text;
		_ground = words.Ground;
		if (ReferenceEquals(words.Font, Interface.Ui.Tokens.CUiFontToken.Shipped))
		{
			_font = _declared;
			return true;
		}
		_font = new CGuiFont
		{
			Name = StyleName, FontName = StyleName, TrueType = true, Font = client.Faces.For(words.Font), Size = Ui.CUiGodotMeasure.FontSize(words.Size),
			Ascent = (float)client.Measure.Ascent(words, words.Size), LineHeight = (float)client.Measure.LineHeight(words, words.Size),
			Color = new Color((float)words.Colour.R, (float)words.Colour.G, (float)words.Colour.B, (float)words.Colour.A),
			SharedColours = _declared?.SharedColours,
		};
		return true;
	}

	/// <summary>
	/// Shows a text, or hides the box for an empty one. The text it shows already is left
	/// as it is.
	/// </summary>
	public void Show(string text)
	{
		Visible = text.Length > 0;
		if (!TakeFont() && text == _text)
		{
			return;
		}
		_text = text;
		_lines.Clear();
		_tables.Clear();
		_sized = false;
		// An enhanced game's tables: taken out, a line put in for each row, and laid out in cells (builtin.md, section 8).
		text = CTooltipTableText.Placeholders(text, out List<CTooltipTable> tables);
		foreach (CTooltipTable table in tables)
		{
			_tables.Add(CTooltipTableLayout.Lay(_font is null ? table : table.Map(_font.Shown), Measure));
		}
		// The dates in it as the mod's theme has them (uilanguage.md, section 8.2).
		if (_look is not null)
		{
			text = _look.Drawn(text);
		}
		// Held as the game holds it; laid out as it is drawn (CGuiFont.Shown).
		if (_font is not null)
		{
			text = _font.Shown(text);
		}
		// A line of dashes is a line drawn across the box where a mod has the box in a look of its own.
		if (_look is not null)
		{
			text = CTooltipDivider.Marked(text);
		}
		// The original lays the text out at the box's most less three borders and sets what that gives into the box, whose
		// font draws it as one text: no line is broken again there, and a colour runs on over a break. Ours: a line cut for
		// its width keeps its indent, so an indented condition, effect or unit type's figures stay indented.
		float wrap = CTooltipText.WrapWidth(_type.MaxWidth, _type.BorderSize.X);
		IEnumerable<string> laidOut = _font is null ? text.Split('\n') : CTextLayoutLineBreak.Break(text, wrap, Measure, keepIndent: true);
		float widest = 0f;
		foreach (string line in CColouredText.CarryColour(laidOut, _font is null ? null : _font.ChangesColour))
		{
			if (CTooltipTableText.TryRow(line, out int table, out int row) && table < _tables.Count
				&& row < _tables[table].Table.Rows.Count)
			{
				_lines.Add(new CLine(null, table, row));
				widest = Mathf.Max(widest, _tables[table].Width);
				continue;
			}
			if (_look is not null && CTooltipDivider.Is(line))
			{
				_lines.Add(new CLine(null, -1, -1));
				continue;
			}
			List<CTextRun> runs = CColouredText.Parse(line);
			_lines.Add(new CLine(runs, -1, -1));
			widest = Mathf.Max(widest, Width(runs));
		}

		_widest = widest;
		ShowLines(CTooltipWindow.Whole(_lines.Count), "", "");
	}

	/// <summary>The text shown, whole.</summary>
	public string Words => _text;

	/// <summary>How many lines the text shown is laid out in.</summary>
	public int LineCount => _lines.Count;

	/// <summary>How many lines a box of at most this height has room for.</summary>
	public int Room(float height)
	{
		float lineHeight = _font?.LineHeight ?? 0f;
		return lineHeight <= 0f ? int.MaxValue : (int)((height - 2 * _type.BorderSize.Y) / lineHeight);
	}

	/// <summary>
	/// Shows some of the text's lines: an enhanced game's scrolling of a text taller than the screen
	/// (<see cref="CTooltipScroll"/>). Where lines are left out above or below, the line given stands for them.
	/// </summary>
	public void ShowLines(CTooltipWindow window, string above, string below)
	{
		if (window.Above == 0)
		{
			above = "";
		}
		if (window.Below == 0)
		{
			below = "";
		}
		if (window == _window && above == _aboveText && below == _belowText && _above is null == (above.Length == 0)
			&& _below is null == (below.Length == 0) && _sized)
		{
			return;
		}
		_window = window;
		_aboveText = above;
		_belowText = below;
		_above = above.Length == 0 ? null : CColouredText.Parse(_font is null ? above : _font.Shown(above));
		_below = below.Length == 0 ? null : CColouredText.Parse(_font is null ? below : _font.Shown(below));
		float widest = _widest;
		int shown = window.Count;
		foreach (List<CTextRun>? extra in new[] { _above, _below })
		{
			if (extra is not null)
			{
				widest = Mathf.Max(widest, Width(extra));
				shown++;
			}
		}
		// Ours: the box is its text with the border all round. Where the original puts the
		// text inside its box was not read.
		float lineHeight = _font?.LineHeight ?? 0f;
		Size = new Vector2(Mathf.Ceil(widest) + 2 * _type.BorderSize.X,
			Mathf.Ceil(shown * lineHeight) + 2 * _type.BorderSize.Y);
		_sized = true;
		PlaceDividers();
		QueueRedraw();
	}

	/// <summary>The dividers among the lines shown, each in the mod's style across the middle of its line, no thinner than a pixel of the screen.</summary>
	private void PlaceDividers()
	{
		int placed = 0;
		if (_look is { } look && _font is not null && look.Set.Styles.ContainsKey(DividerStyleName))
		{
			float top = _type.BorderSize.Y + (_above is null ? 0f : _font.LineHeight);
			for (int index = _window.First; index < _window.First + _window.Count && index < _lines.Count; index++, top += _font.LineHeight)
			{
				if (!_lines[index].Divides)
				{
					continue;
				}
				if (placed == _dividers.Count)
				{
					// The plate is as large as what it stands in.
					var made = new Control { Name = "Divider" + placed, MouseFilter = MouseFilterEnum.Ignore };
					made.AddChild(new Ui.CUiPlate(look, DividerStyleName));
					AddChild(made);
					_dividers.Add(made);
				}
				Control divider = _dividers[placed++];
				Rect2 line = DividerAt(top);
				divider.Position = line.Position;
				divider.Size = line.Size;
				divider.Visible = true;
			}
		}
		for (; placed < _dividers.Count; placed++)
		{
			_dividers[placed].Visible = false;
		}
	}

	/// <summary>Where a divider is drawn in the line whose top is given.</summary>
	private Rect2 DividerAt(float top)
	{
		float pixel = IsInsideTree() ? 1f / Mathf.Max(0.01f, GetViewportTransform().Scale.Y) : 1f;
		float high = Mathf.Max(1f, pixel);
		return new Rect2(_type.BorderSize.X, Mathf.Round(top + (_font!.LineHeight - high) / 2f), Size.X - 2 * _type.BorderSize.X, high);
	}

	private bool _sized;

	/// <summary>How wide a text is in the box's font, a flag counting 24 and a counter 30.</summary>
	private float Measure(string text)
	{
		return _font is null ? 0f : CTextIcons.Measure(text, _font.Width);
	}

	private float Width(List<CTextRun> runs)
	{
		float width = 0f;
		foreach (CTextRun run in runs)
		{
			width += Measure(run.Text);
		}
		return width;
	}

	public override void _Draw()
	{
		// The box does not fit - its text is set with no height - so what it shows is its text and the border all round,
		// which is its size, and the picture is drawn over that less two each way (interface.md, section 6).
		if (_picture is { } picture)
		{
			CGuiTextBox.DrawPicture(this, picture, Vector2.Zero, Size.X, Size.Y, _type.BorderSize.X, _type.BorderSize.Y);
		}
		if (_font is null)
		{
			return;
		}
		float top = _type.BorderSize.Y;
		var drawn = new List<CLine>();
		if (_above is not null)
		{
			drawn.Add(new CLine(_above, -1, -1));
		}
		for (int index = _window.First; index < _window.First + _window.Count && index < _lines.Count; index++)
		{
			drawn.Add(_lines[index]);
		}
		if (_below is not null)
		{
			drawn.Add(new CLine(_below, -1, -1));
		}
		foreach (CLine line in drawn)
		{
			if (line.Runs is { } runs)
			{
				DrawRuns(runs, _type.BorderSize.X, top);
			}
			else if (line.Divides)
			{
				if (!_look!.Set.Styles.ContainsKey(DividerStyleName))
				{
					DrawRect(DividerAt(top), _font.Color with { A = _font.Color.A * PlainDivider });
				}
			}
			else
			{
				DrawTableRow(_tables[line.Table], line.Row, top);
			}
			top += _font.LineHeight;
		}
	}

	/// <summary>
	/// An escape's colour: the font's, or where the mod has the box in a look of its own its theme's <c>code_</c> for the letter,
	/// as its windows write the same words with <c>codes = theme</c>.
	/// </summary>
	private Color RunColour(char letter, Color current)
	{
		if (_look?.Look.On(_ground) is { } look && !CTextColours.IsPlain(letter) && look.Has("colour", "code_" + letter))
		{
			Interface.Ui.Tokens.CUiRgba own = look.Colour("code_" + letter);
			return new Color((float)own.R, (float)own.G, (float)own.B, (float)own.A);
		}
		// A theme with every escape in its own colours: a letter it has none for - the original's white - is the words'.
		if (_look?.Look.ThemesCodes == true)
		{
			return _font!.Color;
		}
		return _font!.RunColour(letter, current, _font.Color);
	}

	/// <summary>A line's runs from x, each in its colour: the font's own before any escape.</summary>
	private void DrawRuns(List<CTextRun> runs, float x, float top)
	{
		Color colour = _font!.Color;
		foreach (CTextRun run in runs)
		{
			colour = RunColour(run.Colour, colour);
			x = _context.TextIcons.Draw(this, _font, run.Text, x, top, colour);
		}
	}

	/// <summary>
	/// A table's row, a line high, from the box's left border: its band in the style for its kind, the rules - under the
	/// columns' names, over a total, between the columns but across a group - the table's frame where this row has a part
	/// of it, and its cells' texts where the layout puts them (<c>docs/mechanics/builtin.md</c>, section 8).
	/// </summary>
	private void DrawTableRow(CTooltipTableLayout layout, int index, float top)
	{
		CTooltipTableRow row = layout.Table.Rows[index];
		float left = _type.BorderSize.X;
		float height = _font!.LineHeight;
		var band = new Rect2(left, top, layout.Width, height);
		CBuiltInStyles styles = _context.Types.BuiltInStyles;
		string bandStyle = row.Kind switch
		{
			ETooltipTableRow.Header => CBuiltInStyles.TableHeader,
			ETooltipTableRow.Group => CBuiltInStyles.TableGroup,
			ETooltipTableRow.Total => CBuiltInStyles.TableTotal,
			_ => BodyRow(layout.Table, index) % 2 == 1 ? CBuiltInStyles.TableRowAlt : CBuiltInStyles.TableRow,
		};
		if (styles.Find(bandStyle) is { } style)
		{
			CBuiltInDraw.Draw(this, band, style);
		}
		if (styles.Find(CBuiltInStyles.TableRule)?.Fill.ToGodot() is { A: > 0f } rule)
		{
			if (row.Kind == ETooltipTableRow.Header)
			{
				DrawRect(new Rect2(left, top + height - 1f, layout.Width, 1f), rule);
			}
			if (row.Kind == ETooltipTableRow.Total && index > 0 && layout.Table.Rows[index - 1].Kind != ETooltipTableRow.Total)
			{
				DrawRect(new Rect2(left, top, layout.Width, 1f), rule);
			}
			if (row.Kind != ETooltipTableRow.Group)
			{
				for (int column = 1; column < layout.Lefts.Count; column++)
				{
					DrawRect(new Rect2(left + layout.Lefts[column], top, 1f, height), rule);
				}
			}
		}
		if (styles.Find(CBuiltInStyles.TableFrame) is { BorderWidth: > 0 } frame && frame.Border.ToGodot() is { A: > 0f } edge)
		{
			float width = frame.BorderWidth;
			DrawRect(new Rect2(left, top, width, height), edge);
			DrawRect(new Rect2(band.End.X - width, top, width, height), edge);
			if (index == 0)
			{
				DrawRect(new Rect2(left, top, layout.Width, width), edge);
			}
			if (index == layout.Table.Rows.Count - 1)
			{
				DrawRect(new Rect2(left, top + height - width, layout.Width, width), edge);
			}
		}
		int cells = row.Kind == ETooltipTableRow.Group ? 1 : row.Cells.Count;
		for (int column = 0; column < cells; column++)
		{
			DrawRuns(CColouredText.Parse(row.Cells[column]), left + layout.TextX(index, column), top);
		}
	}

	/// <summary>Which ordinary row this is since the last row of another kind, from nought: every other one is shaded.</summary>
	private static int BodyRow(CTooltipTable table, int index)
	{
		int count = 0;
		for (int before = index - 1; before >= 0 && table.Rows[before].Kind == ETooltipTableRow.Row; before--)
		{
			count++;
		}
		return count;
	}
}
