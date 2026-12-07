namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a battle's title says it was (<c>docs/mechanics/wiki.md</c>, section 2, <i>Its name</i>), each earned by a fact
/// of the record, the first that holds in this order: a Liberation, a Fall, a Siege, a Defence, a Landing, a Capture, an
/// Action; else its kind and place, <see cref="Plain"/>.
/// </summary>
public enum EWikiBattleForm
{
	/// <summary>Its kind and place: "Battle of X", "Air battle over X", "Bombing of X", "Air attack on X".</summary>
	Plain,

	/// <summary>"Liberation of X": the province passed to a country with a core there, from one without, and has victory points.</summary>
	Liberation,

	/// <summary>"Fall of X": the attackers took a capital or a place of ten victory points.</summary>
	Fall,

	/// <summary>"Siege of X": a city assaulted over fourteen days or more in three engagements or more.</summary>
	Siege,

	/// <summary>"Defence of X": a place held through most of five assaults or more.</summary>
	Defence,

	/// <summary>"Landing at X": a fleet put troops of either camp ashore on enemy ground there in the battle's first three days.</summary>
	Landing,

	/// <summary>"Capture of X": the attackers took a town - victory points, or urban ground.</summary>
	Capture,

	/// <summary>"Action off X": a small fight at sea, one engagement within a day.</summary>
	Action,
}
