namespace OpenHOI3.Sim.Units;

/// <summary>
/// The units of one kind a file of units puts in one province, and whether <c>load_oob_openhoi</c> may put them in another
/// (<see cref="COrderOfBattleSummary"/>, <see cref="COobPlaces"/>).
/// </summary>
public readonly record struct COrderOfBattleStand(int Province, EUnitKind Kind, bool MayMove, int Units);
