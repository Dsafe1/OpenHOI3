namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// The reserve as the commitment worked it out (<c>docs/mechanics/moving.md</c>, section 2): the divisions committed by the
/// test, the provinces of the area of operations, the surplus - -2 with the frontier not at war or too few divisions - and
/// those held back by the test, before the recall and the detach.
/// </summary>
public sealed record CJournalReserve(long Hour, int Headquarters, int Committed, int Area, int Surplus, int HeldBack, long Factor)
	: CJournalEntry(Hour, Headquarters);
