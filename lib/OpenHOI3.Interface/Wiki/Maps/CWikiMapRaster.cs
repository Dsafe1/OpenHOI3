using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A scene's view cut from the province raster, a map pixel a texel, north at the top, for a renderer that draws a
/// colouring over province ids (<c>docs/mechanics/wiki.md</c>, section 5a): the ids, the lines between each texel and its
/// eastern and southern neighbour, and a palette of each province's colour. The ids are cut once a scene; the lines once
/// a moment - they are the same in every mode - and the palette once a moment and mode. Reads the map alone.
/// </summary>
public sealed class CWikiMapRaster
{
	/// <summary>Texels a row of a palette: a province's colour is at (id % 256, id / 256).</summary>
	public const int PaletteWidth = 256;

	public CWikiMapView View { get; }

	/// <summary>Each texel's province, a row at a time from the view's northern edge.</summary>
	public int[] Ids { get; }

	/// <summary>The provinces the view holds, each once, ascending.</summary>
	public IReadOnlyList<int> Provinces { get; }

	public int Width => View.Width;

	public int Height => View.Height;

	/// <summary>About how much memory it holds, in bytes: four a texel and four a province.</summary>
	public long Bytes => Ids.LongLength * 4 + Provinces.Count * 4L;

	private CWikiMapRaster(CWikiMapView view, int[] ids, IReadOnlyList<int> provinces)
	{
		View = view;
		Ids = ids;
		Provinces = provinces;
	}

	/// <summary>The view cut from the raster, whose y counts north: the first row is the view's top, its northern edge.</summary>
	public static CWikiMapRaster Of(Func<int, int, int> provinceAt, CWikiMapView view)
	{
		int width = Math.Max(0, view.Width), height = Math.Max(0, view.Height);
		var ids = new int[width * height];
		// The provinces seen marked by id, not kept in a sorted set: a world's view is seven million texels, which a tree
		// took a third of a second over. A negative id, which no map gives, is kept apart.
		var seen = new bool[4096];
		SortedSet<int>? negative = null;
		for (int y = 0; y < height; y++)
		{
			int row = view.Y + view.Height - 1 - y;
			for (int x = 0; x < width; x++)
			{
				int id = provinceAt(view.X + x, row);
				ids[y * width + x] = id;
				if ((uint)id < (uint)seen.Length)
				{
					seen[id] = true;
				}
				else if (id >= 0)
				{
					Array.Resize(ref seen, Math.Max(id + 1, seen.Length * 2));
					seen[id] = true;
				}
				else
				{
					(negative ??= new SortedSet<int>()).Add(id);
				}
			}
		}
		var provinces = negative is null ? new List<int>() : new List<int>(negative);
		for (int id = 0; id < seen.Length; id++)
		{
			if (seen[id])
			{
				provinces.Add(id);
			}
		}
		return new CWikiMapRaster(view, ids, provinces);
	}

	/// <summary>The ids as two bytes a texel, the low first: red + 256 * green, as the flat map's province texture.</summary>
	public byte[] IdBytes()
	{
		var bytes = new byte[Ids.Length * 2];
		for (int i = 0; i < Ids.Length; i++)
		{
			bytes[i * 2] = (byte)Ids[i];
			bytes[i * 2 + 1] = (byte)(Ids[i] >> 8);
		}
		return bytes;
	}

	/// <summary>
	/// The lines, two bytes a texel: the line to its eastern neighbour and the line to its southern one, each as
	/// <see cref="CWikiMapColouring.Line"/> gives it - 0 none, 1 thin, 2 strong. None past the view's edge.
	/// </summary>
	public byte[] Lines(CWikiMapColouring colouring)
	{
		var bytes = new byte[Ids.Length * 2];
		var known = new Dictionary<(int, int), byte>();
		byte Line(int a, int b)
		{
			if (a == b)
			{
				return 0;
			}
			(int, int) pair = (Math.Min(a, b), Math.Max(a, b));
			if (!known.TryGetValue(pair, out byte line))
			{
				line = (byte)colouring.Line(a, b);
				known[pair] = line;
			}
			return line;
		}
		for (int y = 0; y < Height; y++)
		{
			for (int x = 0; x < Width; x++)
			{
				int at = y * Width + x;
				bytes[at * 2] = x + 1 < Width ? Line(Ids[at], Ids[at + 1]) : (byte)0;
				bytes[at * 2 + 1] = y + 1 < Height ? Line(Ids[at], Ids[at + Width]) : (byte)0;
			}
		}
		return bytes;
	}

	/// <summary>Rows of a palette: enough for the highest id in the view.</summary>
	public int PaletteRows => (Provinces.Count == 0 ? 0 : Provinces[^1]) / PaletteWidth + 1;

	/// <summary>The palette, four bytes a texel, <see cref="PaletteWidth"/> by <see cref="PaletteRows"/>: each province of the view its colour, opaque.</summary>
	public byte[] Palette(CWikiMapColouring colouring)
	{
		var bytes = new byte[PaletteWidth * PaletteRows * 4];
		foreach (int id in Provinces)
		{
			(byte r, byte g, byte b) = colouring.Colour(id);
			bytes[id * 4] = r;
			bytes[id * 4 + 1] = g;
			bytes[id * 4 + 2] = b;
			bytes[id * 4 + 3] = 255;
		}
		return bytes;
	}
}
