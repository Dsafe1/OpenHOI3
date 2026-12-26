using System;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours: what is left of a way to go, run down to nothing in a time given (<c>docs/mechanics/mapunits.md</c>, section 13).
/// It starts and ends without a knock and is quickest a third of the way in time, so that it answers at once and settles
/// softly; begun again on the way it goes on with the speed it has, and it never runs past its end by itself.
/// </summary>
public struct CGlide
{
	private Vector2 _from;
	private Vector2 _speed;
	private float _seconds;
	private float _done;

	/// <summary>Whether there is anything left of it.</summary>
	public readonly bool Runs => _seconds > 0f;

	/// <summary>What is left of the way now, from the end.</summary>
	public readonly Vector2 Left
	{
		get
		{
			if (!Runs)
			{
				return Vector2.Zero;
			}
			float s = _done / _seconds, r = 1f - s;
			return (_from * (1f + 3f * s) + _speed * (_seconds * s)) * (r * r * r);
		}
	}

	/// <summary>How fast that changes, a second.</summary>
	public readonly Vector2 Speed
	{
		get
		{
			if (!Runs)
			{
				return Vector2.Zero;
			}
			float s = _done / _seconds, r = 1f - s;
			return (_from * (-12f * s) + _speed * (_seconds * (1f - 4f * s))) * (r * r / _seconds);
		}
	}

	/// <summary>
	/// So much to go, in so many seconds, with the speed it has now; at once with no seconds or nothing to go.
	/// </summary>
	public void Start(Vector2 left, float seconds)
	{
		Vector2 speed = Speed;
		float length = left.Length();
		if (seconds <= 0f || length < 1e-5f)
		{
			this = default;
			return;
		}
		// The speed towards the end held to what does not carry it past: four times the way in the time.
		Vector2 way = left / length;
		float towards = -Vector2.Dot(speed, way);
		float most = 4f * length / seconds;
		if (towards > most)
		{
			speed += way * (towards - most);
		}
		_from = left;
		_speed = speed;
		_seconds = seconds;
		_done = 0f;
	}

	/// <summary>There at once.</summary>
	public void End() => this = default;

	/// <summary>So many seconds on.</summary>
	public void Step(float seconds)
	{
		if (Runs)
		{
			_done += MathF.Max(0f, seconds);
			if (_done >= _seconds)
			{
				this = default;
			}
		}
	}
}
