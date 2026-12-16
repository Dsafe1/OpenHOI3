using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// A film's custom area (<c>docs/mechanics/video.md</c>, section 8, <i>The picker</i>): a rectangle of the map the player
/// draws, always the picture's shape, inside the map's edges - never across its seam, as a film places its counters and its
/// words by the map's own pixels - and no smaller than a fitted area (<see cref="CWikiVideoFit.LeastShare"/>). Held as the
/// text an area is typed in, <c>x,y,width,height</c> in map pixels, y counting north (<see cref="CWikiVideoArea"/>).
/// </summary>
public static class CWikiVideoBox
{
	/// <summary>A rectangle as an area is typed: <c>x,y,width,height</c>.</summary>
	public static string Text(CWikiMapView box) =>
		string.Create(CultureInfo.InvariantCulture, $"{box.X},{box.Y},{box.Width},{box.Height}");

	/// <summary>The rectangle an area is typed as; null where it is no four whole numbers - a preset's name.</summary>
	public static CWikiMapView? Parse(string area)
	{
		string[] parts = area.Split(',');
		if (parts.Length != 4 || !parts.All(p => int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)))
		{
			return null;
		}
		int[] box = parts.Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToArray();
		return new CWikiMapView(box[0], box[1], box[2], box[3]);
	}

	/// <summary>
	/// The rectangle dragged out from one corner to the pointer: the picture's shape, as large as the longer of the two ways
	/// dragged asks, held to the map's edges with the corner it was begun at kept - moved in from an edge only where the
	/// least size does not fit between.
	/// </summary>
	public static CWikiMapView Dragged(double cornerX, double cornerY, double toX, double toY, double aspect, int mapWidth, int mapHeight)
	{
		// Straight sideways it opens down, and straight up or down to the right, as a drag is mostly begun at the top left.
		bool east = toX >= cornerX, north = toY > cornerY;
		double high = Math.Max(Math.Abs(toY - cornerY), Math.Abs(toX - cornerX) / aspect);
		double roomX = east ? mapWidth - cornerX : cornerX, roomY = north ? mapHeight - cornerY : cornerY;
		high = Math.Max(Math.Min(high, Math.Min(roomY, roomX / aspect)), Least(mapHeight));
		return Of(east ? cornerX : cornerX - high * aspect, north ? cornerY : cornerY - high, high, aspect, mapWidth, mapHeight);
	}

	/// <summary>The rectangle moved by so many map pixels, its size kept, stopped at the map's edges.</summary>
	public static CWikiMapView Moved(CWikiMapView box, double east, double north, int mapWidth, int mapHeight) => box with
	{
		X = Held(box.X + east, mapWidth - box.Width),
		Y = Held(box.Y + north, mapHeight - box.Height),
	};

	/// <summary>
	/// Any region's view as a rectangle to go on from: made smaller about its middle where the map does not hold it - the
	/// world's, letterboxed - and moved in from the map's edges.
	/// </summary>
	public static CWikiMapView Inside(CWikiMapView view, double aspect, int mapWidth, int mapHeight)
	{
		double high = Math.Clamp(view.Height, Least(mapHeight), Math.Min(mapHeight, mapWidth / aspect));
		return Of(view.X + view.Width / 2.0 - high * aspect / 2, view.Y + view.Height / 2.0 - high / 2, high, aspect, mapWidth, mapHeight);
	}

	/// <summary>
	/// The map's columns a view shows, west to east: one stretch, or two where it runs past an edge into the other, the map
	/// being a cylinder.
	/// </summary>
	public static IReadOnlyList<(int From, int To)> Columns(CWikiMapView view, int mapWidth)
	{
		if (view.Width >= mapWidth)
		{
			return new[] { (0, mapWidth) };
		}
		int from = (view.X % mapWidth + mapWidth) % mapWidth, to = from + view.Width;
		return to <= mapWidth ? new[] { (from, to) } : new[] { (0, to - mapWidth), (from, mapWidth) };
	}

	private static double Least(int mapHeight) => mapHeight * CWikiVideoFit.LeastShare;

	private static CWikiMapView Of(double x, double y, double high, double aspect, int mapWidth, int mapHeight)
	{
		int height = Math.Min((int)Math.Round(high), mapHeight), width = Math.Min((int)Math.Round(height * aspect), mapWidth);
		return new CWikiMapView(Held(x, mapWidth - width), Held(y, mapHeight - height), width, height);
	}

	private static int Held(double at, int most) => (int)Math.Round(Math.Clamp(at, 0, Math.Max(0, most)));
}
