using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// The plan's embark and debark (<c>docs/mechanics/moving.md</c>, section 15, step 6): the divisions listed for the sea and
/// their weight, the pair the plan had and whether it was cleared, the targets' votes where a debark was chosen - the first
/// walk's - the targets tried and given up for want of an embark port, and the pair it came to; 0 for none.
/// </summary>
public sealed record CJournalSealiftPlan(long Hour, int Headquarters, int Listed, long Weight, int WasEmbark, int WasDebark, bool Cleared,
	IReadOnlyList<CJournalKey> Votes, IReadOnlyList<int> Tried, int Embark, int Debark) : CJournalEntry(Hour, Headquarters);
