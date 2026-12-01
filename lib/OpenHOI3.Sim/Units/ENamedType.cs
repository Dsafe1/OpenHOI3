namespace OpenHOI3.Sim.Units;

/// <summary>
/// The unit types the original knows by name: the thirty-three its database of types keeps aside as it reads the unit
/// files, each under the key its code spells out, in the order it keeps them. Every rule of the original's that asks
/// what a brigade, a ship or a wing <i>is</i> - beyond what its file's figures and flags say - asks whether it is one of
/// these. See <see cref="CNamedTypes"/> and <c>docs/mechanics/units.md</c>, section 10.
/// </summary>
public enum ENamedType
{
	ArmorBrigade,
	HeavyArmorBrigade,
	InfantryBrigade,
	MotorizedBrigade,
	MechanizedBrigade,
	BergsjaegerBrigade,
	MarineBrigade,
	ParatrooperBrigade,
	PoliceBrigade,
	GarrisonBrigade,
	MilitiaBrigade,
	TacticalBomber,
	Cas,
	Cag,
	StrategicBomber,
	NavalBomber,
	Interceptor,
	MultiRole,
	TransportPlane,
	HqBrigade,
	CavalryBrigade,
	AntiTankBrigade,
	LightArmorBrigade,
	TransportShip,
	AssaultShip,
	Submarine,
	NuclearSubmarine,
	Battleship,
	Battlecruiser,
	HeavyCruiser,
	LightCruiser,
	Destroyer,
	Carrier,
}
