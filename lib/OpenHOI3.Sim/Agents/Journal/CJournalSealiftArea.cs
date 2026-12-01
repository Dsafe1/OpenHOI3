namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// One of the theatre's areas as the sealift's fill looked at it, in its order (<c>docs/mechanics/moving.md</c>, section 15,
/// step 4): the area by its first province, whether an enemy holds it, its need and have, the stranded it may take, what it
/// wanted, the next area's shortage, and the target picked for it - a landing in an enemy's area, else the port nearest the
/// objectives - 0 where it wanted nothing or none was found.
/// </summary>
public sealed record CJournalSealiftArea(long Hour, int Headquarters, int Area, bool Enemy, long Need, long Have, long Extra, long Want,
	long Next, int Target) : CJournalEntry(Hour, Headquarters);
