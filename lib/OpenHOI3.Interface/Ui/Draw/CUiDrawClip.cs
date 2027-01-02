using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// A clip begun or ended (<c>docs/mechanics/uilanguage.md</c>, section 16): to a rectangle - a scissor, free - or, for
/// <c>clip = shape</c>, to the shape's outline, a mask and a buffer of the renderer's, a registered cost.
/// </summary>
public sealed record CUiDrawClip(int Node, bool Push, CUiRect Rect) : CUiDrawCommand(Node)
{
	public IReadOnlyList<Vector2>? Shape { get; init; }
}
