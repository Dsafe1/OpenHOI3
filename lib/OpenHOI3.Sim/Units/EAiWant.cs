namespace OpenHOI3.Sim.Units;

/// <summary>
/// The kinds of unit a plan asks for: each a figure worked out by a rule of its own and written on one unit type, the
/// first of a chain of types the country may use. Which there are is the engine's; which types fill one, and in what
/// order, is the original's by its named types and an enhanced game's unit files' (<see cref="CAiWants"/>). See
/// <c>docs/mechanics/units.md</c>, section 10.2.
/// </summary>
public enum EAiWant
{
	Armour,
	Fast,
	Mechanised,
	Mountain,
	Garrison,
	Infantry,
	Paratroops,
	Marines,
	TransportPlane,
	StrategicBomber,
	TacticalBomber,
	Interceptor,
	MultiRole,
	NavalBomber,
	Submarine,
	TransportShip,
	Destroyer,
	LightCruiser,
	Cruiser,
	CapitalShip,
	Carrier,
}
