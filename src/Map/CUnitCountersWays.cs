using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, where a mod's map look has the counters move (<c>docs/mechanics/mapunits.md</c>, section 14): the arrows of the
/// selected units' ways filling evenly from hour to hour, where they are filled anew each hour otherwise. What each unit has
/// walked and will have by the next hour is read from the game where its arrow would be laid again (<see cref="CWayFill"/>);
/// between two hours only a figure of the arrow's material changes, and nothing of the game is asked. An arrow whose way is
/// the one drawn is not laid again as an hour passes.
/// </summary>
public partial class CUnitCounters
{
	/// <summary>How far, in map units, the end of what is walked runs from full to empty.</summary>
	private const float SoftEnd = 0.45f;

	private readonly CHourFlow _hours = new();
	private readonly Dictionary<int, CWayFill> _fills = new();
	private readonly HashSet<int> _onTheirWay = new();
	private readonly List<int> _notAny = new();
	private readonly List<System.Numerics.Vector2> _read = new();

	/// <summary>Whether the game stands and every arrow shows all it is to: nothing is looked at until the hours, the ways or the view change.</summary>
	private bool _waysRest;

	/// <summary>The time gone by since the ways' fill was last moved on.</summary>
	private float _waysOwed;

	/// <summary>
	/// How the game's hours come now, whether it stands, and the seconds from this frame until the next is due: asked each frame, of the clock and
	/// nothing of the game. Null, as in a tool, has every arrow filled as far as its unit has walked and no farther.
	/// </summary>
	public Func<(EHourPace Pace, bool Paused, float UntilDue)>? Hours { get; set; }

	/// <summary>The counters are worked out again: how far the game has gone; where it jumped, every way is as if new.</summary>
	private void LookAtHours()
	{
		if (!_hours.Look(Time.GetTicksUsec() / 1000000.0, _state.TotalHours))
		{
			_fills.Clear();
		}
	}

	/// <summary>The selected units' ways as the game has them now, where it may be read: each told to its fill, and laid where it is another.</summary>
	private void LayFlowing(CCounterKind kind, CCounterMotion motion)
	{
		_waysRest = false;
		_onTheirWay.Clear();
		int count = 0;
		foreach (CUnit unit in _selection.Units)
		{
			if (!unit.IsMoving || unit.Location <= 0 || _paths.Texture(CMapArrows.TypeOf(_state, unit)) is not { } texture)
			{
				continue;
			}
			if (!_fills.TryGetValue(unit.Id, out CWayFill? fill))
			{
				_fills.Add(unit.Id, fill = new CWayFill());
			}
			_onTheirWay.Add(unit.Id);
			float walked = CMapArrows.WalkedOfLeg(_state, unit);
			fill.Take(unit.Location, unit.Path, walked, _hours.Ahead ? CMapArrows.NextHourOfLeg(_state, unit) : null,
				walked > 0f ? _hours.Passed : 0f);
			PointsOf(kind, unit, _read);
			CWay? drawn = count < _ways.Count ? _ways[count] : null;
			bool same = drawn is not null && drawn.Unit == unit.Id && ReferenceEquals(drawn.Texture, texture) && drawn.Fill is not null
				&& Same(drawn.Points, _read);
			if (!same)
			{
				Vector2 through = WayPointOf(unit, unit.Location);
				drawn = new CWay(unit.Id, new List<System.Numerics.Vector2>(_read), texture, walked)
				{
					Arrow = count, Fill = fill, Through = Told(through),
				};
				if (count < _ways.Count)
				{
					_ways[count] = drawn;
				}
				else
				{
					_ways.Add(drawn);
				}
			}
			if (!same || (!drawn!.Away && motion.Find(unit.Id) is { Travels: true }))
			{
				LayWay(drawn!);
			}
			count++;
		}
		_ways.RemoveRange(count, _ways.Count - count);
		_paths.Keep(count);
		if (_fills.Count > count)
		{
			_notAny.Clear();
			foreach (int unit in _fills.Keys)
			{
				if (!_onTheirWay.Contains(unit))
				{
					_notAny.Add(unit);
				}
			}
			foreach (int unit in _notAny)
			{
				_fills.Remove(unit);
			}
		}
		// This frame's step was left for here, so that it goes towards what was read and not what was read before.
		MoveWays();
	}

	private static bool Same(List<System.Numerics.Vector2> one, List<System.Numerics.Vector2> other)
	{
		if (one.Count != other.Count)
		{
			return false;
		}
		for (int index = 0; index < one.Count; index++)
		{
			if (one[index] != other[index])
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>A frame of the ways' filling: a test of a count where there is none.</summary>
	private void StepWays(double delta)
	{
		if (Motion is null)
		{
			return;
		}
		_waysOwed += (float)delta;
		// To be read from the game and laid later in this frame.
		if (_pathsStale && !Redraw.Held && _pathLayer.Visible && _selection.Count > 0)
		{
			return;
		}
		MoveWays();
	}

	private void MoveWays()
	{
		float seconds = _waysOwed;
		_waysOwed = 0f;
		if (seconds <= 0f || Hours is null)
		{
			return;
		}
		(EHourPace pace, bool paused, float untilDue) = Hours();
		bool ahead = _hours.Ahead;
		float share = _hours.Step(seconds, pace, paused, untilDue, Redraw.Held);
		if (_ways.Count == 0)
		{
			return;
		}
		if (ahead != _hours.Ahead)
		{
			// Another kind of speed: what the next hour will bring is to be read, or not looked for any longer.
			_pathsStale = true;
			Redraw.Request();
		}
		if (!paused || Redraw.Held || (Motion?.Runs ?? false))
		{
			_waysRest = false;
		}
		else if (_waysRest)
		{
			return;
		}
		var started = Debug.CFrameSections.Start();
		bool rest = paused;
		foreach (CWay way in _ways)
		{
			if (way.Fill is not { } fill)
			{
				continue;
			}
			rest &= !fill.Step(share, seconds, paused);
			// One whose counter travels is laid from it again each frame, filled by the way (FollowWays).
			if (way.Followed || way.Away || !_pathLayer.Visible)
			{
				continue;
			}
			float filled = fill.Filled(follows: false, 0f) / way.Legs;
			if (filled != way.Filled && InView(way))
			{
				way.Filled = filled;
				_paths.Fill(way.Arrow, filled);
			}
		}
		_waysRest = rest;
		Debug.CFrameSections.Stop(WaysSection, started);
	}

	private static readonly int WaysSection = Debug.CFrameSections.Register("ways filled");

	/// <summary>
	/// The cuts of a way's arrow that flows, and the share of them filled: each leg as long along it as any other, so the end of
	/// what is walked lies on the leg the unit is on as far as it has walked it. From a counter still on its way out of the
	/// province before, that leg comes first, bent from where the arrow before it ran to where the counter comes to stand.
	/// </summary>
	private List<CArrowSample> FlowingBandOf(CWay way, out float filled)
	{
		bool follows = false;
		float gone = 1f;
		IReadOnlyList<System.Numerics.Vector2> points = way.Points;
		way.Followed = false;
		if (Motion?.Find(way.Unit) is { Travels: true } glide)
		{
			way.Followed = true;
			_bent.Clear();
			_bent.Add(way.Points[0] + glide.Offset);
			follows = glide.Crosses && glide.Offset.Length() > Arrived;
			if (follows)
			{
				gone = glide.Gone;
				_bent.Add(way.Points[0] + (way.Through - way.Points[0]) * (1f - gone));
			}
			for (int index = 1; index < way.Points.Count; index++)
			{
				_bent.Add(way.Points[index]);
			}
			points = _bent;
		}
		List<CArrowSample> band = CArrowBand.Build(points, shortFirst: follows);
		// A point too near the next is left out of an arrow, and its leg with it.
		way.Legs = Mathf.Max(1, band.Count / CArrowBand.Cuts);
		filled = way.Filled = way.Fill!.Filled(follows, gone) / way.Legs;
		way.Length = 0f;
		for (int cut = 1; cut < band.Count; cut++)
		{
			way.Length += System.Numerics.Vector2.Distance(band[cut].Left + band[cut].Right, band[cut - 1].Left + band[cut - 1].Right) / 2f;
		}
		return band;
	}

	/// <summary>Where a unit's counter is drawn, nought where it is not in view: for the same log.</summary>
	public Vector2 CounterOf(int unit) => Motion?.Find(unit) is { } glide ? Drawn(glide.Goal + glide.Offset) : Vector2.Zero;

	/// <summary>
	/// Told each frame of the arrows drawn and how far each is filled, for a script that writes the motion down
	/// (<c>ways:</c>): the unit, where the filling ends on the map, how much of the arrow it is, how much of its leg the unit has
	/// walked by the game, and how much is shown.
	/// </summary>
	public void LogWays(Action<int, Vector2, float, float, float> line)
	{
		foreach (CWay way in _ways)
		{
			List<CArrowSample> band = BandOf(way, out float filled);
			if (band.Count < 2)
			{
				continue;
			}
			float place = Mathf.Clamp(filled * band.Count, 0f, band.Count - 1);
			// The original's effect fills to the cut after the last one reached.
			float end = way.Fill is not null && _paths.FillsBetweenCuts ? place : Mathf.Min(band.Count - 1, Mathf.Floor(place + 1e-3f) + 1);
			int cut = Mathf.Min(band.Count - 2, (int)end);
			CArrowSample from = band[cut], to = band[cut + 1];
			System.Numerics.Vector2 at = System.Numerics.Vector2.Lerp((from.Left + from.Right) / 2f, (to.Left + to.Right) / 2f, end - cut);
			line(way.Unit, Drawn(at), filled, way.Fill?.Walked ?? way.Walked, way.Fill?.At ?? way.Walked);
		}
	}
}
