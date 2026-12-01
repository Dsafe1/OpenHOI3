namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// What the reserve's placing made of one held-back division (<c>docs/mechanics/moving.md</c>, section 7.5): where it stood
/// and was bound, the outcome, where it was sent - 0 for nowhere - and, where the test asked them, the reserve already in
/// the province it was bound for against that province's room.
/// </summary>
public sealed record CJournalReservePlace(long Hour, int Headquarters, int Unit, int From, int Bound, EJournalReserve Outcome, int To,
	int Have, int Room) : CJournalEntry(Hour, Headquarters);
