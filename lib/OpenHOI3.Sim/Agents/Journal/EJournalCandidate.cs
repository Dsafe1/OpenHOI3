namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// What became of one of the country's land units beside an attack target (<c>docs/mechanics/moving.md</c>, section 11.2):
/// not a candidate and why, a candidate passed over and by which test, or joined.
/// </summary>
public enum EJournalCandidate
{
	// ---- not a candidate (the attack's MayCommit)
	/// <summary>Bound for a province an enemy holds.</summary>
	BoundForEnemy,
	/// <summary>Bound somewhere, and a garrison.</summary>
	BoundGarrison,
	/// <summary>Bound somewhere, and another agent's.</summary>
	BoundOtherAgent,
	/// <summary>The target may not be attacked: the plan's stance, the area, the defenders and the boundary allow it not.</summary>
	MayNotAttack,
	/// <summary>Holding its ground in a battle.</summary>
	HoldingGround,
	/// <summary>Held back, and the target's friendly neighbours lie in one block of land.</summary>
	HeldBack,
	/// <summary>Reserved for a sealift.</summary>
	ReservedForTransport,

	// ---- a candidate passed over (the attack's committing)
	/// <summary>Already bound for the target.</summary>
	AlreadyGoing,
	/// <summary>Its combat cooldown runs, and the target is defended.</summary>
	AttackDelay,
	/// <summary>Retreating.</summary>
	Retreating,
	/// <summary>Reserved for a sealift, asked again as it is taken.</summary>
	Reserved,
	/// <summary>The odds reach the stance's bar already, and where it stands has more than one enemy neighbour.</summary>
	Enough,
	/// <summary>Its strength or organisation under the stance's bar, in a large area.</summary>
	Worn,
	/// <summary>Joining made the odds worse: it left.</summary>
	OddsFell,

	// ---- joined
	/// <summary>Joined, to march in.</summary>
	Joined,
	/// <summary>Joined, but must stay where it is and support.</summary>
	JoinedMustStay,
}
