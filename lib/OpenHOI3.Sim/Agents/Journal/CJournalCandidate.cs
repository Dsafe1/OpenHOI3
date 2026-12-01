namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// One of the country's land units beside an attack target and what became of it (<c>docs/mechanics/moving.md</c>, section
/// 11.2): its cost where it was a candidate - the lowest taken first - the odds once it had been tried, and its strength and
/// organisation shares where the worn test asked them; all in thousandths, 0 where nothing was worked out.
/// </summary>
public sealed record CJournalCandidate(long Hour, int Headquarters, int Target, int Unit, int From, long Cost,
	EJournalCandidate Outcome, long Odds, long Strength, long Organisation) : CJournalEntry(Hour, Headquarters);
