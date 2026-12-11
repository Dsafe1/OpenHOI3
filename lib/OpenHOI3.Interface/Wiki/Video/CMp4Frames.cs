using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The frames of an MP4's first video track as its index lists them (ISO/IEC 14496-12): each frame's bytes from the
/// sample size box (<c>stsz</c>) and which are key frames from the sync sample box (<c>stss</c>) - every frame where there is
/// none. What a sample of the film weighs, frame by frame (<see cref="CWikiVideoSampling"/>); nothing is decoded.
/// </summary>
public sealed class CMp4Frames
{
	/// <summary>Each frame's bytes, in order.</summary>
	public IReadOnlyList<int> Sizes { get; }

	/// <summary>Whether each frame is a key frame.</summary>
	public IReadOnlyList<bool> Keys { get; }

	/// <summary>The whole file's bytes.</summary>
	public long FileBytes { get; }

	public int Count => Sizes.Count;

	public CMp4Frames(IReadOnlyList<int> sizes, IReadOnlyList<bool> keys, long fileBytes)
	{
		if (sizes.Count != keys.Count)
		{
			throw new ArgumentException("a size and a kind for each frame");
		}
		Sizes = sizes;
		Keys = keys;
		FileBytes = fileBytes;
	}

	/// <summary>The boxes that hold others on the way down to a track's sample table.</summary>
	private static readonly HashSet<string> Containers = new() { "moov", "trak", "mdia", "minf", "stbl" };

	/// <summary>An MP4's frames, from its bytes; null where it holds no sample sizes - no MP4, or one cut short.</summary>
	public static CMp4Frames? Read(ReadOnlySpan<byte> file)
	{
		int[]? sizes = null;
		int[]? sync = null;
		Walk(file, ref sizes, ref sync);
		if (sizes is null)
		{
			return null;
		}
		var keys = new bool[sizes.Length];
		if (sync is null)
		{
			Array.Fill(keys, true);
		}
		else
		{
			foreach (int number in sync)
			{
				if (number >= 1 && number <= keys.Length)
				{
					keys[number - 1] = true;
				}
			}
		}
		return new CMp4Frames(sizes, keys, file.Length);
	}

	/// <summary>The boxes at one level, down through the containers to the first track's <c>stsz</c> and <c>stss</c>.</summary>
	private static void Walk(ReadOnlySpan<byte> data, ref int[]? sizes, ref int[]? sync)
	{
		int at = 0;
		while (at + 8 <= data.Length)
		{
			long size = BinaryPrimitives.ReadUInt32BigEndian(data[at..]);
			string type = System.Text.Encoding.ASCII.GetString(data.Slice(at + 4, 4));
			int header = 8;
			if (size == 1)
			{
				if (at + 16 > data.Length)
				{
					return;
				}
				size = (long)BinaryPrimitives.ReadUInt64BigEndian(data[(at + 8)..]);
				header = 16;
			}
			else if (size == 0)
			{
				size = data.Length - at;
			}
			if (size < header || at + size > data.Length)
			{
				return;
			}
			ReadOnlySpan<byte> body = data.Slice(at + header, (int)size - header);
			if (Containers.Contains(type))
			{
				// The first track's table read whole - its sync box before or after its sizes, both inside it - and no other's.
				Walk(body, ref sizes, ref sync);
				if (sizes is not null)
				{
					return;
				}
			}
			else if (type == "stsz" && body.Length >= 12)
			{
				int fixedSize = (int)BinaryPrimitives.ReadUInt32BigEndian(body[4..]);
				int count = (int)BinaryPrimitives.ReadUInt32BigEndian(body[8..]);
				if (count < 0 || (fixedSize == 0 && 12 + 4L * count > body.Length))
				{
					return;
				}
				var read = new int[count];
				for (int i = 0; i < count; i++)
				{
					read[i] = fixedSize != 0 ? fixedSize : (int)BinaryPrimitives.ReadUInt32BigEndian(body[(12 + 4 * i)..]);
				}
				sizes = read;
			}
			else if (type == "stss" && body.Length >= 8)
			{
				int count = (int)BinaryPrimitives.ReadUInt32BigEndian(body[4..]);
				if (count < 0 || 8 + 4L * count > body.Length)
				{
					return;
				}
				var read = new int[count];
				for (int i = 0; i < count; i++)
				{
					read[i] = (int)BinaryPrimitives.ReadUInt32BigEndian(body[(8 + 4 * i)..]);
				}
				sync = read;
			}
			at += (int)size;
		}
	}
}
