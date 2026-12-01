namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What the fallback made of a land battle the country defends in its area (<c>docs/mechanics/moving.md</c>, section 8).</summary>
public enum EJournalFallBack
{
	/// <summary>Fought for its own supply depot: held whatever the battle.</summary>
	Depot,
	/// <summary>Fought in a province with forts enough: held whatever the battle.</summary>
	Forts,
	/// <summary>Not old enough yet.</summary>
	TooYoung,
	/// <summary>The attacker holds 70% or less of the battle.</summary>
	NotLosing,
	/// <summary>An enemy across a river beside it: no way back.</summary>
	EnemyAcrossRiver,
	/// <summary>A friend beside it bound in: the defenders stay for it.</summary>
	FriendComingIn,
	/// <summary>No neighbour the country may go to.</summary>
	NoWay,
	/// <summary>Fallen back: its defenders sent to the ways, one to each in turn.</summary>
	FellBack,
}
