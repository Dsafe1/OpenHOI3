using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// What the line made of one committed division (<c>docs/mechanics/moving.md</c>, section 7.3): where it stood and was
/// bound, the decision, where it was sent - 0 for nowhere - and the positions' keys it was weighed by, in their order.
/// </summary>
public sealed record CJournalLine(long Hour, int Headquarters, int Unit, int From, int Bound, EJournalLine Decision, int To,
	IReadOnlyList<CJournalKey> Keys) : CJournalEntry(Hour, Headquarters);
