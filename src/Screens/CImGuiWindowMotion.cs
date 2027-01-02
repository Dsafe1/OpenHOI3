using System;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Gui;
using Vec2 = System.Numerics.Vector2;

namespace OpenHOI3.Screens;

/// <summary>
/// A window of Dear ImGui's coming in and going as a mod's <c>window_motion</c> for it says - the Wiki's, by the name
/// <c>openhoi_wiki</c> (<c>docs/mechanics/frontendlook.md</c>, section 8): faded where the way says <c>fade</c>, and
/// standing <c>slide</c> away from its place at the far end, eased as a window of the files is. The library's windows are
/// not nodes, so neither <c>zoom</c> nor <c>blur</c> is taken. With no motion it is shown and hidden at once, as ever.
/// </summary>
public sealed class CImGuiWindowMotion
{
	private CWindowMotionLook? _look;
	private float _t;
	private bool _shown;
	private bool _landing;

	/// <summary>The mod's motion; none, and the window is shown and hidden at once.</summary>
	public void Use(CWindowMotionLook? look) => _look = look;

	/// <summary>
	/// The frame's step towards shown or hidden; answers whether the window is to be drawn - hidden, while its way out
	/// still plays.
	/// </summary>
	public bool Step(bool shown, double delta)
	{
		_landing = false;
		if (_look is null || !CInterfaceMotion.Animations)
		{
			_t = shown ? 1f : 0f;
			_shown = shown;
			return shown;
		}
		CWindowMoveLook? way = shown ? _look.In : _look.Out;
		float step = way is { Time: > 0f } ? (float)CInterfaceMotion.Step(delta) / way.Time : 1f;
		float was = _t;
		_t = shown ? Math.Min(1f, _t + step) : Math.Max(0f, _t - step);
		_shown = shown;
		// The frame it comes to rest it is still put, at its place.
		_landing = shown && was < 1f && _t >= 1f;
		return _t > 0f;
	}

	/// <summary>Whether the window is going: hidden, its way out still playing - it takes no input meanwhile.</summary>
	public bool Going => !_shown && _t > 0f;

	/// <summary>Whether its place is the motion's to give this frame: on the way, and the frame it comes to rest.</summary>
	public bool Placing => _look is not null && (_t is > 0f and < 1f || _landing);

	private CWindowMoveLook? Way => _look is null ? null : _shown ? _look.In : _look.Out;

	/// <summary>
	/// How far along the way, eased by 1 − (1 − t)³ for both: coming in, fast and settling; going out (t running down),
	/// slow and then away.
	/// </summary>
	private float Eased
	{
		get
		{
			float left = 1f - _t;
			return 1f - left * left * left;
		}
	}

	/// <summary>The window's alpha: up at 1.6 times the way, as a window of the files fades, where the way fades.</summary>
	public float Alpha => Way is { Fade: true } ? Math.Clamp(1.6f * Eased, 0f, 1f) : 1f;

	/// <summary>How far from its place the window stands this frame.</summary>
	public Vec2 Offset => Way is { } way ? new Vec2(way.Slide.X, way.Slide.Y) * (1f - Eased) : Vec2.Zero;
}
