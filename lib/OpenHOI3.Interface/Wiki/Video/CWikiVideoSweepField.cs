using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// A sweep's field over its texels (<c>docs/mechanics/video.md</c>, section 4, <i>Borders that move</i>): each texel's
/// distance from the nearest seed walked inside the province - or the region - alone, so that the colour goes round a
/// lake or a neck of land rather than over it, divided by the largest: 0 at the seeds, 1 at the far side. And the ring
/// about it, a few texels deep, each given its nearest texel's field, so that the edge drawn through the field runs on up
/// to the province's own edge and the borders there turn with it.
/// </summary>
public static class CWikiVideoSweepField
{
	/// <summary>How many texels deep the ring about a sweep is.</summary>
	public const int RingDepth = 2;

	/// <summary>
	/// The steps of the walk and their lengths: the four sides, the four corners (√2) and the eight knight's moves (√5),
	/// a knight's move only where both texels it passes beside are in the walk - so that the distance is round within a few
	/// percent, where the eight steps alone make an octagon of it.
	/// </summary>
	private static readonly (int Dx, int Dy, float Length)[] Steps = Make();

	private static (int, int, float)[] Make()
	{
		var steps = new List<(int, int, float)>();
		for (int dy = -2; dy <= 2; dy++)
		{
			for (int dx = -2; dx <= 2; dx++)
			{
				int m = Math.Abs(dx) + Math.Abs(dy);
				bool knight = Math.Abs(dx) * Math.Abs(dy) == 2;
				if (m == 0 || (Math.Abs(dx) == 2 || Math.Abs(dy) == 2) && !knight)
				{
					continue;
				}
				steps.Add((dx, dy, MathF.Sqrt(dx * dx + dy * dy)));
			}
		}
		return steps.ToArray();
	}

	/// <summary>
	/// The field over <paramref name="texels"/> of a raster <paramref name="width"/> wide: each texel's distance from the
	/// nearest of <paramref name="seeds"/> (which are among the texels) walked within them, softened
	/// (<see cref="SoftenPasses"/>) and stretched to run from 0 at the nearest to the seeds to 1 at the farthest. A texel no
	/// walk reaches - a part cut off from the seeds - is as far as the farthest. With no seeds, every one 1.
	/// </summary>
	public static float[] Of(IReadOnlyList<int> texels, IEnumerable<int> seeds, int width)
	{
		var field = new float[texels.Count];
		if (texels.Count == 0)
		{
			return field;
		}
		(int x0, int y0, int x1, int y1) = Box(texels, width);
		int bw = x1 - x0 + 1, bh = y1 - y0 + 1;
		var local = new int[bw * bh];
		Array.Fill(local, -1);
		for (int i = 0; i < texels.Count; i++)
		{
			local[(texels[i] / width - y0) * bw + texels[i] % width - x0] = i;
		}
		int Local(int x, int y) => x < x0 || x > x1 || y < y0 || y > y1 ? -1 : local[(y - y0) * bw + x - x0];
		var distance = new float[texels.Count];
		Array.Fill(distance, float.MaxValue);
		var queue = new PriorityQueue<int, float>();
		foreach (int seed in seeds)
		{
			int i = Local(seed % width, seed / width);
			if (i >= 0 && distance[i] > 0)
			{
				distance[i] = 0;
				queue.Enqueue(i, 0);
			}
		}
		if (queue.Count == 0)
		{
			Array.Fill(field, 1f);
			return field;
		}
		while (queue.TryDequeue(out int i, out float d))
		{
			if (d > distance[i])
			{
				continue;
			}
			int x = texels[i] % width, y = texels[i] / width;
			foreach ((int dx, int dy, float length) in Steps)
			{
				int j = Local(x + dx, y + dy);
				if (j < 0 || d + length >= distance[j])
				{
					continue;
				}
				// A knight's move passes beside two texels: both the walk's, or it would cut a corner of another's land.
				if (Math.Abs(dx) == 2 && (Local(x + dx / 2, y) < 0 || Local(x + dx / 2, y + dy) < 0)
					|| Math.Abs(dy) == 2 && (Local(x, y + dy / 2) < 0 || Local(x + dx, y + dy / 2) < 0))
				{
					continue;
				}
				distance[j] = d + length;
				queue.Enqueue(j, distance[j]);
			}
		}
		float most = 0;
		foreach (float d in distance)
		{
			if (d < float.MaxValue)
			{
				most = MathF.Max(most, d);
			}
		}
		for (int i = 0; i < distance.Length; i++)
		{
			if (distance[i] == float.MaxValue)
			{
				distance[i] = most;
			}
		}
		// Softened, so that its lines near the seeds do not follow the raster's steps along the province's edge.
		for (int pass = 0; pass < SoftenPasses; pass++)
		{
			var softened = new float[distance.Length];
			for (int i = 0; i < texels.Count; i++)
			{
				int x = texels[i] % width, y = texels[i] / width;
				float sum = 0;
				int n = 0;
				for (int dy = -1; dy <= 1; dy++)
				{
					for (int dx = -1; dx <= 1; dx++)
					{
						int j = Local(x + dx, y + dy);
						if (j >= 0)
						{
							sum += distance[j];
							n++;
						}
					}
				}
				softened[i] = sum / n;
			}
			distance = softened;
		}
		float least = float.MaxValue;
		most = 0;
		foreach (float d in distance)
		{
			least = MathF.Min(least, d);
			most = MathF.Max(most, d);
		}
		for (int i = 0; i < field.Length; i++)
		{
			field[i] = most > least ? (distance[i] - least) / (most - least) : 0;
		}
		return field;
	}

	/// <summary>
	/// How many times the distances are averaged with their neighbours' within the walk (three by three) before they are
	/// divided: enough to round the raster's one-texel steps out of the lines near the seeds.
	/// </summary>
	public const int SoftenPasses = 3;

	/// <summary>The rectangle of some texels of a raster <paramref name="width"/> wide: first column and row, last column and row.</summary>
	public static (int X0, int Y0, int X1, int Y1) Box(IEnumerable<int> texels, int width)
	{
		int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
		foreach (int t in texels)
		{
			int x = t % width, y = t / width;
			x0 = Math.Min(x0, x);
			y0 = Math.Min(y0, y);
			x1 = Math.Max(x1, x);
			y1 = Math.Max(y1, y);
		}
		return x0 > x1 ? (0, 0, -1, -1) : (x0, y0, x1, y1);
	}

	/// <summary>
	/// The ring about some texels of a raster <paramref name="width"/> by <paramref name="height"/>: the texels outside them
	/// within <paramref name="depth"/> steps of a side, each with the field of the texel it was reached from first - its
	/// nearest, the earlier in the texels' order where as near - in the order reached.
	/// </summary>
	public static (int[] Texels, float[] Field) Ring(IReadOnlyList<int> texels, IReadOnlyList<float> field, int width, int height, int depth = RingDepth)
	{
		var value = new Dictionary<int, float>(texels.Count);
		for (int i = 0; i < texels.Count; i++)
		{
			value[texels[i]] = field[i];
		}
		var ring = new List<int>();
		var ringField = new List<float>();
		var frontier = new List<int>(texels);
		for (int step = 0; step < depth; step++)
		{
			var next = new List<int>();
			foreach (int t in frontier)
			{
				int x = t % width, y = t / width;
				float v = value[t];
				foreach (int n in new[] { x > 0 ? t - 1 : -1, x + 1 < width ? t + 1 : -1, y > 0 ? t - width : -1, y + 1 < height ? t + width : -1 })
				{
					if (n >= 0 && value.TryAdd(n, v))
					{
						ring.Add(n);
						ringField.Add(v);
						next.Add(n);
					}
				}
			}
			frontier = next;
		}
		return (ring.ToArray(), ringField.ToArray());
	}
}
