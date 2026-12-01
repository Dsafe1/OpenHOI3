using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// A position still short pulling a division (<c>docs/mechanics/moving.md</c>, section 7.3): the position, what it wants and
/// has counted, its fill, the divisions keyed - the lowest first taken where it can reach and may leave - the one pulled, 0
/// for none, and the reserves sent in its place where none was.
/// </summary>
public sealed record CJournalPull(long Hour, int Headquarters, int Position, int Want, int Counted, float Fill,
	IReadOnlyList<CJournalKey> Keyed, int Pulled, IReadOnlyList<int> Reserves) : CJournalEntry(Hour, Headquarters);
