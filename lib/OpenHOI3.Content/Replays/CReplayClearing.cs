using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Content.Replays;

/// <summary>
/// The recordings beside a folder of saves that no save leads to any more - an autosave written over, a game left
/// without saving, a save deleted - and their clearing, which the client does at the main menu, where nothing of its
/// own is recording (<c>docs/replay.md</c>, section 10.1). A recording is kept where any save in the folder leads to
/// it: the save's own and every one above it, as far as they can be followed, a broken chain's too. And kept, whatever
/// leads to it, where one of its files was written lately or cannot be deleted - a recording another run of the
/// program is writing, which holds its file open, or one begun a moment ago.
/// </summary>
public static class CReplayClearing
{
	/// <summary>How much of a save is read for its place: its top, where the key stands after the rules and the engine.</summary>
	public const int HeadBytes = 1 << 20;

	/// <summary>How long a recording written to is kept whatever leads to it.</summary>
	public static readonly TimeSpan Lately = TimeSpan.FromMinutes(10);

	/// <summary>The names of the recordings the saves in <paramref name="saveFolder"/> lead to.</summary>
	public static HashSet<string> Reached(string saveFolder)
	{
		string store = CReplayStore.Folder(saveFolder);
		var reached = new HashSet<string>(StringComparer.Ordinal);
		if (!Directory.Exists(saveFolder))
		{
			return reached;
		}
		foreach (string save in Directory.EnumerateFiles(saveFolder))
		{
			if (!Path.GetFileName(save).EndsWith("hoi3", StringComparison.Ordinal))
			{
				continue;
			}
			// Each recording up the parents, as far as they go: one missing or unreadable ends the walk, and a ring.
			for (CReplayLink? link = PlaceOf(save); link is not null && reached.Add(link.Segment);)
			{
				try
				{
					link = CReplayFile.ReadHeader(CReplayStore.PathOf(store, link.Segment)).Parent;
				}
				catch (Exception failed) when (failed is IOException or InvalidDataException or UnauthorizedAccessException
					or System.Text.Json.JsonException or KeyNotFoundException)
				{
					link = null;
				}
			}
		}
		return reached;
	}

	/// <summary>
	/// The place a save names, read from its top: the whole file only where the top does not settle it - a save whose
	/// engine line is not whole in the first <see cref="HeadBytes"/>, which an enhanced save's is.
	/// </summary>
	public static CReplayLink? PlaceOf(string savePath)
	{
		try
		{
			using var stream = new FileStream(savePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			var head = new byte[(int)Math.Min(stream.Length, HeadBytes)];
			stream.ReadExactly(head);
			string text = Encoding.Latin1.GetString(head);
			if (head.Length == stream.Length || Settled(text))
			{
				return CReplayStore.LinkOf(text);
			}
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
		{
			return null;
		}
		return CReplayStore.LinkOf(File.ReadAllText(savePath, Encoding.Latin1));
	}

	/// <summary>Whether a save's top holds its engine's line whole and some of the line after it, where the place would stand.</summary>
	private static bool Settled(string head)
	{
		int engine = head.IndexOf(Saves.CSaveTop.EngineKey + "=", StringComparison.Ordinal);
		int end = engine < 0 ? -1 : head.IndexOf('\n', engine);
		return end >= 0 && head.Length - end > Saves.CSaveTop.ReplayKey.Length + 4;
	}

	/// <summary>The bytes the recordings, their starts and their lists of files beside <paramref name="saveFolder"/> hold.</summary>
	public static long Held(string saveFolder)
	{
		string store = CReplayStore.Folder(saveFolder);
		if (!Directory.Exists(store))
		{
			return 0;
		}
		long bytes = 0;
		foreach (string path in Directory.EnumerateFiles(store))
		{
			if (IsRecordingFile(path))
			{
				try
				{
					bytes += new FileInfo(path).Length;
				}
				catch (IOException)
				{
				}
			}
		}
		return bytes;
	}

	/// <summary>
	/// The recordings <see cref="Clear"/> would delete, by name, in the order of their names: each with its files there
	/// and the bytes they hold. Deletes nothing.
	/// </summary>
	public static List<(string Name, string[] Files, long Bytes)> Unused(string saveFolder, DateTime nowUtc)
	{
		var unused = new List<(string, string[], long)>();
		string store = CReplayStore.Folder(saveFolder);
		if (!Directory.Exists(store))
		{
			return unused;
		}
		HashSet<string> reached = Reached(saveFolder);
		var names = Directory.EnumerateFiles(store).Where(IsRecordingFile)
			.Select(path => Path.GetFileNameWithoutExtension(path)).Distinct(StringComparer.Ordinal)
			.Where(name => !reached.Contains(name)).OrderBy(name => name, StringComparer.Ordinal);
		foreach (string name in names)
		{
			string[] there = new[]
				{
					CReplayStore.PathOf(store, name), CReplayStore.StartPathOf(store, name), CReplayStore.FilesPathOf(store, name),
				}.Where(File.Exists).ToArray();
			if (there.Any(path => File.GetLastWriteTimeUtc(path) > nowUtc - Lately))
			{
				continue;
			}
			unused.Add((name, there, there.Sum(path => new FileInfo(path).Length)));
		}
		return unused;
	}

	/// <summary>
	/// Deletes every recording, with its start, that no save in <paramref name="saveFolder"/> leads to and that was not
	/// written within <see cref="Lately"/> of <paramref name="nowUtc"/>. A recording whose file cannot be deleted - being
	/// written - keeps its start too.
	/// </summary>
	public static CReplayCleared Clear(string saveFolder, DateTime nowUtc, Action<string>? warn = null)
	{
		int recordings = 0;
		long bytes = 0;
		foreach ((string name, string[] there, long held) in Unused(saveFolder, nowUtc))
		{
			var locks = new List<FileStream>();
			try
			{
				// Off Windows a file open for writing is deleted all the same; but .NET locks a file it opens there
				// (flock), so a lock of our own on each fails where the game is writing one, as the delete fails on Windows.
				if (!OperatingSystem.IsWindows())
				{
					foreach (string path in there)
					{
						locks.Add(new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None));
					}
				}
				// The recording first: where it is open for writing it stays, and so does its start.
				foreach (string path in there)
				{
					File.Delete(path);
				}
			}
			catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
			{
				warn?.Invoke($"the recording {name} is kept: {failed.Message}");
				continue;
			}
			finally
			{
				locks.ForEach(stream => stream.Dispose());
			}
			recordings++;
			bytes += held;
		}
		return new CReplayCleared(recordings, bytes);
	}

	private static bool IsRecordingFile(string path)
	{
		string extension = Path.GetExtension(path);
		return extension == CReplayStore.Extension || extension == CReplayStore.StartExtension
			|| extension == CReplayStore.FilesExtension;
	}
}
