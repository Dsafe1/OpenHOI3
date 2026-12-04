using System;
using System.Collections.Generic;
using System.IO;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// A WebM film of VP8 key frames, written as they come (<c>docs/mechanics/video.md</c>, section 1): the EBML header; a
/// Segment whose size is written as unknown until the end; room for the SeekHead; the Info - a millisecond a tick, and room
/// for the Duration; the Tracks - one track, <c>V_VP8</c>, its picture's size and a frame's duration; a Cluster a second,
/// each frame a SimpleBlock marked a key frame; and at the end the Cues, a point for each Cluster, then the Segment's size,
/// the Duration and the SeekHead written into their room. Each Cluster is written whole and flushed, so a film never
/// finished - the game left, or the process ended - still plays as far as it got. Nothing of Godot's: the frames are
/// handed over as VP8 data (<see cref="CWebpVp8"/>).
/// </summary>
public sealed class CWebmWriter
{
	/// <summary>The bytes kept for the SeekHead after the Segment's start: three Seeks fit in under 70.</summary>
	private const int SeekRoom = 96;

	/// <summary>The bytes of a Duration element - its ID, a size of one byte and eight of data - kept in the Info.</summary>
	private const int DurationRoom = 11;

	private readonly Stream _to;
	private readonly int _fps;
	private readonly long _segmentSize, _segmentData, _seekRoom, _durationRoom, _info, _tracks;
	private readonly List<(long Time, long Position)> _cues = new();
	private readonly MemoryStream _cluster = new();
	private long _clusterTime = -1;
	private bool _finished;

	/// <summary>The picture's size every frame has, and the frames a second.</summary>
	public int Width { get; }

	public int Height { get; }

	/// <summary>The frames written so far.</summary>
	public int Frames { get; private set; }

	/// <summary>
	/// Starts a film on a stream that can be sought - a file - written from where it stands: the header, the Segment's start,
	/// the Info and the Tracks. <paramref name="application"/> is the name the film says it was made by.
	/// </summary>
	public CWebmWriter(Stream to, int width, int height, int fps, string application)
	{
		if (!to.CanSeek || !to.CanWrite)
		{
			throw new ArgumentException("a WebM is written to a stream that can be sought", nameof(to));
		}
		if (width <= 0 || height <= 0 || width > 0x3FFF || height > 0x3FFF)
		{
			throw new ArgumentOutOfRangeException(nameof(width), $"{width} by {height}: VP8 takes 1 to 16,383 pixels a side");
		}
		if (fps <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(fps), fps, "frames a second");
		}
		_to = to;
		_fps = fps;
		Width = width;
		Height = height;
		CEbml.Master(to, CEbml.EbmlHeader, h =>
		{
			CEbml.UInt(h, CEbml.EbmlVersion, 1);
			CEbml.UInt(h, CEbml.EbmlReadVersion, 1);
			CEbml.UInt(h, CEbml.EbmlMaxIdLength, 4);
			CEbml.UInt(h, CEbml.EbmlMaxSizeLength, 8);
			CEbml.Text(h, CEbml.DocType, "webm");
			CEbml.UInt(h, CEbml.DocTypeVersion, 2);
			CEbml.UInt(h, CEbml.DocTypeReadVersion, 2);
		});
		CEbml.Id(to, CEbml.Segment);
		_segmentSize = to.Position;
		CEbml.UnknownSize(to);
		_segmentData = to.Position;
		_seekRoom = to.Position;
		CEbml.Void(to, SeekRoom);
		_info = to.Position;
		long durationAt = 0, infoLength = 0;
		CEbml.Master(to, CEbml.Info, i =>
		{
			CEbml.UInt(i, CEbml.TimestampScale, 1_000_000);
			durationAt = i.Position;
			CEbml.Void(i, DurationRoom);
			CEbml.Text(i, CEbml.MuxingApp, application);
			CEbml.Text(i, CEbml.WritingApp, application);
			infoLength = i.Position;
		});
		// The Info's data ends where the stream now stands.
		_durationRoom = to.Position - infoLength + durationAt;
		_tracks = to.Position;
		CEbml.Master(to, CEbml.Tracks, t => CEbml.Master(t, CEbml.TrackEntry, e =>
		{
			CEbml.UInt(e, CEbml.TrackNumber, 1);
			CEbml.UInt(e, CEbml.TrackUid, 1);
			CEbml.UInt(e, CEbml.TrackType, 1);
			CEbml.UInt(e, CEbml.FlagLacing, 0);
			CEbml.Text(e, CEbml.CodecId, "V_VP8");
			CEbml.UInt(e, CEbml.DefaultDuration, (ulong)Math.Round(1e9 / fps));
			CEbml.Master(e, CEbml.Video, v =>
			{
				CEbml.UInt(v, CEbml.PixelWidth, (ulong)width);
				CEbml.UInt(v, CEbml.PixelHeight, (ulong)height);
			});
		}));
		to.Flush();
	}

	/// <summary>A frame's time in milliseconds: the <paramref name="frame"/>th at <paramref name="fps"/> a second, to the nearest.</summary>
	public static long Time(long frame, int fps) => (frame * 2000 + fps) / (2L * fps);

	/// <summary>The film's length in milliseconds, its last frame's time and duration.</summary>
	public double Duration => Frames * 1000.0 / _fps;

	/// <summary>
	/// The next frame: VP8 data that is a key frame of the film's size (<see cref="CWebpVp8.KeyFrameSize"/>); a Cluster is
	/// written each time a second is full.
	/// </summary>
	public void Add(ReadOnlySpan<byte> vp8)
	{
		if (_finished)
		{
			throw new InvalidOperationException("the film is finished");
		}
		if (CWebpVp8.KeyFrameSize(vp8) is not { } size)
		{
			throw new InvalidDataException("not a VP8 key frame");
		}
		if (size.Width != Width || size.Height != Height)
		{
			throw new InvalidDataException($"a frame of {size.Width} by {size.Height} in a film of {Width} by {Height}");
		}
		long time = Time(Frames, _fps);
		if (Frames % _fps == 0)
		{
			CloseCluster();
			_clusterTime = time;
			CEbml.UInt(_cluster, CEbml.Timestamp, (ulong)time);
		}
		// A SimpleBlock: the track as a one-byte number, the time from the Cluster's as sixteen bits, and its flags - a key frame.
		CEbml.Id(_cluster, CEbml.SimpleBlock);
		CEbml.Size(_cluster, (ulong)(4 + vp8.Length));
		_cluster.WriteByte(0x81);
		short relative = checked((short)(time - _clusterTime));
		_cluster.WriteByte((byte)(relative >> 8));
		_cluster.WriteByte((byte)relative);
		_cluster.WriteByte(0x80);
		_cluster.Write(vp8);
		Frames++;
	}

	/// <summary>The Cluster in hand written, with a cue to it, and the file flushed.</summary>
	private void CloseCluster()
	{
		if (_cluster.Length == 0)
		{
			return;
		}
		_cues.Add((_clusterTime, _to.Position - _segmentData));
		CEbml.Id(_to, CEbml.Cluster);
		CEbml.Size(_to, (ulong)_cluster.Length);
		_cluster.Position = 0;
		_cluster.CopyTo(_to);
		_cluster.SetLength(0);
		_to.Flush();
	}

	/// <summary>
	/// The film closed: the last Cluster and the Cues written, then the Segment's size, the Duration and the SeekHead put in
	/// their room. The stream is left at the end, and open.
	/// </summary>
	public void Finish()
	{
		if (_finished)
		{
			return;
		}
		_finished = true;
		CloseCluster();
		long cues = _to.Position;
		if (_cues.Count > 0)
		{
			CEbml.Master(_to, CEbml.Cues, c =>
			{
				foreach ((long time, long position) in _cues)
				{
					CEbml.Master(c, CEbml.CuePoint, p =>
					{
						CEbml.UInt(p, CEbml.CueTime, (ulong)time);
						CEbml.Master(p, CEbml.CueTrackPositions, t =>
						{
							CEbml.UInt(t, CEbml.CueTrack, 1);
							CEbml.UInt(t, CEbml.CueClusterPosition, (ulong)position);
						});
					});
				}
			});
		}
		long end = _to.Position;

		_to.Position = _segmentSize;
		CEbml.Size(_to, (ulong)(end - _segmentData), 8);

		_to.Position = _durationRoom;
		CEbml.Float(_to, CEbml.Duration, Duration);

		using (var seeks = new MemoryStream())
		{
			void Seek(uint id, long at) => CEbml.Master(seeks, CEbml.Seek, s =>
			{
				using var name = new MemoryStream();
				CEbml.Id(name, id);
				CEbml.Binary(s, CEbml.SeekId, name.ToArray());
				CEbml.UInt(s, CEbml.SeekPosition, (ulong)(at - _segmentData));
			});
			Seek(CEbml.Info, _info);
			Seek(CEbml.Tracks, _tracks);
			if (_cues.Count > 0)
			{
				Seek(CEbml.Cues, cues);
			}
			_to.Position = _seekRoom;
			// Its size in one byte, or two where one would leave a single byte, too few for the Void after it.
			int sizeBytes = SeekRoom - (4 + 1 + (int)seeks.Length) == 1 ? 2 : 1;
			CEbml.Id(_to, CEbml.SeekHead);
			CEbml.Size(_to, (ulong)seeks.Length, sizeBytes);
			seeks.Position = 0;
			seeks.CopyTo(_to);
			int left = SeekRoom - (int)(_to.Position - _seekRoom);
			if (left > 0)
			{
				CEbml.Void(_to, left);
			}
		}
		_to.Position = end;
		_to.Flush();
	}
}
