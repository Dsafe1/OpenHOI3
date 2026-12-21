using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// One value - a figure or a colour - on its way from where it stood to where a state sends it
/// (<c>docs/mechanics/uilanguage.md</c>, section 9.3), begun at a time of the wall's clock. **A change of aim eases from
/// where the value stands, not from the state's start** (<see cref="Retarget"/>), so a pointer swept across a row of keys
/// does not flicker. Colours are set between by <see cref="CUiRgba.Mix"/>, premultiplied. Immutable: each frame asks
/// <see cref="At"/>; a new aim is a new tween.
/// </summary>
public sealed record CUiTween(double From, double To, CUiRgba FromColour, CUiRgba ToColour, double Start, CUiMotionSpec Motion)
{
	public static CUiTween Still(double value) => new(value, value, CUiRgba.Clear, CUiRgba.Clear, 0, CUiMotionSpec.Instant);

	public static CUiTween StillColour(CUiRgba colour) => new(0, 0, colour, colour, 0, CUiMotionSpec.Instant);

	public double At(double now) => CUiMotion.Between(From, To, CUiMotion.Share(Motion, now - Start));

	public CUiRgba ColourAt(double now) => CUiRgba.Mix(FromColour, ToColour, CUiMotion.Share(Motion, now - Start));

	public bool Done(double now) => CUiMotion.Done(Motion, now - Start);

	/// <summary>On its way to another aim from where it stands now, by a motion - the new state's own, or the style's transition.</summary>
	public CUiTween Retarget(double to, double now, CUiMotionSpec motion) =>
		new(At(now), to, FromColour, ToColour, now, motion);

	public CUiTween RetargetColour(CUiRgba to, double now, CUiMotionSpec motion) =>
		new(From, To, ColourAt(now), to, now, motion);
}
