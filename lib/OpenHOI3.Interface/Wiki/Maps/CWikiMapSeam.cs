using System;
using System.Collections.Generic;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// The map's east-west seam (<c>docs/mechanics/wiki.md</c>, section 5a). The map is a cylinder - the province raster's
/// last column runs on into its first, in the Pacific - so a view may run past its eastern edge into its western, and a
/// place has a copy a map's width east and west of it. What framing a scene the short way round needs: where some land is
/// cut so that it lies in one piece, and which copy of a place is the one a view shows.
/// </summary>
public static class CWikiMapSeam
{
	/// <summary>
	/// Where the shortest stretch of the map's width that holds every box of some provinces begins: the eastern side of the
	/// widest gap between them, where the gap is wider than the one across the seam - the provinces west of it are then a
	/// map's width further east, beyond the seam; else 0, the provinces lying in one piece between the map's edges as they
	/// stand. A tie keeps them as they stand. Provinces not on the raster are passed over.
	/// </summary>
	public static int Cut(IReadOnlyList<CProvinceShape> shapes, IEnumerable<int> provinces, int mapWidth)
	{
		var spans = new List<(int Min, int Max)>();
		foreach (int province in provinces)
		{
			if (province > 0 && province < shapes.Count && !shapes[province].IsEmpty)
			{
				spans.Add((shapes[province].MinX, shapes[province].MaxX));
			}
		}
		if (spans.Count < 2 || mapWidth <= 0)
		{
			return 0;
		}
		spans.Sort();
		// The spans run together where they meet or overlap; a gap is the columns between one run and the next.
		int widest = -1, cut = 0;
		int runMax = spans[0].Max;
		for (int i = 1; i < spans.Count; i++)
		{
			int gap = spans[i].Min - runMax - 1;
			if (gap > widest)
			{
				widest = gap;
				cut = spans[i].Min;
			}
			runMax = Math.Max(runMax, spans[i].Max);
		}
		int acrossSeam = spans[0].Min + mapWidth - runMax - 1;
		return widest > acrossSeam ? cut : 0;
	}

	/// <summary>An x moved by whole widths of the map to the copy nearest another; one half a width away is moved toward it.</summary>
	public static int Nearest(int x, double to, int mapWidth)
	{
		if (mapWidth <= 0)
		{
			return x;
		}
		double copies = Math.Round((to - x) / mapWidth, MidpointRounding.AwayFromZero);
		return x + (int)copies * mapWidth;
	}

	/// <summary>Whether a view runs past an edge of the map, across the seam.</summary>
	public static bool Crosses(CWikiMapView view, int mapWidth) => view.X < 0 || view.X + view.Width > mapWidth;
}
