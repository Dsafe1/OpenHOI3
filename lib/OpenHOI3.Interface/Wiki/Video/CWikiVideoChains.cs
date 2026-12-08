using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The lines between two provinces as smooth curves, for a front drawn over a picture of the map (<c>docs/mechanics/video.md</c>,
/// section 4, <i>The lines</i>): the pixel edges between them (<see cref="CWikiVideoEdges"/>) cut into unit steps and
/// chained end to end - a chain ending where three or more steps meet or where the pair's edges stop, a ring where they
/// close - then each chain run through the middles of its steps, which turns a staircase into its diagonal, relaxed
/// (<see cref="Relaxations"/>) and its corners cut twice (Chaikin's), its two ends kept where they were so that chains meeting at a corner still meet. In the view's
/// texels from its north-western corner; worked out the first time a pair is asked for and kept.
/// </summary>
public sealed class CWikiVideoChains
{
	private readonly CWikiVideoEdges _edges;
	private readonly Dictionary<(int, int), IReadOnlyList<Vector2[]>> _smoothed = new();

	public CWikiVideoChains(CWikiVideoEdges edges) => _edges = edges;

	/// <summary>How many times each chain's corners are cut.</summary>
	public const int Cuts = 2;

	/// <summary>
	/// How many times each inner point of a chain is moved halfway to the middle of its two neighbours before its corners
	/// are cut (9 December 2026): a province's edge turning a corner every two or three texels - a jog of the raster rather
	/// than of the land - is laid into a curve, where cutting the corners alone left it a step at a film's scale.
	/// </summary>
	public const int Relaxations = 3;

	/// <summary>
	/// Points relaxed <see cref="Relaxations"/> times: each inner point - every point of a ring - moved halfway to the
	/// middle of its neighbours, an open line's ends kept where they are, so that lines meeting at a point still meet.
	/// </summary>
	public static List<Vector2> Relax(List<Vector2> points, bool ring)
	{
		int n = points.Count;
		if (n < 3)
		{
			return points;
		}
		var now = points.ToArray();
		var next = new Vector2[n];
		for (int pass = 0; pass < Relaxations; pass++)
		{
			for (int i = 0; i < n; i++)
			{
				if (!ring && (i == 0 || i == n - 1))
				{
					next[i] = now[i];
					continue;
				}
				Vector2 before = now[(i - 1 + n) % n], after = now[(i + 1) % n];
				next[i] = Vector2.Lerp(now[i], (before + after) / 2, 0.5f);
			}
			(now, next) = (next, now);
		}
		return new List<Vector2>(now);
	}

	/// <summary>The smooth lines between two provinces, either first; none where they do not meet in the view.</summary>
	public IReadOnlyList<Vector2[]> Between(int a, int b)
	{
		var key = (Math.Min(a, b), Math.Max(a, b));
		if (!_smoothed.TryGetValue(key, out IReadOnlyList<Vector2[]>? lines))
		{
			var made = new List<Vector2[]>();
			foreach ((List<(int X, int Y)> chain, bool ring) in Chains(_edges.Between(a, b)))
			{
				made.Add(Smooth(chain, ring));
			}
			_smoothed[key] = lines = made;
		}
		return lines;
	}

	/// <summary>
	/// Edges along a row or a column cut into unit steps and chained: each chain the points it runs through in turn, from a
	/// point where other than two steps meet to the next, or round a ring, which repeats no point.
	/// </summary>
	public static List<(List<(int X, int Y)> Points, bool Ring)> Chains(IReadOnlyList<(int X0, int Y0, int X1, int Y1)> edges)
	{
		var next = new Dictionary<(int, int), List<(int, int)>>();
		void Join((int, int) p, (int, int) q)
		{
			if (!next.TryGetValue(p, out var list))
			{
				next[p] = list = new List<(int, int)>(2);
			}
			list.Add(q);
		}
		foreach ((int x0, int y0, int x1, int y1) in edges)
		{
			int dx = Math.Sign(x1 - x0), dy = Math.Sign(y1 - y0);
			int steps = Math.Abs(x1 - x0) + Math.Abs(y1 - y0);
			for (int i = 0; i < steps; i++)
			{
				var p = (x0 + i * dx, y0 + i * dy);
				var q = (x0 + (i + 1) * dx, y0 + (i + 1) * dy);
				Join(p, q);
				Join(q, p);
			}
		}
		var walked = new HashSet<((int, int), (int, int))>();
		bool Walked((int, int) p, (int, int) q) => walked.Contains(Order(p, q));
		static ((int, int), (int, int)) Order((int, int) p, (int, int) q) => p.CompareTo(q) <= 0 ? (p, q) : (q, p);
		var chains = new List<(List<(int X, int Y)>, bool)>();
		List<(int, int)> Walk((int, int) from, (int, int) first)
		{
			var points = new List<(int, int)> { from };
			(int, int) at = from, to = first;
			while (true)
			{
				walked.Add(Order(at, to));
				points.Add(to);
				if (next[to].Count != 2)
				{
					break;
				}
				(int, int) after = next[to][0] == at ? next[to][1] : next[to][0];
				if (Walked(to, after))
				{
					break;
				}
				at = to;
				to = after;
			}
			return points;
		}
		// The points in a fixed order, so that the same edges always give the same chains.
		var points = new List<(int, int)>(next.Keys);
		points.Sort();
		foreach ((int, int) p in points)
		{
			if (next[p].Count == 2)
			{
				continue;
			}
			foreach ((int, int) q in next[p])
			{
				if (!Walked(p, q))
				{
					chains.Add((Walk(p, q), false));
				}
			}
		}
		foreach ((int, int) p in points)
		{
			foreach ((int, int) q in next[p])
			{
				if (!Walked(p, q))
				{
					List<(int, int)> ring = Walk(p, q);
					// A ring walked back to its start: the start is not repeated.
					if (ring.Count > 1 && ring[^1] == ring[0])
					{
						ring.RemoveAt(ring.Count - 1);
					}
					chains.Add((ring, true));
				}
			}
		}
		return chains;
	}

	/// <summary>
	/// A chain made smooth: through the middles of its steps, its ends kept - a ring through its middles alone, closed - then
	/// relaxed (<see cref="Relax"/>) and its corners cut <see cref="Cuts"/> times, each segment's quarter and three quarters taken for it. A ring's last point
	/// is its first again.
	/// </summary>
	public static Vector2[] Smooth(IReadOnlyList<(int X, int Y)> chain, bool ring)
	{
		var points = new List<Vector2>(chain.Count + 2);
		int n = chain.Count;
		if (ring)
		{
			for (int i = 0; i < n; i++)
			{
				(int X, int Y) p = chain[i], q = chain[(i + 1) % n];
				points.Add(new Vector2((p.X + q.X) / 2f, (p.Y + q.Y) / 2f));
			}
		}
		else
		{
			points.Add(new Vector2(chain[0].X, chain[0].Y));
			for (int i = 0; i + 1 < n; i++)
			{
				points.Add(new Vector2((chain[i].X + chain[i + 1].X) / 2f, (chain[i].Y + chain[i + 1].Y) / 2f));
			}
			points.Add(new Vector2(chain[n - 1].X, chain[n - 1].Y));
		}
		points = Relax(points, ring);
		for (int cut = 0; cut < Cuts && points.Count > 2; cut++)
		{
			var cutPoints = new List<Vector2>(points.Count * 2);
			int segments = ring ? points.Count : points.Count - 1;
			if (!ring)
			{
				cutPoints.Add(points[0]);
			}
			for (int i = 0; i < segments; i++)
			{
				Vector2 p = points[i], q = points[(i + 1) % points.Count];
				// An open chain's end segments keep their ends: only the inner point of each is taken.
				if (ring || i > 0)
				{
					cutPoints.Add(Vector2.Lerp(p, q, 0.25f));
				}
				if (ring || i < segments - 1)
				{
					cutPoints.Add(Vector2.Lerp(p, q, 0.75f));
				}
			}
			if (!ring)
			{
				cutPoints.Add(points[^1]);
			}
			points = cutPoints;
		}
		if (ring && points.Count > 0)
		{
			points.Add(points[0]);
		}
		return points.ToArray();
	}
}
