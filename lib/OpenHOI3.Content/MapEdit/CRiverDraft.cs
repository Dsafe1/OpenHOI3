using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// A river being drawn from point to point (<c>docs/maprivers.md</c>, section 3). What is between two points is found: no slants, never beside
/// another river or itself - where the game would step over and follow that instead - and, if asked, along the provinces' borders. It is a
/// river of the picture only once it is finished (<see cref="CMapEditor.Draw"/>).
/// </summary>
public sealed class CRiverDraft
{
	/// <summary>How far apart two points may be, and how far round a stretch may go about the two.</summary>
	private const int Farthest = 500, About = 40;

	/// <summary>What a pixel off the border costs where the border is followed, and one off the straight line for each pixel it is off it.</summary>
	private const float OffBorder = 4f, OffLine = 0.4f;

	private readonly CMapFacts _facts;
	private readonly int _width;
	private readonly List<int> _places = new();
	private readonly HashSet<int> _own = new();
	private readonly List<int> _points = new();

	private CRiverDraft(CMapFacts facts, int start, bool goesOn)
	{
		_facts = facts;
		_width = facts.Map.Width;
		_places.Add(start);
		_own.Add(start);
		_points.Add(1);
		GoesOn = goesOn;
	}

	/// <summary>Its pixels so far. The first is its source, or with <see cref="GoesOn"/> the last of the river it goes on from.</summary>
	public IReadOnlyList<int> Places => _places;

	/// <summary>Whether it goes on from a river that ended on land.</summary>
	public bool GoesOn { get; }

	/// <summary>What it has come to.</summary>
	public ERiverGoal Goal { get; private set; }

	public bool Ended => Goal != ERiverGoal.Land;

	/// <summary>Whether there is enough of it to be a river: a source alone is none, and a junction wants a pixel between it and the source.</summary>
	public bool MayFinish => _places.Count >= (GoesOn || Goal != ERiverGoal.River ? 2 : 3);

	private CRiverFacts Rivers => _facts.Rivers;

	/// <summary>A river begun at a place - or gone on with, where one ends there on land - or why not.</summary>
	public static (CRiverDraft? Draft, string? Problem) Begin(CMapFacts facts, int place)
	{
		if (facts.RiverBitmap is null)
		{
			return (null, "The map has no rivers.bmp of its size.");
		}
		if (facts.Rivers.Nearest(place, 1) is { } near)
		{
			CRiverCourse? loose = facts.Rivers.Courses.FirstOrDefault(course => course.End == ERiverEnd.Land && course.Places.Count > 1
				&& Touches(facts, course.Places[^1], place));
			return loose is not null ? (new CRiverDraft(facts, loose.Places[^1], goesOn: true), null)
				: (null, facts.Rivers.At(near) == CRiverFacts.Source ? "A river begins here already. To lengthen it upstream, begin further up and end the new stretch on this source."
					: "Begin a river at its source, two pixels or more away from any other, and end it on the river it flows into.");
		}
		return facts.IsWaterAt(place) ? (null, "Begin a river on land: it ends where it meets water.") : (new CRiverDraft(facts, place, goesOn: false), null);
	}

	private static bool Touches(CMapFacts facts, int a, int b) => Math.Abs(a % facts.Map.Width - b % facts.Map.Width) <= 1 && Math.Abs(a / facts.Map.Width - b / facts.Map.Width) <= 1;

	/// <summary>The stretch from its end to a place, as it would be drawn.</summary>
	public CRiverLeg Reach(int place, bool alongBorders)
	{
		int from = _places[^1];
		if (Ended)
		{
			return CRiverLeg.No("It has ended.");
		}
		if (place == from)
		{
			return new CRiverLeg(Array.Empty<int>(), ERiverGoal.Land);
		}
		if (Math.Abs(from % _width - place % _width) > Farthest || Math.Abs(from / _width - place / _width) > Farthest)
		{
			return CRiverLeg.No("That is too far for one stretch: set a point between.");
		}
		if (_own.Contains(place))
		{
			return CRiverLeg.No("It would run into itself.");
		}
		// A river is easily missed by a pixel: the one nearest is meant.
		if (Rivers.Nearest(place, 1) is { } river && !_own.Contains(river))
		{
			return Into(from, river, alongBorders);
		}
		if (_facts.IsWaterAt(place))
		{
			List<int>? sea = Find(from, new HashSet<int> { place }, alongBorders, water: true, beside: -1);
			int shore = sea?.FindIndex(_facts.IsWaterAt) ?? -1;
			return shore < 0 ? CRiverLeg.No(NoWay) : new CRiverLeg(sea!.Take(shore + 1).ToList(), ERiverGoal.Water);
		}
		if (!Free(place, from, -1))
		{
			return CRiverLeg.No("Too close to itself or to another river, which the game would follow instead. To join that river, end on it.");
		}
		return Find(from, new HashSet<int> { place }, alongBorders, water: false, beside: -1) is { } land ? new CRiverLeg(land, ERiverGoal.Land) : CRiverLeg.No(NoWay);
	}

	private const string NoWay = "No way there over land that does not touch another river. A river cannot cross one: end it there.";

	private CRiverLeg Into(int from, int river, bool alongBorders)
	{
		byte number = Rivers.At(river);
		if (number == CRiverFacts.Junction)
		{
			return CRiverLeg.No("Another river joins here already. End this one a pixel or two further along.");
		}
		if (number == CRiverFacts.Source)
		{
			HashSet<int> beside = Rivers.Beside(river).Where(next => Free(next, from, river)).ToHashSet();
			beside.Remove(from);
			return Find(from, beside, alongBorders, water: false, beside: river) is { } up ? new CRiverLeg(up.Append(river).ToList(), ERiverGoal.Source) : CRiverLeg.No(NoWay);
		}
		// On the pixel meant where that can be, else on one of the river's about it, so that it does not turn back on itself.
		(CRiverLeg? first, bool barbed) = Joined(from, river, new[] { river }, alongBorders);
		if (first is null || barbed)
		{
			(CRiverLeg? about, bool still) = Joined(from, river, Rivers.Near(river, 2).Where(one => Rivers.At(one) is >= CRiverFacts.First and <= CRiverFacts.LastRiver && !_own.Contains(one)), alongBorders);
			first = about is not null && (first is null || !still) ? about : first;
		}
		return first ?? CRiverLeg.No("There is no room for a junction here. Try a pixel or two further along the river.");
	}

	/// <summary>
	/// The stretch that joins one of some pixels of a river. The junction lies between the two in one line: the game takes the pixel beyond it
	/// on the same side.
	/// </summary>
	/// <returns>And whether it turns back on itself just before the junction, which is drawn with a barb.</returns>
	private (CRiverLeg? Leg, bool Barbed) Joined(int from, int aim, IEnumerable<int> river, bool alongBorders)
	{
		var ends = new Dictionary<int, int>();
		foreach (int meant in river)
		{
			foreach (int junction in Rivers.Beside(meant).Where(next => Rivers.At(next) >= CRiverFacts.Water && !_facts.IsWaterAt(next) && !_own.Contains(next)))
			{
				int last = junction + (junction - meant);
				if (Math.Abs(last % _width - junction % _width) <= 1 && last >= 0 && last < _facts.Raster.Length && (last == from && (_places.Count > 1 || GoesOn) || Free(last, from, -1)))
				{
					ends.TryAdd(last, junction);
				}
			}
		}
		if (ends.TryGetValue(from, out int at))
		{
			return (new CRiverLeg(new[] { at }, ERiverGoal.River), false);
		}
		CRiverLeg? best = null;
		for (int tries = 0; tries < 6 && Find(from, ends.Keys.ToHashSet(), alongBorders, water: false, beside: -1, aim) is { } way; tries++)
		{
			(int last, int before) = (way[^1], ends[way[^1]]);
			var leg = new CRiverLeg(way.Append(before).ToList(), ERiverGoal.River);
			List<int> end = way.Prepend(from).TakeLast(3).ToList();
			if (!end.Zip(end.Skip(1)).Any(two => two.Second - two.First == last - before))
			{
				return (leg, false);
			}
			best ??= leg;
			ends.Remove(last);
		}
		return (best, true);
	}

	/// <summary>Whether a pixel of it may be a place: on no river, and beside none but the pixel it comes from - and the source it is to run into.</summary>
	private bool Free(int place, int from, int beside)
	{
		if (Rivers.At(place) < CRiverFacts.Water || _own.Contains(place))
		{
			return false;
		}
		foreach (int next in Rivers.Beside(place))
		{
			if (next != from && next != beside && (Rivers.At(next) < CRiverFacts.Water || _own.Contains(next)))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>The cheapest way from one place to any of some, the first left out; null with none.</summary>
	/// <param name="water">Whether it may go over water.</param>
	/// <param name="aim">What a straight way is straight to; the one goal where none is given.</param>
	private List<int>? Find(int from, HashSet<int> goals, bool alongBorders, bool water, int beside, int aim = -1)
	{
		if (goals.Count == 0)
		{
			return null;
		}
		int goal = aim >= 0 ? aim : goals.First();
		(int x0, int y0, int x1, int y1) = (from % _width, from / _width, goal % _width, goal / _width);
		int about = About + (Math.Abs(x0 - x1) + Math.Abs(y0 - y1)) / 4;
		(int left, int right) = (Math.Max(0, Math.Min(x0, x1) - about), Math.Min(_width - 1, Math.Max(x0, x1) + about));
		(int low, int high) = (Math.Max(0, Math.Min(y0, y1) - about), Math.Min(_facts.Map.Height - 1, Math.Max(y0, y1) + about));
		double length = Math.Max(1, Math.Sqrt((x1 - x0) * (double)(x1 - x0) + (y1 - y0) * (double)(y1 - y0)));
		float Cost(int place)
		{
			if (alongBorders)
			{
				return OnBorder(place) ? 1f : OffBorder;
			}
			double off = Math.Abs((y1 - y0) * (double)(place % _width - x0) - (x1 - x0) * (double)(place / _width - y0)) / length;
			return 1f + OffLine * (float)Math.Min(off, 20);
		}
		var came = new Dictionary<int, int> { [from] = from };
		var cost = new Dictionary<int, float> { [from] = 0 };
		var waiting = new PriorityQueue<int, float>();
		waiting.Enqueue(from, 0);
		var done = new HashSet<int>();
		while (waiting.TryDequeue(out int at, out _))
		{
			if (!done.Add(at))
			{
				continue;
			}
			if (goals.Contains(at))
			{
				var way = new List<int>();
				for (int step = at; step != from; step = came[step])
				{
					way.Add(step);
				}
				way.Reverse();
				return way;
			}
			foreach (int next in Rivers.Beside(at))
			{
				(int x, int y) = (next % _width, next / _width);
				if (x < left || x > right || y < low || y > high || done.Contains(next) || !water && _facts.IsWaterAt(next) || !Free(next, from, beside))
				{
					continue;
				}
				float sum = cost[at] + Cost(next);
				if (!cost.TryGetValue(next, out float had) || sum < had)
				{
					(cost[next], came[next]) = (sum, at);
					waiting.Enqueue(next, sum + goals.Min(one => Math.Abs(one % _width - x) + Math.Abs(one / _width - y)));
				}
			}
		}
		return null;
	}

	/// <summary>Whether a pixel of a land province lies beside another land province's.</summary>
	private bool OnBorder(int place)
	{
		int id = _facts.Raster[place];
		foreach (int next in Rivers.Beside(place))
		{
			if (_facts.Raster[next] != id && _facts.IsLand(_facts.Raster[next]) && _facts.IsLand(id))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>A stretch added: a point set.</summary>
	public void Add(CRiverLeg leg)
	{
		if (leg.Problem is not null || leg.Places.Count == 0)
		{
			return;
		}
		_places.AddRange(leg.Places);
		_own.UnionWith(leg.Places);
		_points.Add(_places.Count);
		Goal = leg.Goal;
	}

	/// <summary>The last point taken back; false where only the first is left.</summary>
	public bool Back()
	{
		if (_points.Count <= 1)
		{
			return false;
		}
		_points.RemoveAt(_points.Count - 1);
		_own.ExceptWith(_places.Skip(_points[^1]));
		_places.RemoveRange(_points[^1], _places.Count - _points[^1]);
		Goal = ERiverGoal.Land;
		return true;
	}

	/// <summary>The number each of its pixels gets, its width growing evenly from one to the other: 1, the narrowest, to 10.</summary>
	public List<(int Place, byte Number)> Painted(int widthAtSource, int widthAtEnd)
	{
		var painted = new List<(int, byte)>();
		for (int nth = GoesOn ? 1 : 0; nth < _places.Count; nth++)
		{
			bool last = nth == _places.Count - 1;
			painted.Add((_places[nth], nth == 0 ? CRiverFacts.Source : last && Goal == ERiverGoal.River ? CRiverFacts.Junction : Number(nth, _places.Count, widthAtSource, widthAtEnd)));
		}
		return painted;
	}

	/// <summary>The number of the nth of so many pixels of a river widening evenly, from one width to another as rivers.bmp numbers them.</summary>
	internal static byte Number(int nth, int count, int from, int to)
	{
		double part = count <= 1 ? 0 : nth / (double)(count - 1);
		return (byte)Math.Clamp((int)Math.Round(from + (to - from) * part, MidpointRounding.AwayFromZero), CRiverFacts.First, CRiverFacts.Widest);
	}
}
