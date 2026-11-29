using System;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The original's scrolling, in the camera's heights: one step a frame sized by <c>scroll_speed</c>, the frame's time
/// and the height, which the arrow keys move the look target six of and the pointer at an edge twelve of. Every
/// figure is the original's, in the precision it works in (<c>reversing/findings/FINDINGS-camerazoom.md</c>, section
/// 7.1; <c>docs/mechanics/map.md</c>, section 8).
/// </summary>
public static class CMapScroll
{
	/// <summary>The settings' <c>scroll_speed</c> in a new install [mod: settings.txt].</summary>
	public const float DefaultSpeed = 50f;

	/// <summary>The longest frame a step is sized by, in seconds: a slower frame scrolls as one of this length [exe].</summary>
	public const float LongestFrame = 0.2f;

	/// <summary>How many steps a held arrow moves the look target, on a frame it moves [exe].</summary>
	public const double KeySteps = 6.0;

	/// <summary>How many steps the pointer at an edge moves the look target, every frame [exe].</summary>
	public const double EdgeSteps = 12.0;

	/// <summary>
	/// The step: <c>float(float(scroll_speed / 100 × seconds) × 12 × height / 40)</c> map units, the seconds held at or
	/// under 0.2 and the height the current one, not the one wanted [exe] - at the default speed 0.15 of the height a
	/// second.
	/// </summary>
	public static float Step(double seconds, float scrollSpeed, float height)
	{
		float time = seconds > LongestFrame ? LongestFrame : (float)seconds;
		float share = (float)(scrollSpeed / 100.0 * time);
		return (float)(share * 12.0 * height / 40.0);
	}

	/// <summary>
	/// Where the arrows held move the look target on a frame they move, in steps, across and down the screen: Up and
	/// Down each by itself, so the two together stand still; Left and Right by one flag, so with both held Left moves
	/// and Right does not [exe].
	/// </summary>
	public static Vector2 Keys(bool up, bool down, bool left, bool right)
	{
		float across = left ? -1f : right ? 1f : 0f;
		float downwards = (down ? 1f : 0f) - (up ? 1f : 0f);
		return new Vector2(across, downwards) * (float)KeySteps;
	}

	/// <summary>
	/// Where the pointer at the edges moves the look target, in steps, across and down the screen: each edge by itself,
	/// so at a corner both ways their whole step and no diagonal is shortened [exe].
	/// </summary>
	public static Vector2 Edges(Vector2 edgeDirection)
	{
		return edgeDirection * (float)EdgeSteps;
	}

	/// <summary>The look target's move in map units: steps times the step, worked in double and kept as floats.</summary>
	public static Vector2 Move(Vector2 steps, float step)
	{
		return new Vector2((float)(steps.X * (double)step), (float)(steps.Y * (double)step));
	}
}
