using OpenHOI3.Interface.Ui.Styles;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// How large a text is (<c>docs/mechanics/uilanguage.md</c>, section 10.1): Yoga's measure function. A text, how it is
/// written, the size it is drawn at, and **a width and a mode** in - <see cref="EUiMeasureMode.Unbounded"/>: whatever it
/// wants, on one line; <see cref="EUiMeasureMode.AtMost"/>: wrapped within the width; <see cref="EUiMeasureMode.Exactly"/>:
/// it has the width, whatever it wants. The width is the inner width, the pad already taken off. Out: a size and, ours,
/// a count of lines. A text's least is it asked "at most nought": its widest word. Wrapping is greedy by words, a word
/// wider than the line standing alone on its line, a trailing space not counted (<see cref="CUiWordWrap"/>).
/// <see cref="CUiTextStyle.Tabular"/> asks every digit be given the widest digit's advance. The client answers from
/// Godot's paragraph shaping; the check from the typefaces' metrics; the tests from a fake of fixed advances.
/// </summary>
public interface IUiTextMeasure
{
	CUiTextSize Measure(string text, CUiTextStyle style, double size, double width, EUiMeasureMode mode);
}
