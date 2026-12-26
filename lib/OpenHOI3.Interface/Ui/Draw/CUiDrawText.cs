using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// Words in a box (<c>docs/mechanics/uilanguage.md</c>, section 9.4): the text as it is to be drawn - its escapes kept,
/// the renderer drawing them as the text box does by <see cref="CUiTextStyle.Codes"/> - how it is written, the size it is
/// drawn at after a shrink and the floor, how many lines, whether it is cut and how, and its colour with every alpha in.
/// </summary>
public sealed record CUiDrawText(int Node, string Text, CUiRect Box, CUiTextStyle Style, double Size, int Lines, CUiRgba Colour)
	: CUiDrawCommand(Node)
{
	/// <summary>Cut where it runs out of room: with an ellipsis, or at the edge for <c>clip</c>.</summary>
	public bool Cut { get; init; }

	/// <summary>Moved by a change: across in shares of its width, down in shares of its line.</summary>
	public (double X, double Y) Offset { get; init; }

	public double Scale { get; init; } = 1;

	/// <summary>A colour laid over the words, an escape's own colour too, and how strongly: a flash, a digit's light as it lands.</summary>
	public (CUiRgba Colour, double Strength) Over { get; init; }

	/// <summary>The width its lines were counted at, before its box's edges were rounded outward: broken anywhere else it might take another number.</summary>
	public double? Room { get; init; }
}
