using System;
using System.Collections.Generic;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A small map of a <see cref="CWikiMapFrame"/> painted from the province raster (<c>docs/mechanics/wiki.md</c>, section
/// 5): grey shades by role - the sea near black, others' land light, the trapped side's a little darker, the encircler's
/// dark - and the pocket red, a thin darker line where one province meets another, a stronger one where their holders
/// differ. The raster is sampled nearest-neighbour into the picture's size, north at the top. Reads the map alone, which
/// never changes, so it may paint while the game runs hours.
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
	/// provinces is on the raster. A pocket across the map's seam is not drawn across it: its box spans the map.
	/// </summary>
	public static CWikiMapView View(IReadOnlyList<CProvinceShape> shapes, IEnumerable<int> provinces, int mapWidth, int mapHeight)
	{
		int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
		foreach (int province in provinces)
		{
			if (province <= 0 || province >= shapes.Count || shapes[province].IsEmpty)
			{
				continue;
			}
			CProvinceShape shape = shapes[province];
			minX = Math.Min(minX, shape.MinX);
			minY = Math.Min(minY, shape.MinY);
			maxX = Math.Max(maxX, shape.MaxX);
			maxY = Math.Max(maxY, shape.MaxY);
		}
		if (minX == int.MaxValue || mapWidth <= 0 || mapHeight <= 0)
		{
			return default;
		}
		double centreX = (minX + maxX + 1) / 2.0, centreY = (minY + maxY + 1) / 2.0;
		double width = (maxX - minX + 1) * (1 + 2 * Margin), height = (maxY - minY + 1) * (1 + 2 * Margin);
		if (width < height * Aspect)
		{
			width = height * Aspect;
		}
		else
		{
			height = width / Aspect;
		}
		if (width < MinWidth)
		{
			width = MinWidth;
			height = MinHeight;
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
		int x = Math.Clamp((int)Math.Round(centreX - w / 2.0), 0, mapWidth - w);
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
	/// another province's - but not between two seas.
	/// </summary>
	public static byte[] Paint(Func<int, int, int> provinceAt, CWikiMapFrame frame, CWikiMapView view, int width, int height)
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
		EWikiMapRole Role(int id) => frame.Roles.TryGetValue(id, out EWikiMapRole role) ? role : id == 0 ? EWikiMapRole.Sea : EWikiMapRole.Other;
		string Holder(int id) => frame.Controllers.TryGetValue(id, out string? tag) ? tag : "";
		// 0 none, 1 a thin line, 2 a strong one.
		int Line(int a, int b)
		{
			if (a == b)
			{
				return 0;
			}
			EWikiMapRole ra = Role(a), rb = Role(b);
			if (ra == EWikiMapRole.Sea && rb == EWikiMapRole.Sea)
			{
				return 0;
			}
			return ra != rb || Holder(a) != Holder(b) ? 2 : 1;
		}
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				int at = y * width + x;
				int id = ids[at];
				int line = Math.Max(x + 1 < width ? Line(id, ids[at + 1]) : 0, y + 1 < height ? Line(id, ids[at + width]) : 0);
				(byte r, byte g, byte b) = Colour(Role(id));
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
