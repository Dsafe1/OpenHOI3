using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, where a mod's map look declares the counters' motion (<c>docs/mechanics/mapunits.md</c>, section 15): what stands
/// nearer the viewer is drawn over what stands farther (<see cref="CCounterOrder"/>), and is what a click there finds.
/// Without it the stacks are drawn in the original's order, kind by kind.
///
/// The stacks in the view are put in order as they are drawn, so that a canvas item's own number is its place, and at rest
/// nothing more is done. Only while a counter travels is it given a place of its own among them, a frame at a time, and
/// the items are told only where that has changed.
/// </summary>
public partial class CUnitCounters
{
	/// <summary>A stack in the view: its number among the stacks, the copy of the map it is on and how near it stands.</summary>
	private readonly record struct CSeenStack(int Stack, int Copy, CCounterDepth Depth);

	/// <summary>Items drawn one after the other that keep together: a stack's, or a counter's on its way.</summary>
	private readonly record struct CDrawnRun(int First, int End, CCounterDepth Depth, CCounterGlide? Glide, float Half, float Reach);

	/// <summary>The places of the items that lie over all the others begin here.</summary>
	private const int OverAll = 1 << 20;

	private readonly List<CSeenStack> _seen = new();
	private readonly List<CDrawnRun> _runs = new();

	/// <summary>The runs by their numbers from the farthest to the nearest, as the items were last placed.</summary>
	private readonly List<(CCounterDepth Depth, int Run)> _runOrder = new();

	/// <summary>The place in the order drawn each canvas item was last given.</summary>
	private readonly List<int> _placed = new();

	/// <summary>The run each stack's top counter was last drawn in, by the stack's number, below nought for one that was not; and each run's place in the order.</summary>
	private int[] _topRuns = Array.Empty<int>();
	private readonly List<int> _runPlaces = new();

	/// <summary>The lowest edge of each province's stacks in the view, where the counters are of several sizes, and the drawing it is of.</summary>
	private float[] _feet = Array.Empty<float>();
	private int[] _feetOf = Array.Empty<int>();
	private int _feetDrawing;

	private static readonly Comparison<CSeenStack> FartherSeen = (a, b) =>
	{
		int by = a.Depth.CompareTo(b.Depth);
		return by == 0 ? a.Copy.CompareTo(b.Copy) : by;
	};

	private static readonly Comparison<(CCounterDepth Depth, int Run)> FartherRun = (a, b) =>
	{
		int by = a.Depth.CompareTo(b.Depth);
		return by == 0 ? a.Run.CompareTo(b.Run) : by;
	};

	/// <summary>Whether the counters stand before one another by where they are: with a motion declared, whether the player has it on or not.</summary>
	private bool NearerOver => _motion is not null;

	private float Stretch => CCounterOrder.Stretch(Lean?.Camera.Tilt ?? 0f);

	private float ProvinceRow(int province) => _map.DisplayRow(_map.Positions[province].Y) + 0.5f;

	/// <summary>The stacks in the view given their depths and put in order, the farthest first; left as they are where the original's order is kept.</summary>
	private void OrderSeen(CCounterKind kind)
	{
		if (!NearerOver)
		{
			return;
		}
		Span<CSeenStack> seen = CollectionsMarshal.AsSpan(_seen);
		float stretch = Stretch;
		bool grows = CCounterOrder.Grows(kind.Type, CounterScale);
		if (grows && _feet.Length != _map.Positions.Count)
		{
			_feet = new float[_map.Positions.Count];
			_feetOf = new int[_map.Positions.Count];
		}
		_feetDrawing++;
		foreach (ref CSeenStack one in seen)
		{
			CMapStack stack = _stacks[one.Stack];
			bool apart = CCounterOrder.StandsApart(stack.Kind, _map.IsSea(stack.Province));
			float edge = CCounterOrder.LowestEdge(stack, grows ? Cursors().GetValueOrDefault(stack.Province) : 0, kind.Type, CounterScale, stretch);
			one = one with { Depth = new CCounterDepth((apart ? _places[one.Stack].Y : ProvinceRow(stack.Province)) + edge, stack.Province, stack.Kind) };
			if (grows && !apart)
			{
				// Of the several sizes of a province's stacks the lowest edge is all of theirs: they stay together.
				float before = _feetOf[stack.Province] == _feetDrawing ? _feet[stack.Province] : float.MinValue;
				_feet[stack.Province] = MathF.Max(before, one.Depth.Foot);
				_feetOf[stack.Province] = _feetDrawing;
			}
		}
		if (grows)
		{
			foreach (ref CSeenStack one in seen)
			{
				CMapStack stack = _stacks[one.Stack];
				if (!CCounterOrder.StandsApart(stack.Kind, _map.IsSea(stack.Province)))
				{
					one = one with { Depth = one.Depth with { Foot = _feet[stack.Province] } };
				}
			}
		}
		seen.Sort(FartherSeen);
		if (_topRuns.Length != _stacks.Count)
		{
			_topRuns = new int[_stacks.Count];
		}
		Array.Fill(_topRuns, -1);
	}

	/// <summary>No run yet: a drawing begins.</summary>
	private void ClearRuns()
	{
		_runs.Clear();
		_runPlaces.Clear();
		_runsTravel = false;
	}

	/// <summary>Items just drawn that keep together, a stack's from the bottom up - or, with a glide, a counter's on its way or going.</summary>
	private void AddRun(int first, int end, CCounterDepth depth, int stack, CCounterGlide? glide = null, float half = 0f, float aspect = 1f)
	{
		if (end <= first || !NearerOver)
		{
			return;
		}
		if (stack >= 0)
		{
			_topRuns[stack] = _runs.Count;                  // the last of a stack's holds its top counter
		}
		float stretch = Stretch;
		_runPlaces.Add(_runs.Count);
		_runs.Add(new CDrawnRun(first, end, depth, glide, half * stretch,
			(2f * half * MathF.Max(1f, aspect) + CCounterLayout.FanStep * CMapCounters.MostFanned) * stretch));
		_runsTravel |= glide is not null;
	}

	/// <summary>Whether a counter with a run of its own was still on its way as the runs were last put in order.</summary>
	private bool _runsTravel;

	/// <summary>
	/// The runs put in order as the counters on their way stand now, and the canvas items told their places where those are
	/// others than they were: each frame while one travels and once as the last has come. Nothing at rest, the items being
	/// in their order as they were drawn.
	/// </summary>
	private void OrderRuns()
	{
		if (!_runsTravel)
		{
			return;
		}
		_runsTravel = false;
		_runOrder.Clear();
		for (int index = 0; index < _runs.Count; index++)
		{
			CDrawnRun run = _runs[index];
			CCounterDepth depth = run.Depth;
			if (run.Glide is { } glide)
			{
				depth = CCounterOrder.OnTheWay(glide, run.Depth, run.Half, run.Reach);
				glide.Depth = depth;
				_runsTravel |= glide.Travels;
			}
			_runOrder.Add((depth, index));
		}
		CollectionsMarshal.AsSpan(_runOrder).Sort(FartherRun);
		int place = 0;
		for (int index = 0; index < _runOrder.Count; index++)
		{
			CDrawnRun run = _runs[_runOrder[index].Run];
			_runPlaces[_runOrder[index].Run] = index;
			for (int item = run.First; item < run.End; item++)
			{
				if (_placed[item] < OverAll)
				{
					PlaceItem(item, place);
				}
				place++;
			}
		}
	}

	/// <summary>A canvas item given its place in the order drawn, where it has another.</summary>
	private void PlaceItem(int item, int place)
	{
		if (_placed[item] != place)
		{
			_placed[item] = place;
			RenderingServer.CanvasItemSetDrawIndex(_items[item], place);
		}
	}

	/// <summary>Whether one stack's top counter is drawn over another's, both by their numbers among the stacks.</summary>
	private bool DrawnOver(int stack, int other)
	{
		if (!NearerOver || _topRuns.Length != _stacks.Count || Math.Max(_topRuns[stack], _topRuns[other]) >= _runPlaces.Count)
		{
			return stack > other;
		}
		return PlaceOfTop(stack) > PlaceOfTop(other);
	}

	private int PlaceOfTop(int stack) => _topRuns[stack] < 0 ? -1 : _runPlaces[_topRuns[stack]];
}
