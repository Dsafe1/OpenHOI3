namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// What the march check did to a unit on its way (<c>docs/mechanics/moving.md</c>, section 9): where the AI had it going, what
/// was done, and the province that decided it - its next step, or the enemy province its way crosses; 0 for a redeployment.
/// </summary>
public sealed record CJournalMarch(long Hour, int Headquarters, int Unit, int Destination, EJournalMarch Kind, int Through)
	: CJournalEntry(Hour, Headquarters);
