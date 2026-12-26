using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// A shadow or a glow (<c>docs/mechanics/uilanguage.md</c>, section 9.2): CSS's box shadow, key for key - the shape over
/// its rectangle, moved by the offset, grown by the spread with each cut kept the same length, blurred as a Gaussian of a
/// deviation of half the blur; an outer one cut out of the shape itself, an inner one drawn only inside it. A glow is a
/// shadow of no offset from one side or all, its reach its blur. Neither counts for the hit area or for layout.
/// </summary>
public sealed record CUiDrawShadow(int Node, CUiRect Rect, CUiShape Shape, CUiRgba Colour) : CUiDrawCommand(Node)
{
	public (double X, double Y) Offset { get; init; }

	public double Blur { get; init; }

	public double Spread { get; init; }

	public bool Inner { get; init; }

	/// <summary>A glow's side: <c>top</c>, <c>bottom</c>, <c>left</c>, <c>right</c>, or <c>all</c>; empty for a shadow.</summary>
	public string Glow { get; init; } = "";

	public string Layer { get; init; } = "";
}
