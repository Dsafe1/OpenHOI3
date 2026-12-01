namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What the split made of one division as a garrison (<c>docs/mechanics/moving.md</c>, section 7.2).</summary>
public sealed record CJournalGarrison(long Hour, int Headquarters, int Unit, EJournalGarrison Kind) : CJournalEntry(Hour, Headquarters);
