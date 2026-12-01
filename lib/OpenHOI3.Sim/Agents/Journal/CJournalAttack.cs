using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// The attack on one target, decided (<c>docs/mechanics/moving.md</c>, section 11.2): the stance it was weighed at and the
/// plan's, whether it may be attacked and whether its friendly neighbours lie in more than one block of land, the
/// defenders, the odds before the candidates and after, the two bars, what it came to, and the units sent in, those
/// ordered to support and those stood down. Odds and bars in thousandths.
/// </summary>
public sealed record CJournalAttack(long Hour, int Headquarters, int Target, int Stance, int PlanStance, bool MayAttack,
	bool Shared, int Defenders, long OddsBefore, long Odds, long AttackBar, long CancelBar, EJournalAttackOutcome Outcome,
	IReadOnlyList<int> Sent, IReadOnlyList<int> Supporting, IReadOnlyList<int> StoodDown) : CJournalEntry(Hour, Headquarters);
