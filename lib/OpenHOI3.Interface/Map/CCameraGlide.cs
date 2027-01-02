using System;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, under a mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): the camera taken to a place over a moment - a
/// third of a second near, up to two thirds across the world - by a smoother step, eased in and out. A journey of more than
/// a screen lifts it a little on the way, so that the map is seen travelling rather than smeared. It moves the place, and
/// the height only by that lift, or where one is asked for: a zoom going on goes on under it (<see cref="Height"/>).
/// </summary>
public sealed class CCameraGlide
{
	private readonly Vector2 _to;
	private readonly float _heightFrom;
	private readonly float _lift;
	private readonly float _seconds;
	private Vector2 _from;
	private float? _heightTo;
	private float _done;

	/// <param name="from">Where the camera is, in the map's pixels.</param>
	/// <param name="to">Where it goes, the short way round the map already.</param>
	/// <param name="height">The height it is at.</param>
	/// <param name="heightTo">The height it is to come to; null to leave the height to the zoom.</param>
	/// <param name="screens">How far it is, in the heights of the screen at the present zoom.</param>
	public CCameraGlide(Vector2 from, Vector2 to, float height, float? heightTo, float screens)
	{
		_from = from;
		_to = to;
		Height = _heightFrom = height;
		_heightTo = heightTo;
		_seconds = Math.Clamp(0.3f + 0.12f * MathF.Log(1f + screens) / MathF.Log(2f), 0.3f, 0.65f);
		_lift = screens > 1.2f ? MathF.Min(0.45f, 0.12f * (screens - 1.2f)) : 0f;
	}

	/// <summary>The height without the lift: the glide's own where one was asked for, else what the zoom has made of it.</summary>
	public float Height { get; set; }

	/// <summary>The height asked for, where the glide goes to one.</summary>
	public float? HeightTo => _heightTo;

	/// <summary>
	/// The height the camera shows: <see cref="Height"/> with the lift, which is most halfway and starts and ends without a
	/// knock, by a sine's square - a plain sine's lift was at full speed in its first frame and in its last.
	/// </summary>
	public float Shown => Height * Lifted;

	private float Lifted
	{
		get
		{
			float up = MathF.Sin(MathF.PI * Through);
			return 1f + _lift * up * up;
		}
	}

	/// <summary>Where the camera is.</summary>
	public Vector2 Place => Vector2.Lerp(_from, _to, Eased);

	/// <summary>The way it goes.</summary>
	public Vector2 Way => _to - _from;

	/// <summary>Whether it is there.</summary>
	public bool Over => _done >= _seconds;

	private float Through => Math.Clamp(_done / _seconds, 0f, 1f);

	private float Eased
	{
		get
		{
			float t = Through;
			return t * t * t * (t * (t * 6f - 15f) + 10f);
		}
	}

	/// <summary>A frame on, held to a thirtieth: a long frame - a province's view filled - would otherwise skip the start.</summary>
	public void Step(float seconds)
	{
		_done += MathF.Min(seconds, 1f / 30f);
		if (_heightTo is { } to)
		{
			Height = _heightFrom * MathF.Pow(to / _heightFrom, Eased);
		}
	}

	/// <summary>
	/// The camera moved by something else on the way - what is left of a spot let go of (<see cref="CSpotHold"/>): the rest of
	/// the way is taken from there, and ends where it was to.
	/// </summary>
	public void Shift(Vector2 by) => _from += by;

	/// <summary>How fast the height it shows changes, as the logarithm of it a second: what a zoom taking over goes on with.</summary>
	public float HeightSpeed(bool lifted)
	{
		float t = Through, speed = 0f;
		if (_heightTo is { } to)
		{
			speed = MathF.Log(to / _heightFrom) * 30f * t * t * (t - 1f) * (t - 1f) / _seconds;
		}
		if (lifted)
		{
			speed += _lift * MathF.PI * MathF.Sin(2f * MathF.PI * t) / Lifted / _seconds;
		}
		return speed;
	}

	/// <summary>The wheel turned on the way: the height is the zoom's from here, the place goes on.</summary>
	public void LeaveHeight() => _heightTo = null;
}
