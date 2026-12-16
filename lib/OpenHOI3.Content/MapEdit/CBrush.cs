using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.MapEdit;

/// <summary>The brush's shape: a round of so many pixels across, about a pixel or a corner of four.</summary>
public static class CBrush
{
	public const int Largest = 40;

	/// <summary>The pixels under a brush of a size with the pointer at a place of the map, x and y counting east and north.</summary>
	public static IEnumerable<(int X, int Y)> Pixels(double x, double y, int size)
	{
		size = Math.Clamp(size, 1, Largest);
		// An odd brush has a pixel in its middle, an even one a corner.
		double middleX = size % 2 == 1 ? Math.Floor(x) + 0.5 : Math.Round(x), middleY = size % 2 == 1 ? Math.Floor(y) + 0.5 : Math.Round(y);
		// A hair over half, so that small brushes are the round they look like and not a cross.
		double reach = size <= 2 ? size : size / 2.0 + 0.1;
		int left = (int)Math.Floor(middleX - size / 2.0), low = (int)Math.Floor(middleY - size / 2.0);
		for (int row = low; row < low + size; row++)
		{
			for (int column = left; column < left + size; column++)
			{
				double east = column + 0.5 - middleX, north = row + 0.5 - middleY;
				if (east * east + north * north <= reach * reach)
				{
					yield return (column, row);
				}
			}
		}
	}

	/// <summary>The points from one place to another close enough together that no brush skips between them.</summary>
	public static IEnumerable<(double X, double Y)> Between((double X, double Y) from, (double X, double Y) to)
	{
		int steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)) * 2));
		for (int step = 1; step <= steps; step++)
		{
			double part = step / (double)steps;
			yield return (from.X + (to.X - from.X) * part, from.Y + (to.Y - from.Y) * part);
		}
	}
}
