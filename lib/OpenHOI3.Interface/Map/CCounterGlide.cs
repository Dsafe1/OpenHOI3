using System;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours: how one unit's counter stands beside where it is to stand - its place, the way its pointer looks, how much of the
/// pointer, of its flag and figures and of the counter itself is there (<c>docs/mechanics/mapunits.md</c>, section 13).
/// Places are the map view's, map pixels with rows counting down; a direction is an angle from east turning towards north.
/// Kept and stepped by <see cref="CCounterMotion"/>.
/// </summary>
public sealed class CCounterGlide
{
	private CGlide _place;
	private CGlide _turn;
	private CGlide _pointer;
	private CGlide _dress;
	private CGlide _shown;
	private float _touch = -1f;
	private float _touchSeconds;

	internal CCounterGlide(CMapCounter counter, int province, Vector2 goal)
	{
		Counter = counter;
		Province = province;
		Goal = goal;
	}

	/// <summary>What the counter shows, as it was last drawn.</summary>
	public CMapCounter Counter { get; internal set; }

	/// <summary>The province its unit was in when it was last drawn.</summary>
	public int Province { get; internal set; }

	/// <summary>Where its middle comes to stand, on the middle copy of the map.</summary>
	public Vector2 Goal { get; private set; }

	/// <summary>How far from there it is now.</summary>
	public Vector2 Offset => _place.Left;

	/// <summary>The direction its pointer comes to look.</summary>
	public float Heading { get; private set; }

	/// <summary>How far round from there it looks now, the shorter way.</summary>
	public float Turned => _turn.Left.X;

	/// <summary>The frame its pointer shows, kept while it goes out; null where it has none.</summary>
	public int? Frame { get; private set; }

	private bool _points;

	/// <summary>How much of its pointer is out, 0 to 1.</summary>
	public float Pointer => (_points ? 1f : 0f) + _pointer.Left.X;

	/// <summary>Whether it carries a flag and its figures: the top one of its stack.</summary>
	public bool Dressed { get; private set; }

	/// <summary>How much of them is there, 0 to 1.</summary>
	public float Dress => (Dressed ? 1f : 0f) + _dress.Left.X;

	/// <summary>Whether it is going: its unit has no counter here any longer, and it fades out.</summary>
	public bool Going { get; private set; }

	/// <summary>How much of the counter is there, 0 to 1.</summary>
	public float Shown => (Going ? 0f : 1f) + _shown.Left.X;

	/// <summary>How far it answers being selected, 0 to 1 and back: quickly up, softly down.</summary>
	public float Touch
	{
		get
		{
			if (_touch < 0f)
			{
				return 0f;
			}
			float s = _touch / _touchSeconds, r = 1f - s;
			return 6.75f * s * r * r;
		}
	}

	/// <summary>Whether anything of it is not yet as it comes to be.</summary>
	public bool Moves => _place.Runs || _turn.Runs || _pointer.Runs || _dress.Runs || _shown.Runs || _touch >= 0f;

	/// <summary>Whether it is on its way from one place to another.</summary>
	public bool Travels => _place.Runs;

	/// <summary>
	/// Whether the way it is on began in another province: the arrow of its unit's way then still runs from where it is
	/// through where it comes to stand.
	/// </summary>
	public bool Crosses { get; private set; }

	/// <summary>How much of that way it has gone, 0 to 1, by what is left of it.</summary>
	public float Gone => _whole > 0f ? Math.Clamp(1f - Offset.Length() / _whole, 0f, 1f) : 1f;

	private float _whole;

	/// <summary>How near the viewer it was last drawn (<see cref="CCounterOrder"/>); null where it has not been told.</summary>
	public CCounterDepth? Depth { get; set; }

	/// <summary>The place it left for the way it is on, and its depth there; null where that was out of the view.</summary>
	public (Vector2 Place, CCounterDepth Depth)? Left { get; private set; }

	/// <summary>When its unit last changed its province, by the clock <see cref="CCounterMotion"/> counts; nothing before it has.</summary>
	internal double? LastLeg { get; set; }

	/// <summary>The drawing it was last part of.</summary>
	internal int Drawing { get; set; }

	/// <summary>Whether it is among those stepped.</summary>
	internal bool Listed { get; set; }

	/// <summary>To another place, from where it is.</summary>
	internal void Send(Vector2 goal, Vector2 from, float seconds, bool crosses)
	{
		Crosses = crosses || (Crosses && _place.Runs);
		if (crosses)
		{
			Left = Depth is { } depth ? (goal + from, depth) : null;
			_whole = from.Length();
		}
		Goal = goal;
		_place.Start(from, seconds);
	}

	/// <summary>To another place at once.</summary>
	internal void Put(Vector2 goal)
	{
		Goal = goal;
		_place.End();
	}

	internal void Point(int? frame, float heading, float seconds)
	{
		bool points = frame is not null;
		float turned = Turned, was = Pointer;
		if (points)
		{
			// Come out where none was to be seen it looks its way from the first; else it turns there from where it looks.
			if (was <= 0.02f)
			{
				_turn.End();
			}
			else if (heading != Heading)
			{
				_turn.Start(new Vector2(Shorter(Heading + turned - heading), 0f), seconds);
			}
			Heading = heading;
			Frame = frame;
		}
		if (points != _points)
		{
			_points = points;
			_pointer.Start(new Vector2(was - (points ? 1f : 0f), 0f), seconds);
		}
		if (!points && !_pointer.Runs)
		{
			Frame = null;
			_turn.End();
		}
	}

	internal void Wear(bool dressed, float seconds)
	{
		if (dressed != Dressed)
		{
			float was = Dress;
			Dressed = dressed;
			_dress.Start(new Vector2(was - (dressed ? 1f : 0f), 0f), seconds);
		}
	}

	/// <summary>Not there yet, or only so much of it, 0 to 1: it fades in.</summary>
	internal void Appear(float seconds, float from = 0f) => _shown.Start(new Vector2(from - 1f, 0f), seconds);

	/// <summary>No longer there: it fades out from as much of it as there is.</summary>
	internal void Go(float seconds)
	{
		float was = Shown;
		Going = true;
		_shown.Start(new Vector2(was, 0f), seconds);
	}

	internal void Answer(float seconds)
	{
		if (seconds > 0f)
		{
			_touch = 0f;
			_touchSeconds = seconds;
		}
	}

	internal void Step(float seconds)
	{
		_place.Step(seconds);
		_turn.Step(seconds);
		_pointer.Step(seconds);
		_dress.Step(seconds);
		_shown.Step(seconds);
		if (!_points && !_pointer.Runs)
		{
			Frame = null;
		}
		if (_touch >= 0f)
		{
			_touch += seconds;
			if (_touch >= _touchSeconds)
			{
				_touch = -1f;
			}
		}
	}

	/// <summary>An angle told the shorter way round, from minus a half turn to a half.</summary>
	public static float Shorter(float angle) => angle - MathF.Tau * MathF.Round(angle / MathF.Tau);
}
