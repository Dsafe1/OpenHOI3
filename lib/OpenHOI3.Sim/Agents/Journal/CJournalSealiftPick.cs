using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// The sealift's pick of a division for an area (<c>docs/mechanics/moving.md</c>, section 15, step 4): the area by its first
/// province, every candidate scored - surplus where it stands, stranded, fitness or garrison rating, its commander's and
/// siblings' anchors - and the one taken, the strictly highest above nought, 0 for none.
/// </summary>
public sealed record CJournalSealiftPick(long Hour, int Headquarters, int Area, IReadOnlyList<CJournalKey> Scores, int Picked)
	: CJournalEntry(Hour, Headquarters);
