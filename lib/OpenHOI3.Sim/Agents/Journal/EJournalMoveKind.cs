namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What the AI posted for a unit (<c>docs/mechanics/moving.md</c>, section 10).</summary>
public enum EJournalMoveKind
{
	/// <summary>A move.</summary>
	Move,
	/// <summary>A strategic redeployment, for a safe move that is long enough.</summary>
	Redeploy,
	/// <summary>Stood down: no order, no way, where it stands.</summary>
	StandDown,
}
