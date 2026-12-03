namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// Who answered an event, as the playthrough record tells it (<c>event_answer</c>'s <c>by</c>; <c>docs/mechanics/playthrough.md</c>,
/// section 3): told from the game as the answer runs (<see cref="Commands.CSelectEventOptionCommand"/>).
/// </summary>
public enum EEventAnswerer
{
	/// <summary>Not known: an answer recorded before the record kept who gave it (4 December 2026).</summary>
	Unknown,

	/// <summary>The AI: for a country nobody plays, a headless game's stand-in, or one whose windows are not shown.</summary>
	Ai,

	/// <summary>A person, by the event's window.</summary>
	Person,

	/// <summary>Nobody: a person's event left unanswered past its time, which answers itself with its first option.</summary>
	TimeRanOut,
}
