using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// The boarding at embark (<c>docs/mechanics/moving.md</c>, section 15, step 6): the troops bound for debark in embark's area
/// and their weight, the room of the transports idle there, those boarded, those marched to embark, the transports sent there
/// until the room sufficed, and whether the transports lying there were merged.
/// </summary>
public sealed record CJournalSealiftBoard(long Hour, int Headquarters, int Embark, int Debark, long Troops, long Capacity,
	IReadOnlyList<int> Boarded, IReadOnlyList<int> Marching, IReadOnlyList<int> TransportsSent, bool Merged) : CJournalEntry(Hour, Headquarters);
