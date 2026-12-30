using System;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui.Styles;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// A measure from advances alone, with no shaping or kerning (<c>docs/mechanics/uilanguage.md</c>, section 20.2): each
/// character's advance at a size, plus the style's spacing after every character but the last, each line
/// <see cref="LineHeight"/> times the size high. Colour escapes draw nothing. With <see cref="CUiTextStyle.Tabular"/> every
/// digit takes the widest digit's advance; with <c>case = upper</c> the capitals are measured. What the check measures
/// with from a typeface's metrics, and the tests with fixed advances.
/// </summary>
public sealed class CUiAdvanceMeasure : IUiTextMeasure
{
	private readonly Func<char, CUiTextStyle, double> _advance;

	/// <param name="advance">A character's advance at a size of one, for a style.</param>
	public CUiAdvanceMeasure(Func<char, CUiTextStyle, double> advance, double lineHeight = 1.25)
	{
		_advance = advance;
		LineHeight = lineHeight;
	}

	/// <summary>A line's height over the size.</summary>
	public double LineHeight { get; }

	public double Width(string text, CUiTextStyle style, double size)
	{
		string plain = CColouredText.Strip(style.Upper ? CUiTextPictures.Upper(text) : text);
		return plain.Length == 0 ? 0 : CUiTextPictures.Width(plain, style.PicturesAt(size), style.Spacing, words => Words(words, style, size));
	}

	private double Words(string plain, CUiTextStyle style, double size)
	{
		double widestDigit = style.Tabular ? "0123456789".Max(digit => _advance(digit, style)) : 0;
		double sum = 0;
		foreach (char c in plain)
		{
			sum += style.Tabular && char.IsAsciiDigit(c) ? widestDigit : _advance(c, style);
		}
		return sum * size + style.Spacing * (plain.Length - 1);
	}

	public CUiTextSize Measure(string text, CUiTextStyle style, double size, double width, EUiMeasureMode mode)
	{
		double lineHeight = style.LineHeight(size, size * LineHeight);
		if (mode == EUiMeasureMode.Unbounded)
		{
			var lines = CUiWordWrap.Lines(text, run => Width(run, style, size), null);
			return new CUiTextSize(lines.Max(line => Width(line, style, size)), lines.Count * lineHeight, lines.Count);
		}
		if (width <= 0)
		{
			double widest = CUiWordWrap.WidestWord(text, run => Width(run, style, size));
			var words = CUiWordWrap.Lines(text, run => Width(run, style, size), 0);
			return new CUiTextSize(widest, words.Count * lineHeight, words.Count);
		}
		var wrapped = CUiWordWrap.Lines(text, run => Width(run, style, size), width);
		double used = wrapped.Max(line => Width(line, style, size));
		return new CUiTextSize(mode == EUiMeasureMode.Exactly ? width : used, wrapped.Count * lineHeight, wrapped.Count);
	}
}
