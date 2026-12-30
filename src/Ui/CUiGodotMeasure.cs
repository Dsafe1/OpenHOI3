using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;

namespace OpenHOI3.Ui;

/// <summary>
/// How large a text is, answered from Godot's own shaping (<c>docs/mechanics/uilanguage.md</c>, section 10.1): Yoga's
/// measure function, a width and a mode in, a size and a count of lines out. A run's width is the typeface's shaped width
/// at the size, in whole sizes as Godot draws them, plus the style's spacing after every character but the last; with
/// <c>figures = tabular</c> every digit takes the widest digit's advance. Lines are broken greedily by words
/// (<see cref="CUiWordWrap"/>), the same breaking the surface draws by, so what is measured is what is drawn. Colour
/// escapes draw nothing. A run's width is kept once measured: a window laid out again measures nothing it measured before.
/// </summary>
public sealed class CUiGodotMeasure : IUiTextMeasure
{
	private const int Kept = 8192;

	private readonly CUiTypefaces _faces;
	private readonly Dictionary<(string, Interface.Ui.Tokens.CUiFontToken, bool, double, bool, int), double> _widths = new();

	public CUiGodotMeasure(CUiTypefaces faces)
	{
		_faces = faces;
	}

	/// <summary>The whole size Godot draws a text of so many units at.</summary>
	public static int FontSize(double size) => Math.Max(1, (int)Math.Round(size));

	/// <summary>A line's height at a size.</summary>
	public double LineHeight(CUiTextStyle style, double size) => style.LineHeight(size, Own(style, size));

	/// <summary>The typeface's own height of a line.</summary>
	private double Own(CUiTextStyle style, double size) => CGuiFonts.OwnHeight(_faces.For(style.Font), FontSize(size));

	/// <summary>How far a line's letters stand below its top.</summary>
	public double Ascent(CUiTextStyle style, double size) =>
		CGuiFonts.OwnAscent(_faces.For(style.Font), FontSize(size)) + (LineHeight(style, size) - Own(style, size)) / 2;

	/// <summary>How wide a run of text is drawn, its escapes passed over.</summary>
	public double Width(string text, CUiTextStyle style, double size)
	{
		int fontSize = FontSize(size);
		var key = (text, style.Font, style.Upper, style.Spacing, style.Tabular, fontSize);
		if (_widths.TryGetValue(key, out double known))
		{
			return known;
		}
		string plain = CColouredText.Strip(style.Upper ? CUiTextPictures.Upper(text) : text);
		double width = plain.Length == 0 ? 0 : CUiTextPictures.Width(plain, style.PicturesAt(fontSize), style.Spacing, words => Words(words, style, fontSize));
		if (_widths.Count >= Kept)
		{
			_widths.Clear();
		}
		_widths[key] = width;
		return width;
	}

	private double Words(string plain, CUiTextStyle style, int fontSize)
	{
		Font font = _faces.For(style.Font);
		double width = 0;
		if (style.Tabular)
		{
			double digit = Digit(font, fontSize);
			foreach (char c in plain)
			{
				width += char.IsAsciiDigit(c) ? digit : Advance(font, c, fontSize);
			}
		}
		else
		{
			width = font.GetStringSize(plain, HorizontalAlignment.Left, -1f, fontSize).X;
		}
		return width + style.Spacing * (plain.Length - 1);
	}

	/// <summary>The widest digit's advance: what every digit takes in a tabular figure.</summary>
	public static double Digit(Font font, int fontSize) => "0123456789".Max(c => Advance(font, c, fontSize));

	public static double Advance(Font font, char c, int fontSize) => font.GetCharSize(c, fontSize).X;

	/// <summary>The lines a text is drawn on at a width; one a paragraph where none is given.</summary>
	public List<string> Lines(string text, CUiTextStyle style, double size, double? width) =>
		CUiWordWrap.Lines(text, run => Width(run, style, size), width);

	public CUiTextSize Measure(string text, CUiTextStyle style, double size, double width, EUiMeasureMode mode)
	{
		double lineHeight = LineHeight(style, size);
		double Run(string run) => Width(run, style, size);
		if (mode == EUiMeasureMode.Unbounded)
		{
			List<string> lines = CUiWordWrap.Lines(text, Run, null);
			return new CUiTextSize(lines.Max(Run), lines.Count * lineHeight, lines.Count);
		}
		if (width <= 0)
		{
			double widest = CUiWordWrap.WidestWord(text, Run);
			List<string> words = CUiWordWrap.Lines(text, Run, 0);
			return new CUiTextSize(widest, words.Count * lineHeight, words.Count);
		}
		List<string> wrapped = CUiWordWrap.Lines(text, Run, width);
		double used = wrapped.Max(Run);
		return new CUiTextSize(mode == EUiMeasureMode.Exactly ? width : used, wrapped.Count * lineHeight, wrapped.Count);
	}
}
