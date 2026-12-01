using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// An enemy front province the attack weighed (<c>docs/mechanics/moving.md</c>, section 11.1): its weight in thousandths
/// and the parts it was added up from, its rank among the targets - 1 the best, attacked first - and the plan's stance;
/// or, where it was dropped, why, with rank 0.
/// </summary>
public sealed record CJournalTarget(long Hour, int Headquarters, int Province, long Weight, int Rank, int Stance,
	IReadOnlyList<CJournalPart> Parts, EJournalDrop Dropped) : CJournalEntry(Hour, Headquarters);
