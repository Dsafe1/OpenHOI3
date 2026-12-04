namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a loss the memorial tells is (<see cref="CWikiLoss"/>): a division, an air wing, or a ship - a fleet is told by its
/// ships, which leave the game with it.
/// </summary>
public enum EWikiLossKind
{
	Division,
	AirWing,

	/// <summary>A warship sunk or gone with its fleet (<c>ship_sunk</c>), a convoy's ship made for a raid aside.</summary>
	Ship,
}
