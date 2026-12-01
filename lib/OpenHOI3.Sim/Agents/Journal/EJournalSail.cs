namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What the sailing step decided for a transport at embark (<c>docs/mechanics/moving.md</c>, section 15, the sailing).</summary>
public enum EJournalSail
{
	/// <summary>Waits: someone bound for debark is still to come, near enough, or with no room where it may not stand in debark.</summary>
	Waiting,
	/// <summary>Stays: it may not stand in debark, and the plan's naval stance is 0.</summary>
	NavalStance,
	/// <summary>Stays this pass: escorts are being sent to join it against the enemy's fleets near the theatre.</summary>
	GatheringEscorts,
	/// <summary>Sails to debark under a transport order.</summary>
	Transport,
	/// <summary>Sails under an invasion of the nearest enemy coast beside debark, debark's area full and touching hostile land.</summary>
	InvasionBeside,
	/// <summary>Sails under an invasion of debark, an enemy's coast.</summary>
	InvasionDebark,
}
