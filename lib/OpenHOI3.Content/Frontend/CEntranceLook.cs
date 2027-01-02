using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// The main menu's entrance, <c>entrance</c> of <c>main_menu</c>: how long the scene takes to come out of black, and the
/// elements that come in after it - from where, when the first starts, the time between two and how long each takes. See
/// <c>docs/mechanics/frontendlook.md</c>, section 5.
/// </summary>
public sealed record CEntranceLook
{
	public float Reveal { get; init; } = 0.35f;
	public IReadOnlyList<string> Elements { get; init; } = new List<string>();
	public Vector2 From { get; init; } = new(0f, 60f);
	public float Delay { get; init; } = 0.5f;
	public float Stagger { get; init; } = 0.12f;
	public float Time { get; init; } = 0.5f;
}
