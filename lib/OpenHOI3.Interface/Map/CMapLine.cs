using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// A straight line over the map's pixels for the country names (<c>docs/mechanics/mapnames.md</c>, section 3): rasterised
/// by Bresenham's walk and trimmed to the run of it that lies on a country's land.
/// </summary>
public static class CMapLine
{
	/// <summary>The most points a line is given [exe].</summary>
	public const int MostPoints = 256000;

	/// <summary>
	/// The pixels from one end to the other, both ends included, always in rising order of the axis the line is longer
	/// along - across where the two are equal - whichever end was given first [exe]: it is what settles the first of two
	/// equal runs, and which end a line over the most points loses.
	/// </summary>
	public static List<(int X, int Y)> Rasterise(int x0, int y0, int x1, int y1)
	{
		var points = new List<(int, int)>();
		bool steep = Math.Abs(x1 - x0) < Math.Abs(y1 - y0);
		(int from, int to, int minor, int minorEnd) = steep ? (y0, y1, x0, x1) : (x0, x1, y0, y1);
		if (from > to)
		{
			(from, to) = (to, from);
			(minor, minorEnd) = (minorEnd, minor);
		}
		int major = to - from, rise = Math.Abs(minorEnd - minor), step = minorEnd > minor ? 1 : -1;
		int error = 0;
		for (int at = from; at <= to && points.Count < MostPoints; at++)
		{
			points.Add(steep ? (minor, at) : (at, minor));
			error += rise;
			if (2 * error >= major)
			{
				minor += step;
				error -= major;
			}
		}
		return points;
	}

	/// <summary>
	/// The run of a line that a name may lie along, as the indices of its first and last point, or null: the line cut to
	/// its first and last pixels of the country's piece - not cut at all where it has none; nothing where a point left is
	/// off the map; then the longest run of pixels of the piece, land nobody controls, or - where the sea is allowed -
	/// sea, the first of equal runs winning, and the whole of what is left where there is no such run [exe]. Any other
	/// land breaks a run.
	/// </summary>
	public static (int First, int Last)? Trim(IReadOnlyList<(int X, int Y)> points, CMapNameWorld world, ISet<int> piece,
		bool seaAllowed)
	{
		if (points.Count == 0)
		{
			return null;
		}
		int first = -1, last = -1;
		for (int i = 0; i < points.Count; i++)
		{
			if (OnMap(world, points[i]) && piece.Contains(world.ProvinceAt(points[i].X, points[i].Y)))
			{
				if (first < 0)
				{
					first = i;
				}
				last = i;
			}
		}
		if (first < 0)
		{
			(first, last) = (0, points.Count - 1);
		}
		for (int i = first; i <= last; i++)
		{
			if (!OnMap(world, points[i]))
			{
				return null;
			}
		}
		(int First, int Last)? best = null;
		int start = -1;
		for (int i = first; i <= last + 1; i++)
		{
			bool good = i <= last && Allowed(world, world.ProvinceAt(points[i].X, points[i].Y), piece, seaAllowed);
			if (good && start < 0)
			{
				start = i;
			}
			else if (!good && start >= 0)
			{
				if (best is null || i - 1 - start > best.Value.Last - best.Value.First)
				{
					best = (start, i - 1);
				}
				start = -1;
			}
		}
		return best ?? (first, last);
	}

	private static bool OnMap(CMapNameWorld world, (int X, int Y) point)
	{
		return point.X >= 0 && point.Y >= 0 && point.X < world.Width && point.Y < world.Height;
	}

	/// <summary>
	/// Whether a run goes on over a pixel. One of no province - a colour <c>definition.csv</c> has no row for - is the
	/// original's province 0, which is land nobody controls, so a run crosses it [exe]: such specks lie all over Canada.
	/// </summary>
	private static bool Allowed(CMapNameWorld world, int province, ISet<int> piece, bool seaAllowed)
	{
		if (province <= 0)
		{
			return true;
		}
		if (!world.IsLand(province))
		{
			return seaAllowed;
		}
		return piece.Contains(province) || world.Controller(province) == 0;
	}
}
