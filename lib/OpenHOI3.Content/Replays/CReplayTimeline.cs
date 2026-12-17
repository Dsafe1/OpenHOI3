using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Content.Replays;

/// <summary>
/// When each place of a playback's chain stands in the game, and which of the player's saves name it
/// (<c>docs/replay.md</c>, section 18): what the replay bar's list of saves and its tooltips say. A place's hour is its
/// recording's start and the hours ticked before its mark - one tick an hour - and a recording's start is the place
/// its parent was saved at, the first's the date its start save names. Read once, beside the playback.
/// </summary>
public sealed class CReplayTimeline
{
	/// <summary>The game's hours at each place, by its number; -1 where a recording could not be read.</summary>
	public IReadOnlyList<long> Hours { get; }

	/// <summary>The files in the folder of saves that name each place, by its number, newest name first; often none.</summary>
	public IReadOnlyList<IReadOnlyList<string>> Saves { get; }

	private CReplayTimeline(IReadOnlyList<long> hours, IReadOnlyList<IReadOnlyList<string>> saves)
	{
		Hours = hours;
		Saves = saves;
	}

	/// <param name="startSave">The save the first recording begins from, whose date is the chain's first hour.</param>
	public static CReplayTimeline Read(IReadOnlyList<CReplaySegment> chain, CReplayPlaces places, byte[] startSave,
		string saveFolder)
	{
		// Each recording's marks, with the hours ticked before each, and the hour each recording begins at.
		var markHours = new List<Dictionary<int, long>>();
		var startHours = new List<long>();
		long start = HoursOfSave(startSave);
		foreach (CReplaySegment segment in chain)
		{
			startHours.Add(start);
			var hours = new Dictionary<int, long>();
			long next = -1;
			if (start >= 0 && TicksBefore(segment.Path, segment.Until) is { } ticked)
			{
				foreach ((int mark, long ticks) in ticked.Marks)
				{
					hours[mark] = start + ticks;
				}
				next = ticked.Until < 0 ? -1 : start + ticked.Until;
			}
			markHours.Add(hours);
			start = next;
		}
		var placeHours = new long[places.Count];
		for (int index = 0; index < places.Count; index++)
		{
			(int recording, int mark) = places[index];
			placeHours[index] = mark == 0 ? startHours[recording] : Lookup(markHours[recording], mark);
		}
		return new CReplayTimeline(placeHours, SavesByPlace(chain, places, saveFolder));
	}

	private static long Lookup(Dictionary<int, long> hours, int mark) => hours.TryGetValue(mark, out long found) ? found : -1;

	/// <summary>The hours of the date a save's top names - <c>date="1936.1.12.0"</c>, the hour last - or -1.</summary>
	public static long HoursOfSave(byte[] save)
	{
		string head = Encoding.Latin1.GetString(save, 0, Math.Min(save.Length, 4096));
		const string key = "date=\"";
		int at = head.IndexOf(key, StringComparison.Ordinal);
		int end = at < 0 ? -1 : head.IndexOf('"', at + key.Length);
		if (end < 0)
		{
			return -1;
		}
		string[] parts = head[(at + key.Length)..end].Split('.');
		if (parts.Length < 3 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int year)
			|| !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int month)
			|| !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int day))
		{
			return -1;
		}
		int hour = parts.Length > 3 && int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out int h) ? h : 0;
		return (long)new Sim.CDate(year, month, day).DayNumber * Sim.CGameState.HoursPerDay + hour;
	}

	/// <summary>
	/// A recording's marks as far as a place in it, each with the hours' ticks before it, and the ticks before the place
	/// itself - a mark, or so many entries, an entry a line - or -1 where the recording ends before it; null where the
	/// file cannot be read.
	/// </summary>
	private static (Dictionary<int, long> Marks, long Until)? TicksBefore(string path, CReplayLink until)
	{
		try
		{
			using var reader = new StreamReader(new GZipStream(
				new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), CompressionMode.Decompress), Encoding.UTF8);
			// The format's line and the header's.
			reader.ReadLine();
			reader.ReadLine();
			var marks = new Dictionary<int, long>();
			long ticks = 0;
			for (int entries = 0; ; entries++)
			{
				if (until.ByEntries && entries == until.Entries || !until.ByEntries && marks.ContainsKey(until.Mark))
				{
					return (marks, ticks);
				}
				if (reader.ReadLine() is not { } line)
				{
					return (marks, -1);
				}
				if (line.StartsWith("{\"k\":\"t\"", StringComparison.Ordinal))
				{
					ticks++;
				}
				else if (line.StartsWith("{\"k\":\"v\"", StringComparison.Ordinal))
				{
					using JsonDocument document = JsonDocument.Parse(line);
					marks[document.RootElement.GetProperty("m").GetInt32()] = ticks;
				}
			}
		}
		catch (Exception failed) when (failed is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
		{
			return null;
		}
	}

	/// <summary>
	/// The saves in the folder that name a place of the chain, newest first: by a save's mark, or - the start of a
	/// recording begun from a save written in a playback - by the same count of entries.
	/// </summary>
	private static IReadOnlyList<IReadOnlyList<string>> SavesByPlace(IReadOnlyList<CReplaySegment> chain, CReplayPlaces places,
		string saveFolder)
	{
		var named = new List<string>[places.Count];
		for (int i = 0; i < named.Length; i++)
		{
			named[i] = new List<string>();
		}
		var recordings = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int i = 0; i < chain.Count; i++)
		{
			if (chain[i].Header.Segment is { } name)
			{
				recordings[name] = i;
			}
		}
		if (!Directory.Exists(saveFolder))
		{
			return named;
		}
		foreach (string path in Directory.EnumerateFiles(saveFolder).OrderByDescending(File.GetLastWriteTimeUtc))
		{
			if (!Path.GetFileName(path).EndsWith("hoi3", StringComparison.Ordinal)
				|| CReplayClearing.PlaceOf(path) is not { } link
				|| !recordings.TryGetValue(link.Segment, out int recording) || link.Mark > chain[recording].UntilMark)
			{
				continue;
			}
			// The place a recording but the last is played to is the next one's start.
			bool nextStart = recording < chain.Count - 1 && link == chain[recording].Until;
			if (link.ByEntries && !nextStart)
			{
				continue;
			}
			(int Recording, int Mark) place = nextStart ? (recording + 1, 0) : (recording, link.Mark);
			int index = places.IndexOf(place.Recording, place.Mark);
			if (places[index] == place)
			{
				named[index].Add(Path.GetFileNameWithoutExtension(path));
			}
		}
		return named;
	}
}
