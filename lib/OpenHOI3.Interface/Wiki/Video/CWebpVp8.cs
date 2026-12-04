using System;
using System.Buffers.Binary;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The VP8 key frame inside a lossy WebP picture (<c>docs/mechanics/video.md</c>, section 1): a WebP is a RIFF file -
/// <c>RIFF</c>, its size, <c>WEBP</c>, then chunks of a four-letter name, a size and the data, each padded to an even
/// length - and a lossy picture's <c>VP8 </c> chunk is a whole VP8 key frame, which a WebM takes as one frame of video as
/// it is. A lossless picture (<c>VP8L</c>) holds none.
/// </summary>
public static class CWebpVp8
{
	/// <summary>Where the <c>VP8 </c> chunk's data is in a WebP picture's bytes; null where it is no WebP or holds none.</summary>
	public static (int Offset, int Length)? Chunk(ReadOnlySpan<byte> webp)
	{
		if (webp.Length < 12 || !webp[..4].SequenceEqual("RIFF"u8) || !webp[8..12].SequenceEqual("WEBP"u8))
		{
			return null;
		}
		long end = Math.Min(webp.Length, 8L + BinaryPrimitives.ReadUInt32LittleEndian(webp[4..8]));
		long at = 12;
		while (at + 8 <= end)
		{
			ReadOnlySpan<byte> name = webp.Slice((int)at, 4);
			long size = BinaryPrimitives.ReadUInt32LittleEndian(webp.Slice((int)at + 4, 4));
			long data = at + 8;
			if (data + size > end)
			{
				return null;
			}
			if (name.SequenceEqual("VP8 "u8))
			{
				return ((int)data, (int)size);
			}
			at = data + size + (size & 1);
		}
		return null;
	}

	/// <summary>
	/// A VP8 frame's picture size, where it is a key frame: its first three bytes a frame tag whose lowest bit is clear, then
	/// the start code <c>9D 01 2A</c>, then the width and height in fourteen bits each (RFC 6386, section 9.1); null otherwise.
	/// </summary>
	public static (int Width, int Height)? KeyFrameSize(ReadOnlySpan<byte> vp8)
	{
		if (vp8.Length < 10 || (vp8[0] & 1) != 0 || vp8[3] != 0x9D || vp8[4] != 0x01 || vp8[5] != 0x2A)
		{
			return null;
		}
		int width = BinaryPrimitives.ReadUInt16LittleEndian(vp8[6..8]) & 0x3FFF;
		int height = BinaryPrimitives.ReadUInt16LittleEndian(vp8[8..10]) & 0x3FFF;
		return width > 0 && height > 0 ? (width, height) : null;
	}
}
