using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Content.Replays;

/// <summary>
/// The recordings kept beside a game's saves (<c>docs/replay.md</c>, section 10): a folder <c>replays</c> in the
/// folder of saves, a file a recording, named by the recording's own name. A recording runs from a new game or from a
/// loaded save to wherever the game was left; a save names the recording it was written in and its mark there, and a
/// recording begun from a save names that save's place as its parent. So the game that led to any save is a chain of
/// recordings, each played back to the mark the next was begun at.
/// </summary>
public static class CReplayStore
{
	public const string FolderName = "replays";
	public const string Extension = ".replay";

	/// <summary>The folder of recordings beside the saves in <paramref name="saveFolder"/>.</summary>
	public static string Folder(string saveFolder) => Path.Combine(saveFolder, FolderName);

	public static string PathOf(string folder, string segment) => Path.Combine(folder, segment + Extension);

	/// <summary>A name no other recording has.</summary>
	public static string NewName() => Guid.NewGuid().ToString("N");

	/// <summary>A new recording in the folder, which is made where it is missing: its file, and the recording to give the game.</summary>
	public static (CReplayFile File, CReplay Recording) Begin(string folder, CReplayHeader header)
	{
		string segment = header.Segment ?? throw new ArgumentException("A recording kept beside saves has a name.", nameof(header));
		Directory.CreateDirectory(folder);
		CReplayFile file = CReplayFile.Create(PathOf(folder, segment), header);
		return (file, CReplay.Recording(file.Write, segment));
	}

	/// <summary>The file of the game a recording with no parent begins from: a save of it, compressed.</summary>
	public static string StartPathOf(string folder, string segment) => Path.Combine(folder, segment + StartExtension);

	public const string StartExtension = ".start";

	/// <summary>
	/// The list of the files a recording was made with, compressed (<see cref="CReplayFiles"/>): beside the last of the
	/// recordings an imported replay holds, where its export could vouch for it.
	/// </summary>
	public static string FilesPathOf(string folder, string segment) => Path.Combine(folder, segment + FilesExtension);

	public const string FilesExtension = ".files";

	/// <summary>The game a recording with no parent begins from, kept as the save it was written as.</summary>
	public static void WriteStart(string folder, string segment, byte[] save)
	{
		Directory.CreateDirectory(folder);
		using var stream = new System.IO.Compression.GZipStream(File.Create(StartPathOf(folder, segment)),
			System.IO.Compression.CompressionLevel.Optimal);
		stream.Write(save, 0, save.Length);
	}

	/// <summary>That save's bytes, or null where the file is missing or is none.</summary>
	public static byte[]? ReadStart(string folder, string segment)
	{
		try
		{
			using var stream = new System.IO.Compression.GZipStream(File.OpenRead(StartPathOf(folder, segment)),
				System.IO.Compression.CompressionMode.Decompress);
			using var bytes = new MemoryStream();
			stream.CopyTo(bytes);
			return bytes.ToArray();
		}
		catch (Exception failed) when (failed is IOException or InvalidDataException or UnauthorizedAccessException)
		{
			return null;
		}
	}

	/// <summary>
	/// Whether the game that led to a place can be played back, and on what: null where the recordings cannot be
	/// followed back to a start that is there.
	/// </summary>
	public static CReplayProbe? Probe(string folder, CReplayLink to, string made)
	{
		List<CReplaySegment>? chain = Chain(folder, to);
		if (chain is null || !File.Exists(StartPathOf(folder, chain[0].Header.Segment ?? "")))
		{
			return null;
		}
		CReplaySegment? listed = chain.FindLast(segment => File.Exists(FilesPathOf(folder, segment.Header.Segment ?? "")));
		return new CReplayProbe(chain.Count, chain.Find(segment => segment.Header.Made != made)?.Header.Made,
			chain.Select(segment => segment.Header.PlayChecksum).ToList(),
			listed is null ? null : FilesPathOf(folder, listed.Header.Segment ?? ""));
	}

	/// <summary>The place in its recording a save's text names, or null where it names none.</summary>
	public static CReplayLink? LinkOf(string saveText)
	{
		string key = Saves.CSaveTop.ReplayKey + "=\"";
		int at = saveText.IndexOf(key, StringComparison.Ordinal);
		if (at < 0)
		{
			return null;
		}
		int from = at + key.Length;
		int to = saveText.IndexOf('"', from);
		return to < 0 ? null : CReplayLink.Parse(saveText[from..to]);
	}

	/// <summary>
	/// The recordings that lead to a place, the first a new game's: null where one of them is missing, is no recording,
	/// or the chain goes round.
	/// </summary>
	public static List<CReplaySegment>? Chain(string folder, CReplayLink to, Action<string>? warn = null)
	{
		var chain = new List<CReplaySegment>();
		var seen = new HashSet<string>(StringComparer.Ordinal);
		for (CReplayLink? link = to; link is not null;)
		{
			string path = PathOf(folder, link.Segment);
			if (!seen.Add(link.Segment))
			{
				warn?.Invoke($"the recordings lead round in a ring at {link.Segment}");
				return null;
			}
			CReplayHeader header;
			try
			{
				header = CReplayFile.ReadHeader(path);
			}
			catch (Exception failed) when (failed is IOException or InvalidDataException or UnauthorizedAccessException
				or System.Text.Json.JsonException or KeyNotFoundException)
			{
				warn?.Invoke($"the recording {path} cannot be read: {failed.Message}");
				return null;
			}
			chain.Add(new CReplaySegment(path, header, link));
			link = header.Parent;
		}
		chain.Reverse();
		return chain;
	}
}
