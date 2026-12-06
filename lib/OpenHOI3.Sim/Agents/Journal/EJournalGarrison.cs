namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What the split made of a division as a garrison (<c>docs/mechanics/moving.md</c>, section 7.2).</summary>
public enum EJournalGarrison
{
	/// <summary>A garrison by its garrison brigade.</summary>
	Brigaded,
	/// <summary>A garrison already, standing in land the country controls: kept.</summary>
	Kept,
	/// <summary>A garrison no more: it stands in land the country does not control, or is airborne with air transports about.</summary>
	Unmarked,
	/// <summary>Dropped: its block has more garrisons than targets, and it was the worst.</summary>
	Dropped,
	/// <summary>Marked: its block has fewer garrisons than targets, and it was the best of the rest.</summary>
	Marked,
	/// <summary>
	/// Marked for another block, by sea: that block had fewer garrisons than targets and nobody of its own ground left -
	/// an enhanced game's fix <c>garrisons_by_sea</c>.
	/// </summary>
	MarkedBySea,
}
