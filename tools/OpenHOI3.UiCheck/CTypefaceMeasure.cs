using System;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.UiCheck;

/// <summary>
/// <see cref="IUiTextMeasure"/> from the typefaces' own files (<c>docs/uicheck.md</c>, section 4; <c>uilanguage.md</c>,
/// section 20.2): a run's width is its characters' advances at the size and the kerning between each pair, plus the
/// style's spacing after every character but the last; a line is the typeface's ascender less its descender high, at the
/// size. Words wrap greedily (<see cref="CUiWordWrap"/>), as the tests' fake measure has it. Colour escapes draw nothing,
/// a held byte of Windows-1252 is the character it shows (<c>interface.md</c>, section 6), <c>case = upper</c> is
/// measured in capitals, and with <c>figures = tabular</c> every digit takes the widest digit's advance and no kerning.
/// No shaping: what the client's paragraph shaping does beyond advances and pair kerning is not here.
/// </summary>
internal sealed class CTypefaceMeasure : IUiTextMeasure
{
	private readonly Func<CUiFontToken, IUiCheckFace> _face;

	public CTypefaceMeasure(Func<CUiFontToken, IUiCheckFace> face)
	{
		_face = face;
	}

	public double Width(string text, CUiTextStyle style, double size)
	{
		string plain = CWindows1252.ToDisplay(CColouredText.Strip(style.Upper ? CUiTextPictures.Upper(text) : text));
		return plain.Length == 0 ? 0 : CUiTextPictures.Width(plain, size, style.Spacing, words => Words(words, style, size));
	}

	private double Words(string plain, CUiTextStyle style, double size)
	{
		IUiCheckFace face = _face(style.Font);
		double widestDigit = style.Tabular ? "0123456789".Max(face.Advance) : 0;
		double sum = 0;
		for (int i = 0; i < plain.Length; i++)
		{
			char c = plain[i];
			bool tabular = style.Tabular && char.IsAsciiDigit(c);
			sum += tabular ? widestDigit : face.Advance(c);
			if (i > 0 && !tabular && !(style.Tabular && char.IsAsciiDigit(plain[i - 1])))
			{
				sum += face.Pair(plain[i - 1], c);
			}
		}
		return sum * size + style.Spacing * (plain.Length - 1);
	}

	public CUiTextSize Measure(string text, CUiTextStyle style, double size, double width, EUiMeasureMode mode)
	{
		double lineHeight = style.LineHeight(size, size * _face(style.Font).LineHeight);
		double Run(string run) => Width(run, style, size);
		if (mode == EUiMeasureMode.Unbounded)
		{
			var lines = CUiWordWrap.Lines(text, Run, null);
			return new CUiTextSize(lines.Max(Run), lines.Count * lineHeight, lines.Count);
		}
		if (width <= 0)
		{
			var words = CUiWordWrap.Lines(text, Run, 0);
			return new CUiTextSize(CUiWordWrap.WidestWord(text, Run), words.Count * lineHeight, words.Count);
		}
		var wrapped = CUiWordWrap.Lines(text, Run, width);
		double used = wrapped.Max(Run);
		return new CUiTextSize(mode == EUiMeasureMode.Exactly ? width : used, wrapped.Count * lineHeight, wrapped.Count);
	}
}
