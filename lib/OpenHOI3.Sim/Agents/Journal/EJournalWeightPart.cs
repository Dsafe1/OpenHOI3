namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>The parts an attack target's weight is made of, in the order the attack adds them (<c>docs/mechanics/moving.md</c>, section 11.1).</summary>
public enum EJournalWeightPart
{
	/// <summary>1, or by the ramp of the front provinces' distances from the area's depot.</summary>
	Ramp,
	/// <summary>Doubled for an area under three provinces.</summary>
	SmallArea,
	/// <summary>Half the objective priority of each enemy neighbour.</summary>
	EnemyNeighbourPriority,
	/// <summary>The province's own objective priority, at stance 3 or 4.</summary>
	ObjectivePriority,
	/// <summary>On or beside the plan's two ways, at stance 3 or 4.</summary>
	OnTheWay,
	/// <summary>Every approach in the target provinces, at stance 3 or 4.</summary>
	AllTargets,
	/// <summary>Its nearness to the objectives, at stance 3 or 4.</summary>
	Nearness,
	/// <summary>The approaches beyond the first.</summary>
	Approaches,
	/// <summary>On or beside a hostile route.</summary>
	Routes,
	/// <summary>Cut at stance 3 or 4 as a dead end: what the cut took away, negative.</summary>
	DeadEndCut,
	/// <summary>Its enemy neighbours that are salients, at stance 3 and up.</summary>
	Salients,
	/// <summary>Approaches cut off from each other, at stance 3 and up.</summary>
	Disconnected,
	/// <summary>A naval base.</summary>
	NavalBase,
}
