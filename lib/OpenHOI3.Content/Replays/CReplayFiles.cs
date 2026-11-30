using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using OpenHOI3.Sim.Multiplayer;

namespace OpenHOI3.Content.Replays;

/// <summary>
/// The list of the files a recording was made with - the play checksum's own list, a line a file under the format, the
/// engine and the rules, the checksum last (<c>docs/mechanics/checksum.md</c>, section 8) - as a replay given to
/// somebody else carries it, so that the receiver is told which of his files are not the ones it was recorded with
/// (<c>docs/replay.md</c>, section 17). Kept compressed.
/// </summary>
public static class CReplayFiles
{
	private const string ChecksumHead = "checksum\t";

	/// <summary>The checksum a list ends with, in hexadecimal; empty where it holds none.</summary>
	public static string ChecksumOf(IEnumerable<string> lines)
	{
		string? last = lines.LastOrDefault(line => line.StartsWith(ChecksumHead, StringComparison.Ordinal));
		return last is null ? "" : last[ChecksumHead.Length..];
	}

	/// <summary>A list as the bytes it is kept as.</summary>
	public static byte[] Pack(IEnumerable<string> lines)
	{
		using var bytes = new MemoryStream();
		using (var zipped = new GZipStream(bytes, CompressionLevel.Optimal, leaveOpen: true))
		using (var writer = new StreamWriter(zipped, new UTF8Encoding(false)))
		{
			foreach (string line in lines)
			{
				writer.Write(line);
				writer.Write('\n');
			}
		}
		return bytes.ToArray();
	}

	/// <summary>A list kept in a file, or null where the file is missing or is none.</summary>
	public static IReadOnlyList<string>? Read(string path)
	{
		try
		{
			using var reader = new StreamReader(new GZipStream(File.OpenRead(path), CompressionMode.Decompress), Encoding.UTF8);
			var lines = new List<string>();
			while (reader.ReadLine() is { } line)
			{
				lines.Add(line);
			}
			return lines;
		}
		catch (Exception failed) when (failed is IOException or InvalidDataException or UnauthorizedAccessException)
		{
			return null;
		}
	}

	/// <summary>
	/// The paths of the files that are not as the recording had them: changed, here alone, or the recording's alone -
	/// in that order, each sorted.
	/// </summary>
	public static IReadOnlyList<string> Differing(IEnumerable<string> here, IEnumerable<string> recorded)
	{
		CFileListDifference difference = CFileListDifference.Compare(here, recorded);
		return difference.Changed.Concat(difference.OnlyHere).Concat(difference.OnlyHost).ToList();
	}
}
