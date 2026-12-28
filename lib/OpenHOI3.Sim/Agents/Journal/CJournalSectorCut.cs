using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// A command's sector cut among the commands under it (<c>docs/mechanics/sectors.md</c>, sections 3 and 4): the misfit that
/// caused it, in thousandths - -1 where it had never been cut, or a part of it had no position - and what each got.
/// </summary>
public sealed record CJournalSectorCut(long Hour, int Headquarters, int Command, long Misfit, IReadOnlyList<CJournalSectorShare> Shares)
	: CJournalEntry(Hour, Headquarters);
