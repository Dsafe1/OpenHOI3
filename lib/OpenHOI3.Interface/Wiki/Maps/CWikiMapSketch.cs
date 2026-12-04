using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A moment's overlays sketched over its painted picture (<see cref="CWikiMapPainter"/>), for the tools and the tests: paths
/// as lines two pixels wide - faint ones at 45% over the land - arrows as lines with a short head, each marker a filled
/// square for a counter (its plate's shade) or a dot for a mark, edged near black, those at one point stacked upward. No
/// words: the labels and a marker's words are the window's. What the window draws is its renderer's; this is a sketch to
/// see a scene's items where they stand.
/// </summary>
public static class CWikiMapSketch
{
	/// <summary>Draws the moment's paths, arrows and markers into RGBA bytes <paramref name="width"/> by <paramref name="height"/>, north at the top.</summary>
	public static void Draw(byte[] pixels, int width, int height, CWikiMapScene scene, CWikiMapMoment moment)
	{
		CWikiMapView view = scene.View;
		if (view.Width <= 0 || view.Height <= 0)
		{
			return;
		}
		(int X, int Y) At(CWikiMapPoint point) => ((int)((point.X - view.X + 0.5) * width / view.Width),
			(int)((view.Y + view.Height - 1 - point.Y + 0.5) * height / view.Height));
		var stacks = new Dictionary<(int, int), int>();
		foreach (CWikiMapLayer layer in scene.LayersOf(moment))
		{
			switch (layer)
			{
				case CWikiMapItems<CWikiMapPath> paths:
					foreach (CWikiMapPath path in paths.Items)
					{
						var colour = CWikiMapPainter.Colour(path.Shade);
						for (int i = 1; i < path.Points.Count; i++)
						{
							Line(pixels, width, height, At(path.Points[i - 1]), At(path.Points[i]), colour, path.Faint ? 0.45 : 1, 2);
						}
					}
					break;
				case CWikiMapItems<CWikiMapArrow> arrows:
					foreach (CWikiMapArrow arrow in arrows.Items)
					{
						var colour = CWikiMapPainter.Colour(arrow.Shade);
						(int X, int Y) from = At(arrow.From), to = At(arrow.To);
						Line(pixels, width, height, from, to, colour, 1, arrow.Style == EWikiMapArrowStyle.Advance ? 3 : 2);
						Box(pixels, width, height, to, 3, colour);
					}
					break;
				case CWikiMapItems<CWikiMapMarker> markers:
					foreach (CWikiMapMarker marker in markers.Items)
					{
						(int x, int y) = At(marker.At);
						int below = stacks.TryGetValue((x, y), out int n) ? n : 0;
						stacks[(x, y)] = below + 1;
						y -= below * 8;
						var colour = CWikiMapPainter.Colour(marker.Shade);
						if (marker.Type.Length > 0)
						{
							Box(pixels, width, height, (x, y), 5, (20, 20, 20));
							Box(pixels, width, height, (x, y), 4, colour);
						}
						else
						{
							Dot(pixels, width, height, (x, y), 4, (20, 20, 20));
							Dot(pixels, width, height, (x, y), 3, colour);
						}
					}
					break;
			}
		}
	}

	private static void Put(byte[] pixels, int width, int height, int x, int y, (byte R, byte G, byte B) colour, double alpha)
	{
		if (x < 0 || y < 0 || x >= width || y >= height)
		{
			return;
		}
		int at = (y * width + x) * 4;
		pixels[at] = (byte)Math.Round(pixels[at] + (colour.R - pixels[at]) * alpha);
		pixels[at + 1] = (byte)Math.Round(pixels[at + 1] + (colour.G - pixels[at + 1]) * alpha);
		pixels[at + 2] = (byte)Math.Round(pixels[at + 2] + (colour.B - pixels[at + 2]) * alpha);
		pixels[at + 3] = 255;
	}

	private static void Line(byte[] pixels, int width, int height, (int X, int Y) from, (int X, int Y) to, (byte R, byte G, byte B) colour, double alpha, int thick)
	{
		int steps = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
		var done = new HashSet<(int, int)>();
		for (int s = 0; s <= steps; s++)
		{
			double t = steps == 0 ? 0 : (double)s / steps;
			int x = (int)Math.Round(from.X + (to.X - from.X) * t), y = (int)Math.Round(from.Y + (to.Y - from.Y) * t);
			for (int dx = 0; dx < thick; dx++)
			{
				for (int dy = 0; dy < thick; dy++)
				{
					if (done.Add((x + dx, y + dy)))
					{
						Put(pixels, width, height, x + dx, y + dy, colour, alpha);
					}
				}
			}
		}
	}

	private static void Box(byte[] pixels, int width, int height, (int X, int Y) centre, int half, (byte R, byte G, byte B) colour)
	{
		for (int y = centre.Y - half; y <= centre.Y + half; y++)
		{
			for (int x = centre.X - half; x <= centre.X + half; x++)
			{
				Put(pixels, width, height, x, y, colour, 1);
			}
		}
	}

	private static void Dot(byte[] pixels, int width, int height, (int X, int Y) centre, int radius, (byte R, byte G, byte B) colour)
	{
		foreach (int y in Enumerable.Range(centre.Y - radius, 2 * radius + 1))
		{
			foreach (int x in Enumerable.Range(centre.X - radius, 2 * radius + 1))
			{
				if ((x - centre.X) * (x - centre.X) + (y - centre.Y) * (y - centre.Y) <= radius * radius)
				{
					Put(pixels, width, height, x, y, colour, 1);
				}
			}
		}
	}
}
