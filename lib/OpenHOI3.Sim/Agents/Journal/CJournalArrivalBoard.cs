namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// A division with a sealift target boarded on arriving at the plan's embark port, in the hour it arrived
/// (<c>docs/mechanics/moving.md</c>, section 15, on arrival): the unit, the transport and the port.
/// </summary>
public sealed record CJournalArrivalBoard(long Hour, int Headquarters, int Unit, int Fleet, int Province) : CJournalEntry(Hour, Headquarters);
