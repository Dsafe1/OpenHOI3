using System.Numerics;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// How a window's own parts come in one after another as it comes in, a way in's <c>stagger</c>: each of its shown
/// elements, in the file's order, waits <see cref="Step"/> seconds more than the one before, then comes from
/// <see cref="Slide"/> to its place over <see cref="Time"/>, faded up - a menu's words arriving one by one. See
/// <c>docs/mechanics/frontendlook.md</c>, section 8.
/// </summary>
public sealed record CWindowStaggerLook
{
	public float Step { get; init; } = 0.05f;
	public float Time { get; init; } = 0.3f;
	public Vector2 Slide { get; init; } = Vector2.Zero;
}
