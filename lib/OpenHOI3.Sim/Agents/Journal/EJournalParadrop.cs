namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>A step of the paradrop planner (<c>docs/mechanics/moving.md</c>, section 9.1).</summary>
public enum EJournalParadrop
{
	/// <summary>A weak enemy port chosen as a target, with the nearest friendly air base in range.</summary>
	Target,
	/// <summary>An airborne army given a base to stage at, and sent there or towards it.</summary>
	Staged,
	/// <summary>A transport sent to rebase at an army's air base.</summary>
	Rebased,
	/// <summary>An army loaded on a transport at its base, to drop at its staging base.</summary>
	Boarded,
	/// <summary>A drop ordered on a target now hostile.</summary>
	Dropped,
}
