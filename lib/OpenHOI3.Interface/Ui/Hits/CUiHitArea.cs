using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Ui.Hits;

/// <summary>
/// Where a node takes the pointer (<c>docs/mechanics/uilanguage.md</c>, section 16): its outline in the window's
/// coordinates, after its layout and its transforms; whether it takes a press - an element, a <c>key</c>, a <c>field</c> -
/// or only swallows the pointer, as a container with a style does; whether its area is declared otherwise than its
/// shape (<c>hit = parent</c>, <c>hit = { grow }</c>); its parent's node, for the rule on siblings; and <c>over = yes</c>.
/// </summary>
public sealed record CUiHitArea(int Node, string Name, IReadOnlyList<Vector2> Outline, int Order)
{
	public bool Presses { get; init; }

	public int Parent { get; init; } = -1;

	public bool Over { get; init; }

	/// <summary>The innermost <c>lean</c> group it stands in, whose flat plane its outline is of; -1 where it stands in none.</summary>
	public int Group { get; init; } = -1;

	/// <summary>Whether <c>hit</c> declares it otherwise than the drawn shape.</summary>
	public bool Declared { get; init; }
}
