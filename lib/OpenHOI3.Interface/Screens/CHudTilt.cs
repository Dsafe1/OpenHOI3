using System;
using System.Numerics;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Ours, for a mod's interface tilting with the map's camera (<c>frontendlook.md</c>, section 10): where a point of the
/// flat interface shows when the interface is drawn as one plane through the screen's middle, pushed nearer by a share of
/// its size, turned by a pitch about the screen's horizontal line (positive, the top coming nearer) and then a yaw about its
/// vertical line (positive, the right going away), seen from 1.6 screen heights. The mod's scenes draw their panels so
/// (BlackICE's <c>hud_tilt.gdshader</c> undoes the same sum per pixel), and the engine carries by it what it lays beside
/// them - the minimap.
/// </summary>
public static class CHudTilt
{
	/// <summary>How far the eye is from the screen, in screen heights.</summary>
	public const float Eye = 1.6f;

	/// <param name="point">The point, from the screen's middle.</param>
	/// <param name="screenHeight">The screen's height, in the point's units.</param>
	public static Vector2 Forward(Vector2 point, float screenHeight, float pitch, float yaw, float push)
	{
		float f = screenHeight * Eye;
		Vector2 p = point * (1f + push);
		float sp = MathF.Sin(pitch);
		float cp = MathF.Cos(pitch);
		float near = f / (f + p.Y * sp);
		var pitched = new Vector2(p.X * near, p.Y * cp * near);
		float sy = MathF.Sin(yaw);
		float cy = MathF.Cos(yaw);
		float across = f / (f + pitched.X * sy);
		return new Vector2(pitched.X * cy * across, pitched.Y * across);
	}
}
