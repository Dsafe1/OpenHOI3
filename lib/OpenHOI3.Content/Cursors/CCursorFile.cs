using System;
using System.Collections.Generic;
using System.Text;

namespace OpenHOI3.Content.Cursors;

/// <summary>
/// Reads a Windows cursor file as the original's <c>gfx/cursors</c> hold them, which Windows itself loads for it: a
/// <c>.cur</c> (an icon directory whose pictures carry a hotspot) or an <c>.ani</c> (a RIFF <c>ACON</c> of such pictures,
/// with how long each step shows and in what order). A picture is a bitmap of 1, 4, 8, 24 or 32 bits with its
/// transparency mask, or a PNG passed on whole. Every file of the base game and of BlackICE is 32 by 32 in 32 bits. See
/// <c>docs/mechanics/cursors.md</c>, section 1.
/// </summary>
public static class CCursorFile
{
	/// <summary>The size Windows draws a cursor at, whose picture is taken where a file holds several.</summary>
	public const int Size = 32;

	/// <summary>The cursor in a file's bytes, or null - with what is wrong said - where it is none.</summary>
	public static CCursorImage? Read(byte[] data, Action<string> problem)
	{
		try
		{
			if (data.Length >= 12 && Ascii(data, 0, 4) == "RIFF" && Ascii(data, 8, 4) == "ACON")
			{
				return ReadAnimated(data, problem);
			}
			CCursorFrame? frame = ReadDirectory(data, 0, data.Length, problem);
			return frame is null ? null : new CCursorImage(new[] { frame }, new[] { new CCursorStep(0, 0) });
		}
		catch (Exception e) when (e is ArgumentOutOfRangeException or IndexOutOfRangeException)
		{
			problem("it ends before what it says it holds");
			return null;
		}
	}

	private static CCursorImage? ReadAnimated(byte[] data, Action<string> problem)
	{
		int frames = 0, steps = 0, rate = 0;
		int[]? rates = null, sequence = null;
		var pictures = new List<CCursorFrame>();
		int end = Math.Min(data.Length, 8 + (int)UInt(data, 4));
		for (int at = 12; at + 8 <= end;)
		{
			string id = Ascii(data, at, 4);
			int size = (int)UInt(data, at + 4);
			int body = at + 8;
			switch (id)
			{
				case "anih":
					frames = (int)UInt(data, body + 4);
					steps = (int)UInt(data, body + 8);
					rate = (int)UInt(data, body + 28);
					break;
				case "rate":
					rates = Ints(data, body, size / 4);
					break;
				case "seq ":
					sequence = Ints(data, body, size / 4);
					break;
				case "LIST" when Ascii(data, body, 4) == "fram":
					for (int sub = body + 4; sub + 8 <= body + size;)
					{
						int subSize = (int)UInt(data, sub + 4);
						if (Ascii(data, sub, 4) == "icon" && ReadDirectory(data, sub + 8, subSize, problem) is { } picture)
						{
							pictures.Add(picture);
						}
						sub += 8 + subSize + (subSize & 1);
					}
					break;
			}
			at = body + size + (size & 1);
		}
		if (pictures.Count == 0)
		{
			problem("an animated cursor with no picture");
			return null;
		}
		if (frames != pictures.Count)
		{
			problem($"an animated cursor that says it has {frames} pictures and holds {pictures.Count}");
		}
		if (steps <= 0)
		{
			steps = pictures.Count;
		}
		var list = new List<CCursorStep>();
		for (int step = 0; step < steps; step++)
		{
			int frame = sequence is not null && step < sequence.Length ? sequence[step] : step;
			int jiffies = rates is not null && step < rates.Length ? rates[step] : rate;
			list.Add(new CCursorStep(Math.Clamp(frame, 0, pictures.Count - 1), Math.Max(1, jiffies)));
		}
		return new CCursorImage(pictures, list);
	}

	/// <summary>An icon directory's picture of the cursor's size, or its first where it has none of that size.</summary>
	private static CCursorFrame? ReadDirectory(byte[] data, int start, int length, Action<string> problem)
	{
		int kind = UShort(data, start + 2);
		int count = UShort(data, start + 4);
		if (UShort(data, start) != 0 || kind is not (1 or 2) || count == 0)
		{
			problem("not an icon or cursor file");
			return null;
		}
		int chosen = 0;
		for (int index = 0; index < count; index++)
		{
			int width = data[start + 6 + 16 * index];
			if ((width == 0 ? 256 : width) == Size)
			{
				chosen = index;
				break;
			}
		}
		int entry = start + 6 + 16 * chosen;
		// A cursor's entry carries its hotspot where an icon's carries its planes and bits; an icon points at its corner.
		int hotX = kind == 2 ? UShort(data, entry + 4) : 0;
		int hotY = kind == 2 ? UShort(data, entry + 6) : 0;
		int size = (int)UInt(data, entry + 8);
		int offset = start + (int)UInt(data, entry + 12);
		if (offset < start || offset + size > start + length || offset + size > data.Length)
		{
			problem("a picture that lies outside the file");
			return null;
		}
		if (size >= 8 && data[offset] == 0x89 && Ascii(data, offset + 1, 3) == "PNG")
		{
			int pngWidth = data[entry] == 0 ? 256 : data[entry];
			int pngHeight = data[entry + 1] == 0 ? 256 : data[entry + 1];
			return new CCursorFrame(pngWidth, pngHeight, hotX, hotY, Array.Empty<byte>(), data[offset..(offset + size)]);
		}
		return ReadBitmap(data, offset, hotX, hotY, problem);
	}

	/// <summary>A picture stored as a bitmap with no file header: its colours bottom up, then a one-bit mask of what is clear.</summary>
	private static CCursorFrame? ReadBitmap(byte[] data, int at, int hotX, int hotY, Action<string> problem)
	{
		int header = (int)UInt(data, at);
		int width = Int(data, at + 4);
		int height = Int(data, at + 8) / 2;
		int bits = UShort(data, at + 14);
		int compression = (int)UInt(data, at + 16);
		int used = (int)UInt(data, at + 32);
		if (compression != 0 || width <= 0 || height <= 0 || bits is not (1 or 4 or 8 or 24 or 32))
		{
			problem($"a picture of {bits} bits, compression {compression}, that is not read");
			return null;
		}
		int paletteSize = bits <= 8 ? (used > 0 ? used : 1 << bits) : 0;
		int palette = at + header;
		int colours = palette + 4 * paletteSize;
		int colourStride = (width * bits + 31) / 32 * 4;
		int mask = colours + colourStride * height;
		int maskStride = (width + 31) / 32 * 4;
		var rgba = new byte[width * height * 4];
		bool anyAlpha = false;
		for (int y = 0; y < height; y++)
		{
			int row = colours + colourStride * (height - 1 - y);
			for (int x = 0; x < width; x++)
			{
				byte r, g, b, a = 255;
				if (bits == 32)
				{
					int p = row + 4 * x;
					(b, g, r, a) = (data[p], data[p + 1], data[p + 2], data[p + 3]);
					anyAlpha |= a != 0;
				}
				else if (bits == 24)
				{
					int p = row + 3 * x;
					(b, g, r) = (data[p], data[p + 1], data[p + 2]);
				}
				else
				{
					int bitIndex = x * bits;
					int value = (data[row + bitIndex / 8] >> (8 - bits - bitIndex % 8)) & ((1 << bits) - 1);
					int p = palette + 4 * Math.Min(value, paletteSize - 1);
					(b, g, r) = (data[p], data[p + 1], data[p + 2]);
				}
				int o = 4 * (y * width + x);
				(rgba[o], rgba[o + 1], rgba[o + 2], rgba[o + 3]) = (r, g, b, a);
			}
		}
		// Thirty-two bits with any alpha go by the alpha, as Windows draws them; anything else by the mask, a set bit clear.
		if (bits != 32 || !anyAlpha)
		{
			for (int y = 0; y < height; y++)
			{
				int row = mask + maskStride * (height - 1 - y);
				for (int x = 0; x < width; x++)
				{
					bool clear = row + x / 8 < data.Length && ((data[row + x / 8] >> (7 - x % 8)) & 1) == 1;
					rgba[4 * (y * width + x) + 3] = clear ? (byte)0 : (byte)255;
				}
			}
		}
		return new CCursorFrame(width, height, hotX, hotY, rgba);
	}

	private static string Ascii(byte[] data, int at, int length) => Encoding.ASCII.GetString(data, at, length);

	private static int UShort(byte[] data, int at) => data[at] | data[at + 1] << 8;

	private static uint UInt(byte[] data, int at) => (uint)(data[at] | data[at + 1] << 8 | data[at + 2] << 16 | data[at + 3] << 24);

	private static int Int(byte[] data, int at) => (int)UInt(data, at);

	private static int[] Ints(byte[] data, int at, int count)
	{
		var values = new int[count];
		for (int i = 0; i < count; i++)
		{
			values[i] = Int(data, at + 4 * i);
		}
		return values;
	}
}
