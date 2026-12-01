using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// A land battle the fallback looked at (<c>docs/mechanics/moving.md</c>, section 8): where, its age in hours against the age
/// asked, the attacker's share in thousandths against 700, the outcome, the ways back best first - whether the walk ends
/// at the first way inside the area of operations - and each defender sent with the way it was sent to.
/// </summary>
public sealed record CJournalFallBack(long Hour, int Headquarters, int Province, int Age, int AgeAsked, long AttackerShare,
	EJournalFallBack Outcome, IReadOnlyList<int> Ways, bool Ending, IReadOnlyList<CJournalSend> Sent) : CJournalEntry(Hour, Headquarters);
