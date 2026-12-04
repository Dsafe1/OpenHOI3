namespace OpenHOI3.Sim.Units;

/// <summary>
/// Why a unit was taken out of the game - what each caller of <see cref="CPendingUnitRemovals"/> and
/// <c>CCombatRetreat.RemoveFromGame</c> knows and passes, for the history (<c>docs/mechanics/playthrough.md</c>, section 3).
/// Changes nothing in how a unit is removed.
/// </summary>
public enum EUnitRemoval
{
	/// <summary>Not said: a removal the history saw happen without being told why.</summary>
	Unknown,
	/// <summary>Merged into another unit (a merge order, a joining order, or what a split left empty).</summary>
	Merged,
	/// <summary>Disbanded, or a headquarters left with nothing under it.</summary>
	Disbanded,
	/// <summary>Beaten and with nowhere to retreat to.</summary>
	NoRetreat,
	/// <summary>Shattered with no home to go back to.</summary>
	Shattered,
	/// <summary>A fleet's last ship sunk, in battle or in port.</summary>
	Sunk,
	/// <summary>Carried on a transport, a carrier or a plane that was lost.</summary>
	PassengerLost,
	/// <summary>Moving into ground it could not hold: cut off, or into the enemy.</summary>
	CutOff,
	/// <summary>Left on no ground of its country's.</summary>
	Landless,
	/// <summary>Its base captured, or no port left for a fleet.</summary>
	BaseLost,
	/// <summary>An air unit lost away from any base.</summary>
	AirLostAwayFromBase,
	/// <summary>Its country annexed.</summary>
	Annexed,
	/// <summary>Its country's government gone into exile.</summary>
	Exiled,
	/// <summary>A rebel army spent or its rising over.</summary>
	RebelsGone,
	/// <summary>A script's <c>remove_brigade</c>.</summary>
	Script,
	/// <summary>Left standing at sea with nothing to carry it: the enhanced fix <c>stranded_at_sea</c>.</summary>
	Stranded,
	/// <summary>
	/// A brigade taken out of its unit to be built again as another type, by an upgrade order: told in the record's
	/// <c>brigade_removed</c> alone, no unit going so (2026-12-04).
	/// </summary>
	Upgraded,
}
