using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>A line through points, so wide, closed round where it outlines a whole shape (<c>docs/mechanics/uilanguage.md</c>, section 9.2, <c>line</c>).</summary>
public sealed record CUiDrawLine(int Node, IReadOnlyList<Vector2> Points, double Width, CUiRgba Colour, bool Closed) : CUiDrawCommand(Node)
{
	public string Layer { get; init; } = "";
}
