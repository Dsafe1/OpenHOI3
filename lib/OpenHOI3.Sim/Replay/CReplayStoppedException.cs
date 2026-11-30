using System;

namespace OpenHOI3.Sim.Replay;

/// <summary>
/// A playback has come to the save it was asked to stop at (<see cref="CReplay.StopAtMark"/>): it stands where the game
/// was saved, the hour asked for next not begun. Unlike <see cref="CReplayEndedException"/> the recording goes on, and so
/// may the game. See <c>docs/replay.md</c>, section 18.
/// </summary>
public sealed class CReplayStoppedException : InvalidOperationException
{
	public CReplayStoppedException(string message)
		: base(message)
	{
	}
}
