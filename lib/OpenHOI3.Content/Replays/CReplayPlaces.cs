using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Content.Replays;

/// <summary>
/// The places a playback of a chain of recordings can be moved to (<c>docs/replay.md</c>, section 18): the start, then
/// every save of every recording in the order they were made - the menu's and the autosaves, each a mark. A recording's
/// last mark is where the next was begun from, so it is not a place of its own but the next recording's start, mark
/// nought; the last recording's last mark is the save being watched, and the last place. A recording begun from a save
/// written in a playback (section 13) names no mark but the entries played: its start is a place after every mark
/// passed before it.
/// </summary>
public sealed class CReplayPlaces
{
	private readonly List<(int Recording, int Mark)> _places = new();

	/// <param name="untils">Where each recording is played back to, first to last.</param>
	public CReplayPlaces(IReadOnlyList<CReplayLink> untils)
	{
		_places.Add((0, 0));
		for (int recording = 0; recording < untils.Count; recording++)
		{
			CReplayLink until = untils[recording];
			bool last = recording == untils.Count - 1;
			int marks = last || until.ByEntries ? until.Mark : until.Mark - 1;
			for (int mark = 1; mark <= marks; mark++)
			{
				_places.Add((recording, mark));
			}
			if (!last)
			{
				_places.Add((recording + 1, 0));
			}
		}
	}

	/// <summary>How many places there are, the start among them.</summary>
	public int Count => _places.Count;

	/// <summary>The place of that number: its recording and the mark in it, nought for the recording's start.</summary>
	public (int Recording, int Mark) this[int index] => _places[index];

	/// <summary>
	/// The number of the last place a playback has come to that stands in <paramref name="recording"/> past
	/// <paramref name="lastMark"/> saves of it - where it is or the last it passed.
	/// </summary>
	public int IndexOf(int recording, int lastMark)
	{
		int found = 0;
		for (int i = 0; i < _places.Count; i++)
		{
			(int r, int m) = _places[i];
			if (r < recording || r == recording && m <= lastMark)
			{
				found = i;
			}
		}
		return found;
	}

	/// <summary>The place after <paramref name="at"/>, or null at the last.</summary>
	public int? Next(int at) => at + 1 < _places.Count ? at + 1 : null;

	/// <summary>
	/// The place to go back to from <paramref name="at"/>: that place itself where the playback has played on past it,
	/// the one before where it stands there; null at the start.
	/// </summary>
	public int? Previous(int at, bool standing)
	{
		if (!standing)
		{
			return at;
		}
		return at > 0 ? at - 1 : null;
	}

	/// <summary>
	/// The recording to load to reach <paramref name="to"/> from <paramref name="at"/>, the playback being in
	/// <paramref name="recording"/> - back, or on past a load the player made; null where it is run to from where the
	/// playback stands: ahead, with no start kept on the way. Null too for a place behind that no start leads to.
	/// </summary>
	public int? LoadFor(int to, int at, int recording, Func<int, bool> hasStart)
	{
		int? start = StartFor(to, hasStart);
		return to > at && start <= recording ? null : start;
	}

	/// <summary>
	/// The recording to load to reach a place: its own where it has a start, else the nearest before it that has one -
	/// the first always has; null where none has.
	/// </summary>
	public int? StartFor(int index, Func<int, bool> hasStart)
	{
		for (int recording = _places[index].Recording; recording >= 0; recording--)
		{
			if (hasStart(recording))
			{
				return recording;
			}
		}
		return null;
	}
}
