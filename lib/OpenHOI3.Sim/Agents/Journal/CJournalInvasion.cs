namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// A step of an invasion's hour that decided something (<c>docs/mechanics/moving.md</c>, section 16): the objective and the
/// embarkation port as they stood, the step, the fleet and the province it concerns - 0 where none - the force's land units
/// and fleets, and where the lone fleet loads: the weight aboard, its room, and the weight still walking to it.
/// Headquarters 0: an invasion is the country's, not an agent's.
/// </summary>
public sealed record CJournalInvasion(long Hour, int Headquarters, int Objective, int Port, EJournalInvasion Step, int Fleet, int Province,
	int Force, int Fleets, long Aboard, long Capacity, long Walking) : CJournalEntry(Hour, Headquarters);
