namespace OpenHOI3.Sim.Settings;

/// <summary>
/// The lobby's one choice of what the Wiki does, the three-way button <c>wiki_behavior</c>, which sets two rules
/// (<see cref="CWikiBehavior"/>; <c>docs/mechanics/wiki.md</c>, section 10): whether the record is kept
/// (<see cref="CGamePlaySettings.CollectStatistics"/>) and the Wiki's fog of war (<see cref="CGamePlaySettings.WikiIntel"/>).
/// A press steps through them in this order.
/// </summary>
public enum EWikiBehavior
{
	/// <summary>The record kept, the fog of war on: a new game's.</summary>
	Normal = 0,

	/// <summary>The record kept, the fog of war off: every page live.</summary>
	NoFogOfWar = 1,

	/// <summary>No record, and so no Wiki: the fog of war has nothing to hide.</summary>
	Disabled = 2,
}
