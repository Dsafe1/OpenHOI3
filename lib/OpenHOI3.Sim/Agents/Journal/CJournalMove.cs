namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// A move the AI posted for a unit, or its standing down (<c>docs/mechanics/moving.md</c>, section 10): from where to
/// where, and which part of the AI asked - its class and function, as <c>CLandAttack.Attack</c> - with what a stand-down
/// gave as its reason.
/// </summary>
public sealed record CJournalMove(long Hour, int Headquarters, int Unit, int From, int To, EJournalMoveKind Kind, string By,
	string Note) : CJournalEntry(Hour, Headquarters);
