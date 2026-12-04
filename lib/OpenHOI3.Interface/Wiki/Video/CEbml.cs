using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The pieces of EBML, the binary layout Matroska and WebM are written in (RFC 8794): an element is its ID, its size as a
/// variable-length integer, then its data. The IDs are given as they are written, their marker bits included
/// (<c>0x1A45DFA3</c> for the EBML header). <see cref="CWebmWriter"/> builds a film from these.
/// </summary>
public static class CEbml
{
	/// <summary>A size not known yet, as it is written: all ones in eight bytes, which a reader takes as running to the file's end.</summary>
	public static void UnknownSize(Stream to) => to.Write(new byte[] { 0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF });

	/// <summary>An element's ID, its bytes as they are written: one to four, the leading zero bytes left out.</summary>
	public static void Id(Stream to, uint id)
	{
		int bytes = id > 0xFF_FFFF ? 4 : id > 0xFFFF ? 3 : id > 0xFF ? 2 : 1;
		for (int i = bytes - 1; i >= 0; i--)
		{
			to.WriteByte((byte)(id >> (8 * i)));
		}
	}

	/// <summary>A size in the fewest bytes that hold it; a value of all ones in its length is "unknown", so one less is the most.</summary>
	public static void Size(Stream to, ulong size)
	{
		int length = 1;
		while (length < 8 && size >= (1UL << (7 * length)) - 1)
		{
			length++;
		}
		Size(to, size, length);
	}

	/// <summary>A size in exactly <paramref name="length"/> bytes - eight for one patched later.</summary>
	public static void Size(Stream to, ulong size, int length)
	{
		if (length is < 1 or > 8 || size >= (1UL << (7 * length)) - 1)
		{
			throw new ArgumentOutOfRangeException(nameof(size), size, $"does not fit in {length} bytes");
		}
		ulong marked = size | (1UL << (7 * length));
		for (int i = length - 1; i >= 0; i--)
		{
			to.WriteByte((byte)(marked >> (8 * i)));
		}
	}

	/// <summary>An unsigned integer element, in the fewest bytes (one for zero).</summary>
	public static void UInt(Stream to, uint id, ulong value)
	{
		int bytes = 1;
		while (bytes < 8 && value >> (8 * bytes) != 0)
		{
			bytes++;
		}
		Id(to, id);
		Size(to, (ulong)bytes);
		for (int i = bytes - 1; i >= 0; i--)
		{
			to.WriteByte((byte)(value >> (8 * i)));
		}
	}

	/// <summary>A floating-point element, eight bytes big-endian.</summary>
	public static void Float(Stream to, uint id, double value)
	{
		Id(to, id);
		Size(to, 8);
		Span<byte> bytes = stackalloc byte[8];
		BinaryPrimitives.WriteDoubleBigEndian(bytes, value);
		to.Write(bytes);
	}

	/// <summary>A string element in UTF-8, with no terminator.</summary>
	public static void Text(Stream to, uint id, string value)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(value);
		Binary(to, id, bytes);
	}

	/// <summary>A binary element: the bytes as they are.</summary>
	public static void Binary(Stream to, uint id, ReadOnlySpan<byte> bytes)
	{
		Id(to, id);
		Size(to, (ulong)bytes.Length);
		to.Write(bytes);
	}

	/// <summary>A master element of the elements <paramref name="body"/> writes, built in memory first so its size is known.</summary>
	public static void Master(Stream to, uint id, Action<Stream> body)
	{
		using var inner = new MemoryStream();
		body(inner);
		Id(to, id);
		Size(to, (ulong)inner.Length);
		inner.Position = 0;
		inner.CopyTo(to);
	}

	/// <summary>
	/// A Void element of exactly <paramref name="length"/> bytes in all, its ID and size counted - room kept to be written over
	/// later. At least two bytes; its size is written in one byte up to 126 of data, else in eight.
	/// </summary>
	public static void Void(Stream to, int length)
	{
		if (length < 2)
		{
			throw new ArgumentOutOfRangeException(nameof(length), length, "a Void element takes two bytes at least");
		}
		int sizeBytes = length - 2 < 127 ? 1 : 8;
		int data = length - 1 - sizeBytes;
		if (data < 0)
		{
			throw new ArgumentOutOfRangeException(nameof(length), length, "no Void element is that long");
		}
		Id(to, VoidId);
		Size(to, (ulong)data, sizeBytes);
		to.Write(new byte[data]);
	}

	// The elements a WebM of one video track uses (Matroska's element table).
	public const uint EbmlHeader = 0x1A45DFA3, EbmlVersion = 0x4286, EbmlReadVersion = 0x42F7, EbmlMaxIdLength = 0x42F2,
		EbmlMaxSizeLength = 0x42F3, DocType = 0x4282, DocTypeVersion = 0x4287, DocTypeReadVersion = 0x4285;
	public const uint Segment = 0x18538067, SeekHead = 0x114D9B74, Seek = 0x4DBB, SeekId = 0x53AB, SeekPosition = 0x53AC;
	public const uint Info = 0x1549A966, TimestampScale = 0x2AD7B1, Duration = 0x4489, MuxingApp = 0x4D80, WritingApp = 0x5741;
	public const uint Tracks = 0x1654AE6B, TrackEntry = 0xAE, TrackNumber = 0xD7, TrackUid = 0x73C5, TrackType = 0x83,
		FlagLacing = 0x9C, CodecId = 0x86, DefaultDuration = 0x23E383, Video = 0xE0, PixelWidth = 0xB0, PixelHeight = 0xBA;
	public const uint Cluster = 0x1F43B675, Timestamp = 0xE7, SimpleBlock = 0xA3;
	public const uint Cues = 0x1C53BB6B, CuePoint = 0xBB, CueTime = 0xB3, CueTrackPositions = 0xB7, CueTrack = 0xF7,
		CueClusterPosition = 0xF1;
	public const uint VoidId = 0xEC;
}
