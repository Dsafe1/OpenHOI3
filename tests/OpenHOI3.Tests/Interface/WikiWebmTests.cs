using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The WebM the engine writes itself (<c>docs/mechanics/video.md</c>, section 1): read back element by element - the header,
/// the Segment's size, the SeekHead's places, the Info's length, the one VP8 track, a Cluster a second of key frames, and
/// a cue to each Cluster - and the VP8 frame lifted out of a WebP; and the NV12 that Windows' encoder is handed.
/// </summary>
public sealed class WikiWebmTests
{
	/// <summary>A VP8 key frame's header for the size, then some bytes of "picture" that tell the frames apart.</summary>
	private static byte[] KeyFrame(int width, int height, int tag)
	{
		var frame = new List<byte> { 0x10, 0x02, 0x00, 0x9D, 0x01, 0x2A, (byte)width, (byte)(width >> 8), (byte)height, (byte)(height >> 8) };
		frame.AddRange(Enumerable.Range(0, 5 + tag % 7).Select(i => (byte)(tag + i)));
		return frame.ToArray();
	}

	/// <summary>An element read back: its ID as written, where its data begins, and how long it is.</summary>
	private readonly record struct Element(uint Id, long Start, long Length, long Header)
	{
		public long End => Start + Length;
	}

	private static (ulong Value, int Length) Vint(byte[] b, long at, bool keepMarker)
	{
		int length = 1;
		while (length <= 8 && (b[at] & (0x80 >> (length - 1))) == 0)
		{
			length++;
		}
		ulong value = keepMarker ? b[at] : (ulong)(b[at] & (0xFF >> length));
		for (int i = 1; i < length; i++)
		{
			value = (value << 8) | b[at + i];
		}
		return (value, length);
	}

	private static List<Element> Children(byte[] b, long from, long to)
	{
		var found = new List<Element>();
		long at = from;
		while (at < to)
		{
			(ulong id, int idLength) = Vint(b, at, keepMarker: true);
			(ulong size, int sizeLength) = Vint(b, at + idLength, keepMarker: false);
			bool unknown = sizeLength == 8 && size == (1UL << 56) - 1;
			long start = at + idLength + sizeLength;
			long length = unknown ? to - start : (long)size;
			found.Add(new Element((uint)id, start, length, idLength + sizeLength));
			at = start + length;
		}
		Assert.Equal(to, at);
		return found;
	}

	private static ulong UInt(byte[] b, Element e) => b.Skip((int)e.Start).Take((int)e.Length).Aggregate(0UL, (v, x) => (v << 8) | x);

	private static Element One(List<Element> elements, uint id) => Assert.Single(elements, e => e.Id == id);

	[Fact]
	public void A_film_is_a_webm_of_vp8_key_frames_a_cluster_a_second_each_cued_and_sought()
	{
		var stream = new MemoryStream();
		var writer = new CWebmWriter(stream, 64, 48, 8, "OpenHOI3");
		var frames = Enumerable.Range(0, 20).Select(i => KeyFrame(64, 48, i)).ToList();
		foreach (byte[] each in frames)
		{
			writer.Add(each);
		}
		writer.Finish();
		byte[] b = stream.ToArray();

		List<Element> top = Children(b, 0, b.Length);
		Assert.Equal(new[] { CEbml.EbmlHeader, CEbml.Segment }, top.Select(e => e.Id));
		Element header = top[0];
		Assert.Equal("webm", Encoding.ASCII.GetString(b, (int)One(Children(b, header.Start, header.End), CEbml.DocType).Start, 4));
		// The Segment's size written at the end, to the file's last byte.
		Element segment = top[1];
		Assert.Equal(b.Length, segment.End);
		Assert.NotEqual((1UL << 56) - 1, Vint(b, segment.Start - 8, keepMarker: false).Value);

		List<Element> parts = Children(b, segment.Start, segment.End);
		Assert.Equal(new[] { CEbml.SeekHead, CEbml.VoidId, CEbml.Info, CEbml.Tracks, CEbml.Cluster, CEbml.Cluster, CEbml.Cluster, CEbml.Cues },
			parts.Select(e => e.Id));

		// The SeekHead's places, from the Segment's data.
		var seeks = Children(b, parts[0].Start, parts[0].End).Select(s => Children(b, s.Start, s.End)).ToList();
		Assert.Equal(3, seeks.Count);
		foreach (List<Element> seek in seeks)
		{
			Element id = One(seek, CEbml.SeekId);
			uint named = (uint)UInt(b, id);
			long position = segment.Start + (long)UInt(b, One(seek, CEbml.SeekPosition));
			Element target = Assert.Single(parts, p => p.Id == named);
			Assert.Equal(target.Start - target.Header, position);
		}

		// The Info: a millisecond a tick, and 20 frames at 8 a second are 2.5 seconds.
		List<Element> info = Children(b, parts[2].Start, parts[2].End);
		Assert.Equal(1_000_000UL, UInt(b, One(info, CEbml.TimestampScale)));
		Element duration = One(info, CEbml.Duration);
		Assert.Equal(2500.0, BinaryPrimitives.ReadDoubleBigEndian(b.AsSpan((int)duration.Start, 8)));

		// One VP8 track of the frames' size.
		Element entry = One(Children(b, parts[3].Start, parts[3].End), CEbml.TrackEntry);
		List<Element> track = Children(b, entry.Start, entry.End);
		Assert.Equal("V_VP8", Encoding.ASCII.GetString(b, (int)One(track, CEbml.CodecId).Start, 5));
		Assert.Equal(1UL, UInt(b, One(track, CEbml.TrackType)));
		Assert.Equal(125_000_000UL, UInt(b, One(track, CEbml.DefaultDuration)));
		List<Element> video = Children(b, One(track, CEbml.Video).Start, One(track, CEbml.Video).End);
		Assert.Equal(64UL, UInt(b, One(video, CEbml.PixelWidth)));
		Assert.Equal(48UL, UInt(b, One(video, CEbml.PixelHeight)));

		// A Cluster a second, 8, 8 and 4 frames, each a key frame of track 1 at its time, its data as handed over.
		var clusters = parts.Where(p => p.Id == CEbml.Cluster).ToList();
		int frame = 0;
		for (int c = 0; c < clusters.Count; c++)
		{
			List<Element> inside = Children(b, clusters[c].Start, clusters[c].End);
			Assert.Equal((ulong)(c * 1000), UInt(b, One(inside, CEbml.Timestamp)));
			foreach (Element block in inside.Where(e => e.Id == CEbml.SimpleBlock))
			{
				Assert.Equal(0x81, b[block.Start]);
				short relative = BinaryPrimitives.ReadInt16BigEndian(b.AsSpan((int)block.Start + 1, 2));
				Assert.Equal(CWebmWriter.Time(frame, 8) - c * 1000, relative);
				Assert.Equal(0x80, b[block.Start + 3]);
				Assert.Equal(frames[frame], b.AsSpan((int)block.Start + 4, (int)block.Length - 4).ToArray());
				frame++;
			}
		}
		Assert.Equal(20, frame);

		// A cue to each Cluster, at its time.
		var cues = Children(b, parts[^1].Start, parts[^1].End);
		Assert.Equal(3, cues.Count);
		for (int c = 0; c < cues.Count; c++)
		{
			List<Element> point = Children(b, cues[c].Start, cues[c].End);
			Assert.Equal((ulong)(c * 1000), UInt(b, One(point, CEbml.CueTime)));
			Element positions = One(point, CEbml.CueTrackPositions);
			long at = segment.Start + (long)UInt(b, One(Children(b, positions.Start, positions.End), CEbml.CueClusterPosition));
			Assert.Equal(clusters[c].Start - clusters[c].Header, at);
		}
	}

	[Fact]
	public void A_film_never_finished_holds_its_whole_seconds_to_the_files_end()
	{
		var stream = new MemoryStream();
		var writer = new CWebmWriter(stream, 64, 48, 4, "OpenHOI3");
		for (int i = 0; i < 9; i++)
		{
			writer.Add(KeyFrame(64, 48, i));
		}
		// The game left: two whole seconds written, the third's frame still in hand; the Segment's size unknown.
		byte[] b = stream.ToArray();
		List<Element> top = Children(b, 0, b.Length);
		Element segment = top[1];
		Assert.Equal((1UL << 56) - 1, Vint(b, segment.Start - 8, keepMarker: false).Value);
		Assert.Equal(2, Children(b, segment.Start, segment.End).Count(e => e.Id == CEbml.Cluster));
	}

	[Fact]
	public void Only_key_frames_of_the_films_size_are_taken()
	{
		var writer = new CWebmWriter(new MemoryStream(), 64, 48, 8, "OpenHOI3");
		Assert.Throws<InvalidDataException>(() => writer.Add(KeyFrame(32, 48, 0)));
		byte[] inter = KeyFrame(64, 48, 0);
		inter[0] |= 1;
		Assert.Throws<InvalidDataException>(() => writer.Add(inter));
		Assert.Throws<ArgumentOutOfRangeException>(() => new CWebmWriter(new MemoryStream(), 20_000, 48, 8, "OpenHOI3"));
	}

	[Fact]
	public void Frame_times_are_rounded_to_the_millisecond()
	{
		Assert.Equal(0, CWebmWriter.Time(0, 3));
		Assert.Equal(333, CWebmWriter.Time(1, 3));
		Assert.Equal(667, CWebmWriter.Time(2, 3));
		Assert.Equal(1000, CWebmWriter.Time(3, 3));
	}

	[Fact]
	public void Sizes_are_written_in_the_fewest_bytes_and_a_void_fills_its_room_exactly()
	{
		static byte[] Size(ulong size)
		{
			var s = new MemoryStream();
			CEbml.Size(s, size);
			return s.ToArray();
		}
		Assert.Equal(new byte[] { 0x80 }, Size(0));
		Assert.Equal(new byte[] { 0xFE }, Size(126));
		// 127 in one byte would be all ones, "unknown".
		Assert.Equal(new byte[] { 0x40, 0x7F }, Size(127));
		Assert.Equal(new byte[] { 0x20, 0x40, 0x00 }, Size(16_384));
		foreach (int room in new[] { 2, 11, 128, 129, 96 })
		{
			var s = new MemoryStream();
			CEbml.Void(s, room);
			Assert.Equal(room, s.Length);
			Assert.Equal(0xEC, s.ToArray()[0]);
		}
	}

	/// <summary>A RIFF chunk: its name, its size, its data, a byte of padding where the size is odd.</summary>
	private static IEnumerable<byte> Chunk(string name, byte[] data)
	{
		var bytes = new List<byte>(Encoding.ASCII.GetBytes(name));
		bytes.AddRange(BitConverter.GetBytes((uint)data.Length));
		bytes.AddRange(data);
		if (data.Length % 2 == 1)
		{
			bytes.Add(0);
		}
		return bytes;
	}

	private static byte[] Webp(params IEnumerable<byte>[] chunks)
	{
		var body = new List<byte>(Encoding.ASCII.GetBytes("WEBP"));
		foreach (IEnumerable<byte> chunk in chunks)
		{
			body.AddRange(chunk);
		}
		var file = new List<byte>(Encoding.ASCII.GetBytes("RIFF"));
		file.AddRange(BitConverter.GetBytes((uint)body.Count));
		file.AddRange(body);
		return file.ToArray();
	}

	[Fact]
	public void The_vp8_frame_is_lifted_out_of_a_lossy_webp_past_any_chunk_before_it()
	{
		byte[] frame = KeyFrame(1920, 1080, 3);
		byte[] simple = Webp(Chunk("VP8 ", frame));
		(int offset, int length) = CWebpVp8.Chunk(simple)!.Value;
		Assert.Equal(20, offset);
		Assert.Equal(frame, simple.AsSpan(offset, length).ToArray());
		Assert.Equal((1920, 1080), CWebpVp8.KeyFrameSize(frame));

		// The extended kind: a VP8X header and an odd-sized chunk before the frame, padded.
		byte[] extended = Webp(Chunk("VP8X", new byte[10]), Chunk("ICCP", new byte[3]), Chunk("VP8 ", frame));
		(offset, length) = CWebpVp8.Chunk(extended)!.Value;
		Assert.Equal(frame, extended.AsSpan(offset, length).ToArray());

		// A lossless picture holds no VP8 frame; nor does what is no WebP, or one cut short.
		Assert.Null(CWebpVp8.Chunk(Webp(Chunk("VP8L", new byte[12]))));
		Assert.Null(CWebpVp8.Chunk(Encoding.ASCII.GetBytes("RIFF\0\0\0\0WAVEfmt ")));
		Assert.Null(CWebpVp8.Chunk(simple.AsSpan(0, simple.Length - 4)));
	}

	[Fact]
	public void A_picture_is_made_nv12_in_bt601s_limited_range()
	{
		// Two by two: white, black, red, blue - one colour block, their average.
		byte[] rgba =
		{
			255, 255, 255, 255, 0, 0, 0, 255,
			255, 0, 0, 255, 0, 0, 255, 255,
		};
		var nv12 = new byte[CNv12.Length(2, 2)];
		CNv12.FromRgba(rgba, 2, 2, nv12);
		// The light: white 235, black 16, red 82, blue 41.
		Assert.Equal(new byte[] { 235, 16, 82, 41 }, nv12[..4]);
		// The average (128, 64, 128): its blue difference, then its red.
		Assert.Equal(new byte[] { 147, 152 }, nv12[4..]);
		Assert.Throws<ArgumentOutOfRangeException>(() => CNv12.FromRgba(new byte[12], 3, 1, new byte[6]));
	}
}
