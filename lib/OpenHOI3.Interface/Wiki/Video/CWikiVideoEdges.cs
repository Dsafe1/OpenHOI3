using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The lines between provinces in a view, for drawing a front or a country's border over a picture of the map
/// (<c>docs/mechanics/video.md</c>, section 4): for each pair of provinces that meet, the edges between their texels, in
/// the view's texels from its north-western corner, runs along a row or a column joined into one. Cut once a view.
/// </summary>
public sealed class CWikiVideoEdges
{
	private readonly Dictionary<(int, int), List<(int X0, int Y0, int X1, int Y1)>> _pairs = new();

	/// <summary>The edges between two provinces, either first; none where they do not meet in the view.</summary>
	public IReadOnlyList<(int X0, int Y0, int X1, int Y1)> Between(int a, int b) =>
		_pairs.TryGetValue((Math.Min(a, b), Math.Max(a, b)), out var edges) ? edges : Array.Empty<(int, int, int, int)>();

	/// <summary>Every pair of provinces that meet in the view, the lower id first.</summary>
	public IEnumerable<(int A, int B)> Pairs => _pairs.Keys;

	/// <summary>How many edges it holds, every pair's.</summary>
	private long _count;

	/// <summary>About how much memory it holds, in bytes: sixteen an edge, and some 80 a pair - its entry, its list and the list's spare room.</summary>
	public long Bytes => _count * 16 + _pairs.Count * 80L;

	/// <summary>
	/// The edges of a view's raster: between a texel and its eastern neighbour a vertical edge on their shared side, between a
	/// texel and its southern one a horizontal edge, where their provinces differ; edges in a row along one column, or along
	/// one row, between one pair, joined.
	/// </summary>
	public static CWikiVideoEdges Of(CWikiMapRaster raster)
	{
		var edges = new CWikiVideoEdges();
		int w = raster.Width, h = raster.Height;
		int[] ids = raster.Ids;
		// Horizontal edges, under row y: joined along the row while the pair stays the same.
		for (int y = 0; y + 1 < h; y++)
		{
			(int, int)? run = null;
			int start = 0;
			for (int x = 0; x <= w; x++)
			{
				(int, int)? pair = null;
				if (x < w)
				{
					int a = ids[y * w + x], b = ids[(y + 1) * w + x];
					if (a != b)
					{
						pair = (Math.Min(a, b), Math.Max(a, b));
					}
				}
				if (pair != run)
				{
					if (run is { } done)
					{
						edges.Add(done, (start, y + 1, x, y + 1));
					}
					run = pair;
					start = x;
				}
			}
		}
		// Vertical edges, right of column x: joined down the column.
		for (int x = 0; x + 1 < w; x++)
		{
			(int, int)? run = null;
			int start = 0;
			for (int y = 0; y <= h; y++)
			{
				(int, int)? pair = null;
				if (y < h)
				{
					int a = ids[y * w + x], b = ids[y * w + x + 1];
					if (a != b)
					{
						pair = (Math.Min(a, b), Math.Max(a, b));
					}
				}
				if (pair != run)
				{
					if (run is { } done)
					{
						edges.Add(done, (x + 1, start, x + 1, y));
					}
					run = pair;
					start = y;
				}
			}
		}
		return edges;
	}

	private void Add((int, int) pair, (int, int, int, int) edge)
	{
		if (!_pairs.TryGetValue(pair, out var list))
		{
			_pairs[pair] = list = new List<(int, int, int, int)>();
		}
		list.Add(edge);
		_count++;
	}
}
