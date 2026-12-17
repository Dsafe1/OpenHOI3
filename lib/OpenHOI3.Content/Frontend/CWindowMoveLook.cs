using System.Numerics;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// One way of a window's motion, <c>in</c> or <c>out</c> of a <c>window_motion</c>: how long it takes, how far the window
/// slides - from there as it comes in, to there as it goes out, kept within the window's own place as a drawer is within
/// its cabinet - whether it fades, and how blurred it is at the far end, in canvas units. See
/// <c>docs/mechanics/frontendlook.md</c>, section 8.
/// </summary>
public sealed record CWindowMoveLook
{
	public const float DefaultTime = 0.25f;

	public float Time { get; init; } = DefaultTime;
	public Vector2 Slide { get; init; } = Vector2.Zero;
	public bool Fade { get; init; } = true;
	public float Blur { get; init; }

	/// <summary>
	/// How long the window waits, unseen, before it comes in, in seconds: for a window that rides on another's motion,
	/// such as a button laid on a page that drops in. Only a way in waits.
	/// </summary>
	public float Delay { get; init; }
}
