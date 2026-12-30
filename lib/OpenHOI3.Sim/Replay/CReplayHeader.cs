using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Replay;

/// <summary>
/// What a game has to be made with for a recording to fit it: the countries played by a person, which change what the game
/// does, and the game's seed. See <c>docs/replay.md</c>, section 8. And for a recording of a game kept beside its saves
/// (section 10): its own name, the save it was begun from - none for a new game's - and what made the game, the engine
/// and files a playback has to be run with; and the lobby's choices the game was entered with, as the numbers they
/// travel between machines as, which a playback gives the save it loads as the player's Play gave them. And whether
/// it is a host's recording of a game between machines (section 14): its game is the save every machine was sent,
/// loaded with all the countries played - the host's first. And the play checksum of the machine that recorded it, in
/// hexadecimal (<c>docs/mechanics/checksum.md</c>, section 8): the files a playback has to be run with, which a playback
/// elsewhere is set beside (section 17) - empty where it was not worked out yet, and in an older recording.
/// And a headless game's stand-ins with the options their events are answered by, by event id
/// (<see cref="CGameState.StandIns"/>, <see cref="CGameState.StandInAnswers"/>), which only a watched game's save holds and a
/// playback has to be given as the game was; null for none, as in every game of a person's. And whether it is a game nobody
/// played and somebody watched (<see cref="CGameState.Observed"/>; <c>docs/mechanics/observer.md</c>).
/// </summary>
public sealed record CReplayHeader(IReadOnlyList<CCountryTag> Played, uint Seed, string? Segment = null,
	CReplayLink? Parent = null, string Made = "", IReadOnlyList<int>? Options = null, bool Net = false,
	string PlayChecksum = "", IReadOnlyList<CCountryTag>? StandIns = null,
	IReadOnlyList<KeyValuePair<int, string>>? StandInAnswers = null, bool Observed = false);
