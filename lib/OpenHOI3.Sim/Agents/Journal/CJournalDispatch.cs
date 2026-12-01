namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// The land block's dispatcher (<c>docs/mechanics/moving.md</c>, section 7.1): the divisions committed at first and held
/// back, the allied-soil budget, the line and garrisons the split gave, and which of the three ran - the line, the
/// garrisons only where the line moved nothing, the reserve only where neither did - and whether each moved anyone.
/// </summary>
public sealed record CJournalDispatch(long Hour, int Headquarters, int Committed, int HeldBack, int Budget, int Line, int Garrisons,
	bool LineRan, bool LineMoved, bool GarrisonsRan, bool GarrisonsMoved, bool ReserveRan, bool ReserveMoved)
	: CJournalEntry(Hour, Headquarters);
