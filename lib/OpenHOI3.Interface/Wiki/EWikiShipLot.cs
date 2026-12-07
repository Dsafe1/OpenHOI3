namespace OpenHOI3.Interface.Wiki;

/// <summary>How a ship came out of a battle at sea, as its page's order of battle words it (<see cref="CWikiBattleShips"/>).</summary>
public enum EWikiShipLot
{
	/// <summary>Neither side won the field - the battle broken off - or the record does not say.</summary>
	None,

	/// <summary>Sunk in the battle.</summary>
	Sunk,

	/// <summary>Afloat, its fleet gone from the battle before its end or with its beaten side at the end.</summary>
	Retreated,

	/// <summary>Afloat, its fleet still in the battle at its end on the side that won it.</summary>
	HeldField,

	/// <summary>In an engagement still being fought.</summary>
	Fighting,

	/// <summary>Afloat, but gone from its fleet in the battle, the record seeing it sunk nowhere by then: moved to another fleet.</summary>
	Detached,
}
