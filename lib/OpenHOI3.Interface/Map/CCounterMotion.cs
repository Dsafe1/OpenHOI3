using System;
using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, where a mod's map look asks (<c>docs/mechanics/mapunits.md</c>, section 13): the unit counters travelling from
/// place to place, turning their pointers and coming and going, instead of being where they are at once. Only what is
/// drawn: it is told where each counter in view comes to stand as the counters are drawn, and keeps how far each still is
/// from there. **Only the counters drawn have an entry** - one far off the screen is simply where it is - and only those
/// that move are stepped, so that a still map costs nothing and nothing is asked of the game between two drawings.
///
/// A drawing is <see cref="Begin"/>, a <see cref="Take"/> for each counter in view, and <see cref="End"/>, which finds what
/// is no longer there. <see cref="Looked"/> says before it that the counters were worked out again: what is new or gone
/// since is then a unit that came or went, and otherwise only the camera that moved.
/// </summary>
public sealed class CCounterMotion
{
	/// <summary>So many counters move at once at the most; one more is at its place at once.</summary>
	public const int Most = 600;

	/// <summary>A frame's step at the most, in seconds: a long frame would otherwise skip the start of a motion.</summary>
	public const float LongestStep = 0.05f;

	/// <summary>Places nearer than this, in map pixels, are the same place.</summary>
	private const float Same = 0.001f;

	private readonly CCounterMotionLook _look;
	private readonly float _mapWidth;
	private readonly Dictionary<int, CCounterGlide> _glides = new();
	private readonly List<CCounterGlide> _running = new();
	private readonly List<CCounterGlide> _leaving = new();
	private readonly List<CCounterGlide> _gone = new();
	private double _now;
	private int _drawing;
	private int _taken;

	public CCounterMotion(CCounterMotionLook look, float mapWidth)
	{
		_look = look;
		_mapWidth = mapWidth;
	}

	/// <summary>How fast the game runs, which the times are cut by.</summary>
	public CCounterPace Pace { get; } = new();

	/// <summary>Whether the counters were worked out again since the last drawing, the game having gone on or an order run.</summary>
	public bool HasLooked { get; private set; }

	/// <summary>Whether any counter moves.</summary>
	public bool Runs => _running.Count > 0;

	/// <summary>The counters drawn, in no order.</summary>
	public Dictionary<int, CCounterGlide>.ValueCollection Drawn => _glides.Values;

	/// <summary>The counters fading out, whose units have none here any longer.</summary>
	public IReadOnlyList<CCounterGlide> Leaving => _leaving;

	/// <summary>The longest way anything travels, in map pixels.</summary>
	public float LongestWay => _look.Way;

	/// <summary>The seconds of a way so long at the game's speed, for what travels with the counters.</summary>
	public float WaySeconds(float length) => Pace.SecondsOf(_look.Move, length, null);

	/// <summary>A unit's counter as it was last drawn, or null where it was not in view.</summary>
	public CCounterGlide? Find(int unit) => _glides.GetValueOrDefault(unit);

	/// <summary>
	/// The counters have been worked out again, at a moment of the clock on the wall in seconds and an hour of the game. A
	/// jump of the game's - a save, a playback gone back - lets everything be where it is at once. Answers whether the game
	/// went on as it plays: false for such a jump and for the first look.
	/// </summary>
	public bool Looked(double now, long hour)
	{
		_now = now;
		if (Pace.Look(now, hour))
		{
			HasLooked = true;
			return true;
		}
		Clear();
		return false;
	}

	/// <summary>Nothing on its way and nothing kept: the next drawing is as if the first.</summary>
	public void Clear()
	{
		_glides.Clear();
		foreach (CCounterGlide glide in _running)
		{
			glide.Listed = false;
		}
		_running.Clear();
		_leaving.Clear();
		HasLooked = false;
	}

	/// <summary>A drawing of the counters begins.</summary>
	public void Begin()
	{
		_drawing++;
		_taken = 0;
	}

	/// <summary>A counter of the drawing: where its middle comes to stand, what its pointer shows and whether it is on top.</summary>
	/// <param name="frame">The pointer's frame, or null for none; <paramref name="heading"/> the way it looks.</param>
	/// <param name="from">For a counter not drawn before: where its unit was, or null where it was here or is not known to have been anywhere.</param>
	/// <param name="appears">For the same: whether it had no counter at all.</param>
	public CCounterGlide Take(CMapCounter counter, int province, Vector2 goal, int? frame, float heading, bool top,
		Vector2? from = null, bool appears = false)
	{
		bool fresh = false;
		if (!_glides.TryGetValue(counter.Unit.Id, out CCounterGlide? glide))
		{
			glide = new CCounterGlide(counter, province, goal);
			_glides.Add(counter.Unit.Id, glide);
			fresh = true;
		}
		if (glide.Drawing != _drawing)
		{
			glide.Drawing = _drawing;
			_taken++;
		}
		float turn = Room(_look.Turn), fade = Room(_look.Fade);
		if (fresh)
		{
			glide.Point(frame, heading, 0f);
			glide.Wear(top, 0f);
			// Gone a moment ago and back while it still fades out: it comes up again from where and as much of it as there is.
			float left = 0f;
			if (_look.Appear > 0f && TakeLeaving(counter.Unit.Id) is { } leaving)
			{
				left = leaving.Shown;
				from = leaving.Goal + leaving.Offset;
			}
			if (HasLooked)
			{
				bool far = false;
				if (from is { } was)
				{
					Vector2 way = Short(was - goal);
					far = way.Length() > _look.Way;
					glide.LastLeg = _now;
					glide.Send(goal, far ? Vector2.Zero : way, Way(way, null), crosses: true);
				}
				if (appears || left > 0f)
				{
					glide.Appear(AppearSeconds(fade), left);
				}
				else if (far)
				{
					glide.Appear(fade);
				}
			}
		}
		else
		{
			if (Vector2.DistanceSquared(goal, glide.Goal) > Same * Same)
			{
				Move(glide, province, goal, fade);
			}
			glide.Point(frame, heading, turn);
			glide.Wear(top, fade);
		}
		glide.Counter = counter;
		glide.Province = province;
		List(glide);
		return glide;
	}

	/// <summary>
	/// The seconds a counter new to the map fades in over. The mod's <c>appear</c> is the wall's and not cut by the game's speed:
	/// unlike a way from province to province, no next one waits for its end, and cut it was over in three or four frames at the
	/// top speed, which looks like none.
	/// </summary>
	private float AppearSeconds(float fade) => _look.Appear <= 0f ? fade : _running.Count >= Most ? 0f : _look.Appear;

	/// <summary>A unit's counter that is fading out, taken from among those; null where it has none.</summary>
	private CCounterGlide? TakeLeaving(int unit)
	{
		for (int index = _leaving.Count - 1; index >= 0; index--)
		{
			CCounterGlide glide = _leaving[index];
			if (glide.Counter.Unit.Id == unit)
			{
				_leaving.RemoveAt(index);
				_running.Remove(glide);
				glide.Listed = false;
				return glide;
			}
		}
		return null;
	}

	private void Move(CCounterGlide glide, int province, Vector2 goal, float fade)
	{
		Vector2 way = Short(glide.Goal + glide.Offset - goal);
		float? since = null;
		if (province != glide.Province)
		{
			since = glide.LastLeg is { } last ? (float)(_now - last) : null;
			glide.LastLeg = _now;
		}
		if (way.Length() <= _look.Way)
		{
			glide.Send(goal, way, Way(way, since), province != glide.Province);
			return;
		}
		// Too far to travel: it goes where it was and appears where it is.
		var left = new CCounterGlide(glide.Counter, glide.Province, glide.Goal + glide.Offset) { Depth = glide.Depth };
		left.Wear(glide.Dressed, 0f);
		Leave(left, null, fade);
		glide.Put(goal);
		glide.Appear(fade);
	}

	private void Leave(CCounterGlide glide, Vector2? to, float fade)
	{
		glide.Go(fade);
		glide.Point(null, 0f, fade);
		if (to is { } goal)
		{
			Vector2 way = Short(glide.Goal + glide.Offset - goal);
			if (way.Length() <= _look.Way)
			{
				// It is gone as it gets there, not before.
				glide.Send(goal, way, fade, crosses: true);
			}
		}
		if (glide.Moves)
		{
			_leaving.Add(glide);
			List(glide);
		}
	}

	/// <summary>
	/// The drawing is over: a counter it had no part for has gone out of the view with the camera, and is forgotten - or,
	/// the counters worked out again since the last, its unit has none any longer, and it fades out.
	/// </summary>
	/// <param name="inView">Whether a point of the map is in the view.</param>
	/// <param name="to">Where a unit gone from the map went - a port, a stack it is under - or null.</param>
	public void End(Func<Vector2, bool> inView, Func<CCounterGlide, Vector2?> to)
	{
		if (_taken != _glides.Count)
		{
			_gone.Clear();
			foreach (CCounterGlide glide in _glides.Values)
			{
				if (glide.Drawing != _drawing)
				{
					_gone.Add(glide);
				}
			}
			float fade = Room(_look.Fade);
			foreach (CCounterGlide glide in _gone)
			{
				_glides.Remove(glide.Counter.Unit.Id);
				if (HasLooked && inView(glide.Goal + glide.Offset))
				{
					Leave(glide, to(glide), fade);
				}
				else if (glide.Listed)
				{
					glide.Listed = false;
					_running.Remove(glide);
				}
			}
			_gone.Clear();
		}
		HasLooked = false;
	}

	/// <summary>A unit's counter in view answers its being selected.</summary>
	public void Answer(int unit)
	{
		if (_glides.TryGetValue(unit, out CCounterGlide? glide) && _running.Count < Most)
		{
			glide.Answer(_look.Touch);
			List(glide);
		}
	}

	/// <summary>A frame on; whether anything moved in it, a motion that ended with it among them.</summary>
	public bool Step(float seconds)
	{
		if (_running.Count == 0)
		{
			return false;
		}
		seconds = MathF.Min(seconds, LongestStep);
		int kept = 0;
		for (int index = 0; index < _running.Count; index++)
		{
			CCounterGlide glide = _running[index];
			glide.Step(seconds);
			if (glide.Moves)
			{
				_running[kept++] = glide;
				continue;
			}
			glide.Listed = false;
			if (glide.Going)
			{
				_leaving.Remove(glide);
			}
		}
		_running.RemoveRange(kept, _running.Count - kept);
		return true;
	}

	private void List(CCounterGlide glide)
	{
		if (glide.Moves && !glide.Listed)
		{
			glide.Listed = true;
			_running.Add(glide);
		}
	}

	/// <summary>A time at the game's speed, or none where too many move already.</summary>
	private float Room(float written) => _running.Count >= Most ? 0f : Pace.Seconds(written);

	private float Way(Vector2 way, float? since) =>
		_running.Count >= Most ? 0f : Pace.SecondsOf(_look.Move, way.Length(), since);

	/// <summary>The short way round the map.</summary>
	private Vector2 Short(Vector2 way) =>
		_mapWidth > 0f ? way with { X = way.X - MathF.Round(way.X / _mapWidth) * _mapWidth } : way;
}
