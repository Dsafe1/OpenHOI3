using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A division, air wing, fleet or ship lost, as the memorial tells it (<see cref="CWikiFallen"/>,
/// <c>docs/mechanics/wiki.md</c>, section 4, *The memorial*): what it was, its country then, the hour and the province, why
/// it went, its last commander, and what the record ties it to - the engagement it was lost in, the war, the encirclement,
/// the fleet or aircraft carrying it - each 0 where the record ties it to none.
/// </summary>
/// <param name="Id">A unit's id, or a ship's as a brigade of its fleet.</param>
/// <param name="Owner">Its country as it was lost.</param>
/// <param name="Province">Where it was lost, 0 where the record does not say.</param>
/// <param name="Reason">
/// Why it left the game (<c>unit_removed.reason</c>); a ship's <see cref="EUnitRemoval.Sunk"/> where it was sunk, else its
/// fleet's as it left the game with the ship aboard - annexed, in exile, no port left (<see cref="CWikiRecord.ShipEnd"/>).
/// </param>
/// <param name="Leader">Its last commander: the unit's as it went, a ship's fleet's at the hour.</param>
/// <param name="Engagement">The engagement it was lost in: a <c>battle_unit</c> row of the unit written in the hour it went, a ship's <c>ship_sunk.battle</c>.</param>
/// <param name="Carrier">A passenger's: the fleet or air unit it was aboard, which left the game in the same hour.</param>
/// <param name="Fleet">A ship's: the fleet it sailed with as it sank.</param>
/// <param name="By">A ship's: the ship or air group that sank it, 0 for none told.</param>
/// <param name="Type">Its type's key: a ship's, a division's or a wing's first brigade's.</param>
public sealed record CWikiLoss(EWikiLossKind Kind, int Id, string Owner, long Hour, int Province, EUnitRemoval Reason, int Leader,
	int Engagement, int War, int Pocket, int Carrier, int Fleet, int By, string Type)
{
	/// <summary>A ship sunk: not one lost with its fleet as its country was annexed or the fleet had no port left.</summary>
	public bool IsSunk => Kind == EWikiLossKind.Ship && Reason == EUnitRemoval.Sunk;
}
