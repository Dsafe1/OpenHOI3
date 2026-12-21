using System;
using System.IO;
using OpenHOI3.Content.Textures;

namespace OpenHOI3.UiCheck;

/// <summary>
/// A picture's size from its header alone, whatever its name says (<see cref="CTextureSniffer"/>): DDS and TGA by the
/// library's own headers, PNG by its first chunk, BMP by its info header, JPEG by its first frame's marker.
/// </summary>
internal static class CPictureHeader
{
	/// <summary>The width and height, or null where the file is none of those or ends before saying.</summary>
	public static (int Width, int Height)? Read(string path)
	{
		byte[] head;
		try
		{
			using FileStream stream = File.OpenRead(path);
			head = new byte[(int)Math.Min(stream.Length, 1 << 16)];
			stream.ReadExactly(head);
		}
		catch (IOException)
		{
			return null;
		}
		return Read(head);
	}

	public static (int Width, int Height)? Read(byte[] b)
	{
		switch (CTextureSniffer.Sniff(b))
		{
			case ETextureFormat.Dds:
				return CDdsHeader.Parse(b) is { } dds ? (dds.Width, dds.Height) : null;
			case ETextureFormat.Tga:
				return CTgaHeader.Parse(b) is { } tga ? (tga.Width, tga.Height) : null;
			case ETextureFormat.Png:
				return b.Length >= 24 ? (Big(b, 16), Big(b, 20)) : null;
			case ETextureFormat.Bmp:
				return (BitConverter.ToInt32(b, 18), Math.Abs(BitConverter.ToInt32(b, 22)));
			case ETextureFormat.Jpeg:
				return Jpeg(b);
			default:
				return null;
		}
	}

	private static int Big(byte[] b, int at) => (b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3];

	private static (int, int)? Jpeg(byte[] b)
	{
		int at = 2;
		while (at + 9 < b.Length && b[at] == 0xFF)
		{
			int marker = b[at + 1];
			int length = (b[at + 2] << 8) | b[at + 3];
			// The frame markers C0 to CF, less C4 (Huffman tables), C8 (reserved) and CC (arithmetic coding).
			if (marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
			{
				return ((b[at + 7] << 8) | b[at + 8], (b[at + 5] << 8) | b[at + 6]);
			}
			at += 2 + length;
		}
		return null;
	}
}
