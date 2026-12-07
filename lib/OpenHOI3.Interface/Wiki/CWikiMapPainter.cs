using System;
using System.Collections.Generic;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A small map of a <see cref="CWikiMapFrame"/> - a moment of a map scene's fills and borders - painted from the province
/// raster (<c>docs/mechanics/wiki.md</c>, sections 5 and 5a), in a mode (<see cref="CWikiMapColouring"/>), or by its shades alone - the roles'
/// grey shades by role: the sea near black, others' land light, the trapped side's a little darker, the encircler's dark -
/// and the pocket red; a thin darker line where one province meets another, a stronger one where their holders differ.
/// The saved page's picture and the tools'; the window draws a scene with its GPU renderer. The raster is sampled nearest-neighbour into the
/// picture's size, north at the top. Reads the map alone, which never changes, so it may paint while the game runs hours.
/// </summary>
public static class CWikiMapPainter
{
	/// <summary>How far the view reaches past the land it is of, on each side, in that land's own width and height.</summary>
	public const double Margin = 0.5;

	/// <summary>The least a view shows, in map pixels, so that a pocket of one province still shows its neighbours; 3:2.</summary>
	public const int MinWidth = 165;
	public const int MinHeight = 110;

	/// <summary>A view's width over its height.</summary>
	public const double Aspect = 1.5;

	/// <summary>
	/// The view of some land: its provinces' box, widened by <see cref="Margin"/> on each side, made 3:2 about its centre and
	/// at least <see cref="MinWidth"/> by <see cref="MinHeight"/>, then moved inside the map. Empty where none of the
	/// provinces is on the raster. A pocket across the map's seam is not drawn across it: its box spans the map (a page's map
	/// of places is, <see cref="View(IReadOnlyList{CProvinceShape}, IEnumerable{int}, int, int, double, int, bool)"/>).
	/// </summary>
	public static CWikiMapView View(IReadOnlyList<CProvinceShape> shapes, IEnumerable<int> provinces, int mapWidth, int mapHeight) =>
		View(shapes, provinces, mapWidth, mapHeight, Margin, MinWidth);

	/// <summary>
	/// A view as <see cref="View(IReadOnlyList{CProvinceShape}, IEnumerable{int}, int, int)"/> with a margin and a least
	/// width of its own - a battle's close-up, nearer than a pocket's - its least height two thirds of that.
	/// </summary>
	public static CWikiMapView View(IReadOnlyList<CProvinceShape> shapes, IEnumerable<int> provinces, int mapWidth, int mapHeight, double margin, int minWidth) =>
		View(shapes, provinces, mapWidth, mapHeight, margin, minWidth, acrossSeam: false);

	/// <summary>
	/// A view as <see cref="View(IReadOnlyList{CProvinceShape}, IEnumerable{int}, int, int, double, int)"/>, on the map as
	/// the cylinder it is where <paramref name="acrossSeam"/> asks it: where the provinces lie in less of the map's width
	/// across its seam than between its edges (<see cref="CWikiMapSeam.Cut"/>) - a road from Manila to San Francisco - the
	/// box is of them across it; and the view, narrower than the map, is left about the box's middle rather than moved
	/// inside the map's edges, so that it may run past the eastern edge into the western - land by the seam, Wake or
	/// Hawaii, in the middle of its view as any other is. Its corner is brought inside the map. A scene in it gives its
	/// places at the copy nearest the view (<see cref="CWikiMapPlaces.Point(int, CWikiMapView)"/>).
	/// </summary>
	public static CWikiMapView View(IReadOnlyList<CProvinceShape> shapes, IEnumerable<int> provinces, int mapWidth, int mapHeight, double margin, int minWidth, bool acrossSeam)
	{
		IReadOnlyCollection<int> list = provinces as IReadOnlyCollection<int> ?? new List<int>(provinces);
		int cut = acrossSeam ? CWikiMapSeam.Cut(shapes, list, mapWidth) : 0;
		int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
		foreach (int province in list)
		{
			if (province <= 0 || province >= shapes.Count || shapes[province].IsEmpty)
			{
				continue;
			}
			CProvinceShape shape = shapes[province];
			// West of the cut is beyond the seam: a map's width further east.
			int shift = shape.MinX < cut ? mapWidth : 0;
			minX = Math.Min(minX, shape.MinX + shift);
			minY = Math.Min(minY, shape.MinY);
			maxX = Math.Max(maxX, shape.MaxX + shift);
			maxY = Math.Max(maxY, shape.MaxY);
		}
		if (minX == int.MaxValue || mapWidth <= 0 || mapHeight <= 0)
		{
			return default;
		}
		double centreX = (minX + maxX + 1) / 2.0, centreY = (minY + maxY + 1) / 2.0;
		double width = (maxX - minX + 1) * (1 + 2 * margin), height = (maxY - minY + 1) * (1 + 2 * margin);
		if (width < height * Aspect)
		{
			width = height * Aspect;
		}
		else
		{
			height = width / Aspect;
		}
		if (width < minWidth)
		{
			width = minWidth;
			height = minWidth == MinWidth ? MinHeight : minWidth / Aspect;
		}
		if (height > mapHeight)
		{
			height = mapHeight;
			width = height * Aspect;
		}
		if (width > mapWidth)
		{
			width = mapWidth;
			height = width / Aspect;
		}
		int w = Math.Max(1, (int)Math.Round(width)), h = Math.Max(1, (int)Math.Round(height));
		// Across the seam the map runs on: the corner is brought inside it, the view left running past its edge.
		int x = acrossSeam && w < mapWidth
			? ((int)Math.Round(centreX - w / 2.0) % mapWidth + mapWidth) % mapWidth
			: Math.Clamp((int)Math.Round(centreX - w / 2.0), 0, mapWidth - w);
		int y = Math.Clamp((int)Math.Round(centreY - h / 2.0), 0, mapHeight - h);
		return new CWikiMapView(x, y, w, h);
	}

	public static CWikiMapView View(CMap map, IEnumerable<int> provinces) => View(map.Shapes, provinces, map.Width, map.Height);

	/// <summary>Each role's shade.</summary>
	public static (byte R, byte G, byte B) Colour(EWikiMapRole role) => role switch
	{
		EWikiMapRole.Encircled => (196, 40, 36),
		EWikiMapRole.EncirclerSide => (88, 88, 92),
		EWikiMapRole.TrappedSide => (158, 158, 160),
		EWikiMapRole.Sea => (30, 34, 42),
		_ => (206, 206, 206),
	};

	/// <summary>What a line between two provinces leaves of the colour under it: one holder's, and two holders'.</summary>
	public const double ThinLine = 0.8;
	public const double StrongLine = 0.55;

	public static byte[] Paint(CMap map, CWikiMapFrame frame, CWikiMapView view, int width, int height) =>
		Paint(map.ProvinceAt, frame, view, width, height);

	/// <summary>
	/// The frame's picture, <paramref name="width"/> by <paramref name="height"/>, as RGBA bytes a row at a time from the top
	/// (north): each pixel the shade of the province under its centre, darkened where the pixel to its right or below is
	/// another province's - but not between two seas. Painted as the layers its roles stand for (<see cref="Layers"/>).
	/// </summary>
	public static byte[] Paint(Func<int, int, int> provinceAt, CWikiMapFrame frame, CWikiMapView view, int width, int height) =>
		Paint(provinceAt, view, Layers(frame), width, height);

	/// <summary>
	/// The layers a frame of roles alone stands for (<c>wiki.md</c>, section 5a): its roles as fills, and its holders as the
	/// borders', with a thin line between provinces.
	/// </summary>
	public static List<CWikiMapLayer> Layers(CWikiMapFrame frame)
	{
		var fills = new CWikiMapFills();
		foreach ((int id, EWikiMapRole role) in frame.Roles)
		{
			fills.Shades[id] = CWikiMapShade.Of(role);
		}
		var borders = new CWikiMapBorders();
		foreach ((int id, string tag) in frame.Controllers)
		{
			borders.Holders[id] = tag;
		}
		return new List<CWikiMapLayer> { fills, borders };
	}

	/// <summary>A shade's colour: a role's as <see cref="Colour(EWikiMapRole)"/> gives it, or the page's own.</summary>
	public static (byte R, byte G, byte B) Colour(CWikiMapShade shade) => shade.Own ? (shade.R, shade.G, shade.B) : Colour(shade.Role);

	/// <summary>A strip's frame: from its moment of the strip's scene where it has one, else from its roles.</summary>
	public static byte[] Paint(CMap map, CWikiMapStrip strip, CWikiMapFrame frame, int width, int height) =>
		strip.Scene is { } scene && frame.Moment is { } moment
			? Paint(map.ProvinceAt, scene, moment, width, height)
			: Paint(map.ProvinceAt, frame, strip.View, width, height);

	/// <summary>A moment of a scene, in the scene's view: the scene's layers and then its own (<see cref="CWikiMapScene.LayersOf"/>).</summary>
	public static byte[] Paint(Func<int, int, int> provinceAt, CWikiMapScene scene, CWikiMapMoment moment, int width, int height) =>
		Paint(provinceAt, scene.View, scene.LayersOf(moment), width, height);

	/// <summary>
	/// Layers of a scene painted by their shades alone, in no mode, <paramref name="width"/> by <paramref name="height"/> (the colouring's
	/// <see cref="Paint(Func{int, int, int}, CWikiMapView, CWikiMapColouring, int, int)"/>). Fills and borders alone: every
	/// other layer is skipped, left to a renderer that draws over the picture.
	/// </summary>
	public static byte[] Paint(Func<int, int, int> provinceAt, CWikiMapView view, IEnumerable<CWikiMapLayer> layers, int width, int height) =>
		Paint(provinceAt, view, CWikiMapColouring.Of(layers), width, height);

	/// <summary>A moment of a scene in a mode (<see cref="EWikiMapMode"/>), in the scene's view.</summary>
	public static byte[] Paint(Func<int, int, int> provinceAt, CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, int width, int height) =>
		Paint(provinceAt, scene.View, CWikiMapColouring.Of(scene, moment, mode), width, height);

	/// <summary>
	/// A strip's frame in a mode: from its moment where it has one; a frame of roles alone has no holders' colours, and is
	/// painted by its roles in every mode.
	/// </summary>
	public static byte[] Paint(CMap map, CWikiMapStrip strip, CWikiMapFrame frame, EWikiMapMode mode, int width, int height) =>
		strip.Scene is { } scene && frame.Moment is { } moment
			? Paint(map.ProvinceAt, scene, moment, mode, width, height)
			: Paint(map.ProvinceAt, frame, strip.View, width, height);

	/// <summary>
	/// A colouring painted (<see cref="CWikiMapColouring"/>), <paramref name="width"/> by <paramref name="height"/>, as RGBA
	/// bytes a row at a time from the top (north): each pixel the colour of the province under its centre, darkened where the
	/// pixel to its right or below is another province's and a line is drawn between them - to <see cref="StrongLine"/> of
	/// its colour for a strong one, <see cref="ThinLine"/> for a thin.
	/// </summary>
	public static byte[] Paint(Func<int, int, int> provinceAt, CWikiMapView view, CWikiMapColouring colouring, int width, int height)
	{
		var pixels = new byte[width * height * 4];
		if (width <= 0 || height <= 0 || view.Width <= 0 || view.Height <= 0)
		{
			return pixels;
		}
		var columns = new int[width];
		for (int x = 0; x < width; x++)
		{
			columns[x] = view.X + (int)((x + 0.5) * view.Width / width);
		}
		var ids = new int[width * height];
		for (int y = 0; y < height; y++)
		{
			// The raster's y counts north: the picture's top row is the view's northern edge.
			int row = view.Y + view.Height - 1 - (int)((y + 0.5) * view.Height / height);
			for (int x = 0; x < width; x++)
			{
				ids[y * width + x] = provinceAt(columns[x], row);
			}
		}
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				int at = y * width + x;
				int id = ids[at];
				int line = Math.Max(x + 1 < width ? colouring.Line(id, ids[at + 1]) : 0, y + 1 < height ? colouring.Line(id, ids[at + width]) : 0);
				(byte r, byte g, byte b) = colouring.Colour(id);
				double keep = line == 2 ? StrongLine : line == 1 ? ThinLine : 1;
				pixels[at * 4] = (byte)(r * keep);
				pixels[at * 4 + 1] = (byte)(g * keep);
				pixels[at * 4 + 2] = (byte)(b * keep);
				pixels[at * 4 + 3] = 255;
			}
		}
		return pixels;
	}
}
