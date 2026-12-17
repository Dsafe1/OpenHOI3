using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the replay bar shows of moving through a playback (<c>docs/replay.md</c>, section 18): the place the previous
/// and the next save would go to - null where there is none - the place it stands at or last passed, how many saves
/// there are, when each place stands in the game and which saves name it, once that is read (null before), and
/// whether a place is loaded at once: one the player loaded the game at, its start kept.
/// </summary>
public sealed record CReplaySeekView(int? Previous, int? Next, int At, int Count, IReadOnlyList<long>? Hours,
	IReadOnlyList<IReadOnlyList<string>>? Saves, Func<int, bool> AtOnce);
