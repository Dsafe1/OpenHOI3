using System;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, where a mod declares the box for it (<c>docs/mechanics/map.md</c>, section 8): the right button as a hand on the map.
/// Pressed and let go within <see cref="Slack"/> of where it went down it is a click, and nothing here; once it has moved
/// further it drags, whatever it does after. Let go while it moves, the map glides on a little and slows. All in the
/// screen's pixels, so that it feels the same however near the camera is; what of it moves the camera is the map view's.
/// </summary>
public sealed class CMapHand
{
	/// <summary>How far the pointer may move with the button down and still have clicked, in pixels.</summary>
	public const float Slack = 6f;

	/// <summary>How long the map takes to slow to a third of its speed once let go, in seconds: it goes that long at the speed it had.</summary>
	public const float GlideSeconds = 0.18f;

	/// <summary>The fastest it glides and the speed at which it has stopped, in pixels a second.</summary>
	public const float Fastest = 3000f, Stopped = 8f;

	/// <summary>Over how long the hand's speed is taken: a hand that has come to rest for a few of these lets go of a map that rests.</summary>
	private const float FeltSeconds = 0.04f;

	private Vector2 _from, _speed;

	/// <summary>Whether the button is down, having gone down over the map.</summary>
	public bool IsDown { get; private set; }

	/// <summary>Whether it drags the map.</summary>
	public bool Drags { get; private set; }

	/// <summary>Whether the map glides on after it.</summary>
	public bool Glides => !Drags && _speed != Vector2.Zero;

	/// <summary>Where the pointer is while it is down.</summary>
	public Vector2 At { get; private set; }

	/// <summary>The button down over the map: a map that glides is caught.</summary>
	public void Press(Vector2 at)
	{
		(IsDown, Drags, _from, At, _speed) = (true, false, at, at, Vector2.Zero);
	}

	/// <summary>
	/// The pointer moved with the button down. Answers, once, where on the screen the map is taken hold of as it begins to drag: on
	/// the way there, a slack's length from the press - so the map neither jumps by the slack nor loses the rest of a quick start.
	/// </summary>
	public Vector2? Move(Vector2 to)
	{
		if (!IsDown)
		{
			return null;
		}
		At = to;
		float gone = (to - _from).Length();
		if (Drags || gone <= Slack)
		{
			return null;
		}
		Drags = true;
		return _from + (to - _from) * (Slack / gone);
	}

	/// <summary>The button let go. Answers whether it had dragged, and was no click; the map then <see cref="Glides"/> on where it was moving.</summary>
	public bool Release()
	{
		bool dragged = Drags;
		(IsDown, Drags) = (false, false);
		return dragged;
	}

	/// <summary>How far the camera went by the hand in a frame of so many seconds.</summary>
	public void Moved(Vector2 by, float seconds)
	{
		if (seconds <= 0f)
		{
			return;
		}
		_speed += (by / seconds - _speed) * (1f - MathF.Exp(-seconds / FeltSeconds));
		float speed = _speed.Length();
		if (speed > Fastest)
		{
			_speed *= Fastest / speed;
		}
	}

	/// <summary>How far the camera glides in a frame of so many seconds: the same way in all at any rate of frames.</summary>
	public Vector2 Glide(float seconds)
	{
		if (!Glides)
		{
			return Vector2.Zero;
		}
		if (_speed.Length() < Stopped)
		{
			_speed = Vector2.Zero;
			return Vector2.Zero;
		}
		float left = MathF.Exp(-seconds / GlideSeconds);
		Vector2 by = _speed * (GlideSeconds * (1f - left));
		_speed *= left;
		return by;
	}

	/// <summary>The glide over: something else moves the map, or it is not to glide.</summary>
	public void Stop() => _speed = Vector2.Zero;
}
