namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// What became of a ship in a battle at sea, as the playthrough record tells it (<c>battle_ship.fate</c>,
/// <c>docs/mechanics/playthrough.md</c>, section 3).
/// </summary>
public enum EShipFate
{
	/// <summary>Afloat and in the battle as it ended: its fleet was still on a side.</summary>
	Stayed,

	/// <summary>Afloat, its fleet gone from the battle before the end - fallen back beaten, or sailed off.</summary>
	Left,

	/// <summary>Sunk in it: its strength at its last settling under what keeps a ship afloat (<c>CNavalLosses.LeastStrengthAfloat</c>).</summary>
	Sunk,

	/// <summary>
	/// Afloat at its last settling, but no longer in its fleet as the fleet left or the battle ended: sunk in another fight
	/// meanwhile - by aircraft attacking the same sea - or moved to a fleet not in the battle.
	/// </summary>
	Gone,
}
