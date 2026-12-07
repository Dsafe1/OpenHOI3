namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A ship in a battle at sea, over its engagements (<see cref="CWikiBattleShips"/>): its camp, fleet and owner, its
/// figures where the record kept them (<c>battle_ship</c>) - strength and organisation as it was first engaged and after
/// its last settling, and what the battle took off it, in thousandths - how it came out, the ship that sank it where the
/// record names one, and in how many of the battle's engagements it fought.
/// </summary>
/// <param name="Recorded">Its figures are the record's own for every engagement it fought in; else none is given.</param>
/// <param name="Hit">Not recorded, but on the record's list of ships an enemy's fire took strength off in it (<c>ship_hit</c>).</param>
public sealed record CWikiBattleShip(int Ship, int Camp, int Fleet, string Owner, bool Recorded, long StrengthStart, long Strength,
	long OrganisationStart, long Organisation, long StrengthTaken, long OrganisationTaken, EWikiShipLot Lot, int SunkBy, int Engagements, bool Hit);
