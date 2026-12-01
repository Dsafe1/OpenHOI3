namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// What the commitment made of one division (<c>docs/mechanics/moving.md</c>, section 2): its strength and organisation
/// shares and the strength bar - the factor - in thousandths where the test asked them, and the recall's or the detach's
/// score where one picked it; 0 where nothing was worked out.
/// </summary>
public sealed record CJournalCommitment(long Hour, int Headquarters, int Unit, EJournalCommit Kind, long Strength, long Organisation,
	long Factor, float Score) : CJournalEntry(Hour, Headquarters);
