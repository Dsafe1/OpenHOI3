namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What the line made of a committed division (<c>docs/mechanics/moving.md</c>, section 7.3).</summary>
public enum EJournalLine
{
	/// <summary>Left alone: bound for enemy land on a short way, or into a small area - its attack goes on.</summary>
	KeepsAttack,
	/// <summary>Stays: where it is bound is a position that wants it and is not over its cap.</summary>
	Stays,
	/// <summary>Left where it is: the test of whether it may leave refuses.</summary>
	MayNotLeave,
	/// <summary>The best position is where it is bound already.</summary>
	AlreadyBest,
	/// <summary>Sent to the position with the lowest key it can reach.</summary>
	Sent,
	/// <summary>No position took it, and it stood on none: sent to a province of the second ring, drawn.</summary>
	SecondRing,
	/// <summary>No position took it and nothing else did.</summary>
	Nowhere,
}
