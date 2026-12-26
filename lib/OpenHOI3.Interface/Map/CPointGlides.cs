using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours: the points of the map something drawn hangs on - a battle's marker, the ends of a hierarchy's lines - gliding to
/// where they come to be as the counters do (<c>docs/mechanics/mapunits.md</c>, section 13). A key told for the first time is
/// at its point at once.
/// </summary>
public sealed class CPointGlides<TKey> where TKey : notnull
{
	private sealed class CPoint
	{
		public Vector2 Goal;
		public CGlide Glide;
		public int Told;
	}

	private readonly Dictionary<TKey, CPoint> _points = new();
	private readonly List<TKey> _gone = new();
	private int _telling;
	private int _running;

	/// <summary>Whether any of them is on its way.</summary>
	public bool Runs => _running > 0;

	/// <summary>The points are told anew: <see cref="Tell"/> for each, then <see cref="End"/>.</summary>
	public void Begin() => _telling++;

	/// <summary>Where a point comes to be; it takes so many seconds there, over a way of no more than <paramref name="most"/>.</summary>
	public void Tell(TKey key, Vector2 goal, Func<float, float> seconds, float most, float mapWidth)
	{
		if (!_points.TryGetValue(key, out CPoint? point))
		{
			_points.Add(key, point = new CPoint { Goal = goal });
		}
		else if (point.Goal != goal)
		{
			Vector2 way = point.Goal + point.Glide.Left - goal;
			if (mapWidth > 0f)
			{
				way.X -= MathF.Round(way.X / mapWidth) * mapWidth;
			}
			float length = way.Length();
			_running -= point.Glide.Runs ? 1 : 0;
			if (length <= most)
			{
				point.Glide.Start(way, seconds(length));
			}
			else
			{
				point.Glide.End();
			}
			_running += point.Glide.Runs ? 1 : 0;
			point.Goal = goal;
		}
		point.Told = _telling;
	}

	/// <summary>Every point has been told: the others are forgotten.</summary>
	public void End()
	{
		_gone.Clear();
		foreach ((TKey key, CPoint point) in _points)
		{
			if (point.Told != _telling)
			{
				_gone.Add(key);
			}
		}
		foreach (TKey key in _gone)
		{
			_running -= _points[key].Glide.Runs ? 1 : 0;
			_points.Remove(key);
		}
	}

	/// <summary>How far a point is from where it comes to be.</summary>
	public Vector2 ShiftOf(TKey key) => _points.TryGetValue(key, out CPoint? point) ? point.Glide.Left : Vector2.Zero;

	/// <summary>All of them at their points, and forgotten.</summary>
	public void Clear()
	{
		_points.Clear();
		_running = 0;
	}

	/// <summary>A frame on; whether any was on its way in it.</summary>
	public bool Step(float seconds)
	{
		if (_running == 0)
		{
			return false;
		}
		_running = 0;
		foreach (CPoint point in _points.Values)
		{
			point.Glide.Step(seconds);
			_running += point.Glide.Runs ? 1 : 0;
		}
		return true;
	}
}
