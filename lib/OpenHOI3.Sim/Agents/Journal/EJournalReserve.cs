namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What the reserve's placing made of a held-back division (<c>docs/mechanics/moving.md</c>, section 7.5).</summary>
public enum EJournalReserve
{
	/// <summary>Busy: retreating, holding its ground, under an order other than a move, a garrison, or nowhere.</summary>
	Busy,
	/// <summary>Bound for a province of the second ring with room for it.</summary>
	HasRoom,
	/// <summary>Holding a strong place: beside a war candidate across a river or in a fort, fit.</summary>
	StrongPlace,
	/// <summary>Beside a war candidate's units, with too few of the country's idle divisions there.</summary>
	Outnumbered,
	/// <summary>Sent to the province of the second ring with the lowest key.</summary>
	Sent,
	/// <summary>No province to send it to, or its move not taken.</summary>
	NoPlace,
}
