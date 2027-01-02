using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// A filled outline (<c>docs/mechanics/uilanguage.md</c>, section 9.2): a <c>fill</c> layer's shape, a <c>bar</c>, a
/// meter's block. A gradient, where there is one, runs from <see cref="GradientFrom"/> to <see cref="GradientTo"/> -
/// CSS's linear gradient line, its colours mixed premultiplied between. <see cref="Blend"/> other than <c>mix</c> is drawn
/// by a canvas item of its own (19.1).
/// </summary>
public sealed record CUiDrawPolygon(int Node, IReadOnlyList<Vector2> Points, CUiRgba Colour) : CUiDrawCommand(Node)
{
	public (Vector2 Point, CUiRgba Colour)? GradientFrom { get; init; }

	public (Vector2 Point, CUiRgba Colour)? GradientTo { get; init; }

	public string Blend { get; init; } = "mix";

	/// <summary>The layer it draws, for the inspector; empty for a node's content.</summary>
	public string Layer { get; init; } = "";
}
