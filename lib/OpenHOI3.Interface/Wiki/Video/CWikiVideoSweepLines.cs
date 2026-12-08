using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The front where land is being swept (<c>docs/mechanics/video.md</c>, section 4, <i>Borders that move</i>), in the view's
/// texels from its north-western corner: the moving edge inside each sweep - the line where its field meets its level,
/// by marching squares over the field, smoothed - and the lines between a sweeping province and its neighbours, each
/// point of them a front, or nothing, by who holds either side there as far as the sweep has come. A front where the two
/// are enemies, never a staircase: the province lines are the smooth chains the front is drawn along elsewhere
/// (<see cref="CWikiVideoChains"/>), cut where a sweep's edge meets them.
/// </summary>
public sealed class CWikiVideoSweepLines
{
	private readonly CWikiVideoChains _chains;
	private readonly Dictionary<int, List<(int A, int B)>> _pairsOf = new();

	public CWikiVideoSweepLines(CWikiVideoEdges edges, CWikiVideoChains chains)
	{
		_chains = chains;
		foreach ((int a, int b) in edges.Pairs)
		{
			Add(a, (a, b));
			Add(b, (a, b));
		}
	}

	private void Add(int province, (int, int) pair)
	{
		if (!_pairsOf.TryGetValue(province, out List<(int, int)>? list))
		{
			_pairsOf[province] = list = new List<(int, int)>();
		}
		list.Add(pair);
	}

	/// <summary>How many times an edge's line is corner-cut, as the chains are.</summary>
	public const int Cuts = CWikiVideoChains.Cuts;

	/// <summary>
	/// The lines of the sweeps under way: the pairs of provinces with a sweeping one among them, whose lines are drawn from
	/// here and not by who holds each whole; and the front's lines - each such pair's chains where the two sides' holders
	/// as swept are enemies, and each sweep's edge where its province's holder before and its taker are.
	/// <paramref name="holder"/> is a province's holder where no sweep is under way; <paramref name="enemies"/> whether two
	/// countries are at war now.
	/// </summary>
	public (HashSet<(int, int)> Pairs, List<Vector2[]> Fronts) Of(CWikiVideoSweeps sweeps, Func<int, string> holder, Func<string, string, bool> enemies)
	{
		var pairs = new HashSet<(int, int)>();
		var fronts = new List<Vector2[]>();
		foreach (CWikiVideoSweep sweep in sweeps.Active)
		{
			foreach (int p in sweep.Provinces)
			{
				if (_pairsOf.TryGetValue(p, out List<(int, int)>? list))
				{
					pairs.UnionWith(list);
				}
			}
		}
		foreach ((int a, int b) in pairs)
		{
			foreach (Vector2[] line in _chains.Between(a, b))
			{
				Split(line, a, b, sweeps, holder, enemies, fronts);
			}
		}
		foreach (CWikiVideoSweep sweep in sweeps.Active)
		{
			fronts.AddRange(Edge(sweeps, sweep, enemies));
		}
		return (pairs, fronts);
	}

	/// <summary>Who holds a province at a point of it as far as its sweep has come, and how far past its sweep's edge the point is.</summary>
	private static (string Holder, float Margin) At(int province, Vector2 at, CWikiVideoSweeps sweeps, Func<int, string> holder)
	{
		if (sweeps.Of(province) is not { } sweep)
		{
			return (holder(province), float.NaN);
		}
		float margin = sweeps.Levels[sweep.Number] - sweeps.FieldAt(at, sweep.Number);
		return (margin >= 0 ? sweep.After : sweep.BeforeOf(province) ?? "", margin);
	}

	/// <summary>A line between two provinces cut into the runs along which their holders there are enemies.</summary>
	private static void Split(Vector2[] line, int a, int b, CWikiVideoSweeps sweeps, Func<int, string> holder, Func<string, string, bool> enemies,
		List<Vector2[]> into)
	{
		if (line.Length < 2)
		{
			return;
		}
		var states = new (bool Front, float A, float B)[line.Length];
		for (int i = 0; i < line.Length; i++)
		{
			(string ha, float ma) = At(a, line[i], sweeps, holder);
			(string hb, float mb) = At(b, line[i], sweeps, holder);
			states[i] = (ha.Length > 0 && hb.Length > 0 && ha != hb && enemies(ha, hb), ma, mb);
		}
		List<Vector2>? run = null;
		for (int i = 0; i < line.Length; i++)
		{
			if (i > 0 && states[i].Front != states[i - 1].Front)
			{
				// Where a sweep's edge crosses the line between the two points: where its margin is nought.
				Vector2 cross = Vector2.Lerp(line[i - 1], line[i], Crossing(states[i - 1], states[i]));
				if (run is not null)
				{
					run.Add(cross);
					if (run.Count >= 2)
					{
						into.Add(run.ToArray());
					}
					run = null;
				}
				else
				{
					run = new List<Vector2> { cross };
				}
			}
			if (states[i].Front)
			{
				(run ??= new List<Vector2>()).Add(line[i]);
			}
		}
		if (run is { Count: >= 2 })
		{
			into.Add(run.ToArray());
		}
	}

	/// <summary>Where between two points a side's turning happens: its margin's nought, the first side's that turns; the middle else.</summary>
	private static float Crossing((bool, float A, float B) p, (bool, float A, float B) q)
	{
		static float? Nought(float m0, float m1) =>
			float.IsNaN(m0) || float.IsNaN(m1) || (m0 >= 0) == (m1 >= 0) || m0 == m1 ? null : Math.Clamp(m0 / (m0 - m1), 0f, 1f);
		return Nought(p.A, q.A) ?? Nought(p.B, q.B) ?? 0.5f;
	}

	/// <summary>
	/// A sweep's moving edge: the line where its field crosses its level, by marching squares over the texel middles that
	/// turn with it, the pieces whose middle lies in one of its provinces, where that province's holder before is an enemy
	/// of its taker - joined into chains and corner-cut. None at its very start or end.
	/// </summary>
	public static List<Vector2[]> Edge(CWikiVideoSweeps sweeps, CWikiVideoSweep sweep, Func<string, string, bool> enemies)
	{
		var lines = new List<Vector2[]>();
		float level = sweeps.Levels[sweep.Number];
		if (level <= 0 || level >= 1)
		{
			return lines;
		}
		int w = sweeps.Raster.Width;
		int[] at = sweeps.SweepAt, ids = sweeps.Raster.Ids;
		float[] field = sweeps.Field;
		int n = sweep.Number;
		var points = new Dictionary<long, Vector2>();
		var joins = new Dictionary<long, List<long>>();
		var hostile = new Dictionary<int, bool>();
		bool Hostile(int province)
		{
			if (!hostile.TryGetValue(province, out bool is_))
			{
				string? before = sweep.BeforeOf(province);
				hostile[province] = is_ = before is { Length: > 0 } && sweep.After.Length > 0 && before != sweep.After && enemies(before, sweep.After);
			}
			return is_;
		}
		// An edge between two texel middles, keyed by the first texel and its way: right (0) or down (1).
		long Key(int x, int y, int down) => ((long)(y * w + x) << 1) | (uint)down;
		Vector2 Cross(int x0, int y0, int x1, int y1, float v0, float v1)
		{
			float k = Math.Clamp((level - v0) / (v1 - v0), 0f, 1f);
			return new Vector2(x0 + 0.5f + (x1 - x0) * k, y0 + 0.5f + (y1 - y0) * k);
		}
		void Segment(long p, Vector2 pp, long q, Vector2 qp)
		{
			Vector2 middle = (pp + qp) / 2;
			int mx = (int)MathF.Floor(middle.X), my = (int)MathF.Floor(middle.Y);
			int province = ids[my * w + mx];
			if (!sweep.Turns(province) || !Hostile(province))
			{
				return;
			}
			points[p] = pp;
			points[q] = qp;
			Join(joins, p, q);
			Join(joins, q, p);
		}
		(int bx0, int by0, int bx1, int by1) = sweep.Box;
		for (int y = by0; y < by1; y++)
		{
			for (int x = bx0; x < bx1; x++)
			{
				int t0 = y * w + x, t1 = t0 + 1, t2 = t0 + w + 1, t3 = t0 + w;
				if (at[t0] != n || at[t1] != n || at[t2] != n || at[t3] != n)
				{
					continue;
				}
				float v0 = field[t0], v1 = field[t1], v2 = field[t2], v3 = field[t3];
				bool b0 = v0 <= level, b1 = v1 <= level, b2 = v2 <= level, b3 = v3 <= level;
				var crossings = new List<(long Key, Vector2 At)>(4);
				// Round the cell: its top, its right, its foot and its left.
				if (b0 != b1)
				{
					crossings.Add((Key(x, y, 0), Cross(x, y, x + 1, y, v0, v1)));
				}
				if (b1 != b2)
				{
					crossings.Add((Key(x + 1, y, 1), Cross(x + 1, y, x + 1, y + 1, v1, v2)));
				}
				if (b3 != b2)
				{
					crossings.Add((Key(x, y + 1, 0), Cross(x, y + 1, x + 1, y + 1, v3, v2)));
				}
				if (b0 != b3)
				{
					crossings.Add((Key(x, y, 1), Cross(x, y, x, y + 1, v0, v3)));
				}
				if (crossings.Count == 2)
				{
					Segment(crossings[0].Key, crossings[0].At, crossings[1].Key, crossings[1].At);
				}
				else if (crossings.Count == 4)
				{
					// A saddle: its middle on the side of the first corner keeps the first and third corners joined.
					bool middle = (v0 + v1 + v2 + v3) / 4 <= level;
					if (middle == b0)
					{
						Segment(crossings[0].Key, crossings[0].At, crossings[1].Key, crossings[1].At);
						Segment(crossings[2].Key, crossings[2].At, crossings[3].Key, crossings[3].At);
					}
					else
					{
						Segment(crossings[3].Key, crossings[3].At, crossings[0].Key, crossings[0].At);
						Segment(crossings[1].Key, crossings[1].At, crossings[2].Key, crossings[2].At);
					}
				}
			}
		}
		foreach ((List<long> chain, bool ring) in Chains(joins))
		{
			var line = new List<Vector2>(chain.Count);
			foreach (long key in chain)
			{
				line.Add(points[key]);
			}
			if (line.Count >= 2)
			{
				lines.Add(Smooth(line, ring));
			}
		}
		return lines;
	}

	private static void Join(Dictionary<long, List<long>> joins, long p, long q)
	{
		if (!joins.TryGetValue(p, out List<long>? list))
		{
			joins[p] = list = new List<long>(2);
		}
		list.Add(q);
	}

	/// <summary>Points joined in twos walked into chains - from each point where other than two meet, then the rings left - in a fixed order.</summary>
	private static List<(List<long> Points, bool Ring)> Chains(Dictionary<long, List<long>> joins)
	{
		var chains = new List<(List<long>, bool)>();
		var walked = new HashSet<(long, long)>();
		(long, long) Order(long p, long q) => p <= q ? (p, q) : (q, p);
		List<long> Walk(long from, long first)
		{
			var points = new List<long> { from };
			long at = from, to = first;
			while (true)
			{
				walked.Add(Order(at, to));
				points.Add(to);
				List<long> next = joins[to];
				if (next.Count != 2)
				{
					break;
				}
				long after = next[0] == at ? next[1] : next[0];
				if (walked.Contains(Order(to, after)))
				{
					break;
				}
				at = to;
				to = after;
			}
			return points;
		}
		var keys = new List<long>(joins.Keys);
		keys.Sort();
		foreach (long p in keys)
		{
			if (joins[p].Count == 2)
			{
				continue;
			}
			foreach (long q in joins[p])
			{
				if (!walked.Contains(Order(p, q)))
				{
					chains.Add((Walk(p, q), false));
				}
			}
		}
		foreach (long p in keys)
		{
			foreach (long q in joins[p])
			{
				if (!walked.Contains(Order(p, q)))
				{
					List<long> ring = Walk(p, q);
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

	/// <summary>A line's corners cut <see cref="Cuts"/> times (Chaikin's), an open one's ends kept; a ring's last point its first again.</summary>
	public static Vector2[] Smooth(List<Vector2> points, bool ring)
	{
		points = CWikiVideoChains.Relax(points, ring);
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
