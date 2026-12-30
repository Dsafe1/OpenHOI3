using System;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// What the player's choice of the camera's sway (<c>camera_sway</c>, 0 to 1; <c>docs/mechanics/gameoptions.md</c>, section 3) leaves of the two
/// sways a mod's map look gives (<c>docs/mechanics/mapdraw.md</c>, section 9). The turn as it goes east or west is <c>turn_sway</c> times the
/// choice, so that figure is what a slider at its end gives. The lean as it goes north or south never grows with it: it is
/// <c>tilt_sway</c> whole from <see cref="Usual"/> up, and goes out below it, so that at nought the camera does not sway at all.
/// </summary>
public static class CCameraSway
{
	/// <summary>The choice where the player has made none, a tenth: the most of the lean's sway, and a hint of the turn's.</summary>
	public const float Usual = Content.Settings.CEnhancedSettings.DefaultCameraSway;

	/// <summary>The turn, in radians at the most.</summary>
	public static float Turn(float turnSway, float chosen) => turnSway * Held(chosen);

	/// <summary>How much more or less the camera leans, a share of its lean.</summary>
	public static float Tilt(float tiltSway, float chosen) => tiltSway * Math.Min(1f, Held(chosen) / Usual);

	private static float Held(float chosen) => float.IsFinite(chosen) ? Math.Clamp(chosen, 0f, 1f) : Usual;
}
