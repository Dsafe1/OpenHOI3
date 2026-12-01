namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// A step of the paradrop planner (<c>docs/mechanics/moving.md</c>, section 9.1): the army - 0 for a target, or a transport
/// ordered with nobody new aboard - the transport, 0 where none, the province - the target, or where the army stages or
/// the transport goes - and the base.
/// </summary>
public sealed record CJournalParadrop(long Hour, int Headquarters, EJournalParadrop Kind, int Unit, int Plane, int Province, int Base)
	: CJournalEntry(Hour, Headquarters);
