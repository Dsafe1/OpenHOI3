namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// A division's sealift target set or cleared (<c>docs/mechanics/moving.md</c>, section 15): where it stood, the target it
/// had and the one it was given - 0 for none - and why: <c>outside the theatre</c>, <c>surplus</c>, <c>may not be shipped</c>,
/// <c>fill</c>, a headquarters given its children's port.
/// </summary>
public sealed record CJournalSealiftTarget(long Hour, int Headquarters, int Unit, int From, int Was, int Target, string Why)
	: CJournalEntry(Hour, Headquarters);
