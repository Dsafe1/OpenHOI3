using System;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// The factions' wash over a Wiki map drawn through the map's surface, as bytes (<c>docs/mechanics/wiki.md</c>, section 5a):
/// a video's wash - each land province its colour in the mode at a strength, the sea one colour at another - filled at the
/// picture's own size, not a texel a map pixel: a world's view is seven million map pixels in a block of half a million.
/// Each pixel is the mean of four samples of the view, weighted by their alpha, so that a coast does not step; a sample off
/// the view adds nothing. Plain arithmetic over the raster, the colouring and the sea's ids.
/// </summary>
public static class CWikiMapWashFill
{
	/// <summary>
	/// The wash's bytes, RGBA, <paramref name="width"/> by <paramref name="height"/>: <paramref name="x"/>, <paramref name="y"/>,
	/// <paramref name="w"/> and <paramref name="h"/> the part of the view the picture shows, in its texels from its
	/// north-western corner; <paramref name="landAlpha"/> the land's alpha and <paramref name="sea"/> the sea's colour and alpha.
	/// </summary>
	public static byte[] Fill(CWikiMapRaster raster, Func<int, bool> isSea, CWikiMapColouring colouring, float x, float y, float w, float h,
		int width, int height, byte landAlpha, (byte R, byte G, byte B, byte A) sea)
	{
		int most = 0;
		foreach (int id in raster.Provinces)
		{
			most = Math.Max(most, id);
		}
		var palette = new uint[most + 1];
		uint seaColour = sea.R | (uint)sea.G << 8 | (uint)sea.B << 16 | (uint)sea.A << 24;
		foreach (int id in raster.Provinces)
		{
			if (id > 0 && !isSea(id))
			{
				(byte r, byte g, byte b) = colouring.Colour(id);
				palette[id] = r | (uint)g << 8 | (uint)b << 16 | (uint)landAlpha << 24;
			}
			else if (id > 0)
			{
				palette[id] = seaColour;
			}
		}
		width = Math.Max(1, width);
		height = Math.Max(1, height);
		var bytes = new byte[width * height * 4];
		int[] ids = raster.Ids;
		int rw = raster.Width, rh = raster.Height;
		float perX = w / width, perY = h / height;
		// Each sample's texel column, worked out once a picture's column: a quarter and three quarters across it.
		var columns = new int[width * 2];
		for (int px = 0; px < width; px++)
		{
			columns[2 * px] = (int)MathF.Floor(x + (px + 0.25f) * perX);
			columns[2 * px + 1] = (int)MathF.Floor(x + (px + 0.75f) * perX);
		}
		for (int py = 0; py < height; py++)
		{
			int row0 = (int)MathF.Floor(y + (py + 0.25f) * perY), row1 = (int)MathF.Floor(y + (py + 0.75f) * perY);
			for (int px = 0; px < width; px++)
			{
				uint r = 0, g = 0, b = 0, a = 0;
				for (int s = 0; s < 4; s++)
				{
					int tx = columns[2 * px + (s & 1)], ty = s < 2 ? row0 : row1;
					if (tx < 0 || ty < 0 || tx >= rw || ty >= rh)
					{
						continue;
					}
					int id = ids[ty * rw + tx];
					uint colour = id >= 0 && id < palette.Length ? palette[id] : 0;
					uint ca = colour >> 24;
					r += (colour & 0xFF) * ca;
					g += (colour >> 8 & 0xFF) * ca;
					b += (colour >> 16 & 0xFF) * ca;
					a += ca;
				}
				if (a > 0)
				{
					int at = (py * width + px) * 4;
					bytes[at] = (byte)(r / a);
					bytes[at + 1] = (byte)(g / a);
					bytes[at + 2] = (byte)(b / a);
					bytes[at + 3] = (byte)(a / 4);
				}
			}
		}
		return bytes;
	}
}
