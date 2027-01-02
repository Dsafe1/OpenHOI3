using System.Numerics;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// Where and how a slideshow's loading line is written, <c>line</c> of a <c>loading_slideshow</c>
/// (<c>docs/mechanics/frontendlook.md</c>, section 2), the strip's picture then not drawn: to the left, the middle or the
/// right; so far in from that side and its middle so far above the screen's foot, in the screen's pixels; a soft shadow
/// behind its letters, nought for none; and a rule beneath it, so long, in a colour nought to one, nought long for none.
/// </summary>
public sealed record CLoadingLineLook(ELoadingLineAlign Align, float Margin, float Bottom, float Shadow, float Rule, Vector3 RuleColour)
{
	/// <summary>
	/// A picture drawn under the line at the screen's corner on the line's side, flush to that side and to the foot, at
	/// its own size in the screen's pixels (the original's gfx path); null for none.
	/// </summary>
	public string? Plate { get; init; }

	/// <summary>Whether the line is written after its step's number in the load, two figures and a double slash: "03 // ".</summary>
	public bool Number { get; init; }

	/// <summary>The steps lit under the line; null for none.</summary>
	public CLoadingSegmentsLook? Segments { get; init; }

	public const float DefaultMargin = 60f;
	public const float DefaultBottom = 58f;
	public const float DefaultShadow = 0.8f;
	public static readonly Vector3 DefaultRuleColour = new(1f, 0.62f, 0.25f);
}
