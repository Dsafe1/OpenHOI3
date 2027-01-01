using System.Collections.Generic;

namespace OpenHOI3.Content.Map;

/// <summary>
/// The water borders' quads, which the border cache holds by the map's tiles, gathered for the drawing into fewer and larger
/// pieces: squares of so many tiles a side, each tile's quads whole and in the tiles' order
/// (<c>docs/performance.md</c>, section 62).
/// </summary>
public static class CWaterBorderGroups
{
	/// <param name="tiles">Each tile's quads, a row of <paramref name="columns"/> tiles after another.</param>
	/// <param name="side">How many tiles a piece is wide and high.</param>
	/// <param name="most">The most quads in a piece; a square with more is given as several.</param>
	/// <returns>The first column of each piece's square and its quads, the squares by rows; none for a square without a quad.</returns>
	public static List<(int Column, IReadOnlyList<CWaterBorderQuad> Quads)> Of(IReadOnlyList<CWaterBorderQuad>[] tiles, int columns, int side, int most)
	{
		var pieces = new List<(int Column, IReadOnlyList<CWaterBorderQuad> Quads)>();
		int rows = (tiles.Length + columns - 1) / columns;
		for (int top = 0; top < rows; top += side)
		{
			for (int left = 0; left < columns; left += side)
			{
				var quads = new List<CWaterBorderQuad>();
				for (int row = top; row < top + side && row < rows; row++)
				{
					for (int column = left; column < left + side && column < columns; column++)
					{
						int tile = row * columns + column;
						if (tile >= tiles.Length || tiles[tile].Count == 0)
						{
							continue;
						}
						if (quads.Count > 0 && quads.Count + tiles[tile].Count > most)
						{
							pieces.Add((left, quads));
							quads = new List<CWaterBorderQuad>();
						}
						quads.AddRange(tiles[tile]);
					}
				}
				if (quads.Count > 0)
				{
					pieces.Add((left, quads));
				}
			}
		}
		return pieces;
	}
}
