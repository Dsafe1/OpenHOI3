namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>Why a front province held by an enemy is no attack target (<c>docs/mechanics/moving.md</c>, section 11.1).</summary>
public enum EJournalDrop
{
	/// <summary>Not dropped: it is a target.</summary>
	None,
	/// <summary>No neighbour of the country's own or of a country that exists to attack it from: not worth attacking.</summary>
	NotWorth,
	/// <summary>A dead end off the routes another front province covers, dropped below stance 3 or with fewer than two ways on.</summary>
	DeadEnd,
	/// <summary>A mod's quiet front keeps the country out of it (section 11.7).</summary>
	QuietFront,
}
