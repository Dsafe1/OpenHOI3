namespace OpenHOI3.Sim.Units;

/// <summary>Why a unit may not go into its country's stockpile of units (<see cref="CUnitStockpile"/>).</summary>
public enum EStockpileRefusal
{
	/// <summary>Nothing is against it.</summary>
	None,

	/// <summary>A unit on loan, or one with nothing in it.</summary>
	Kind,

	/// <summary>A theatre's headquarters: its country would be given a new one in its place (<c>docs/mechanics/theatres.md</c>, section 10).</summary>
	Theatre,

	/// <summary>A brigade, ship or wing in it is of a type the depots refuse (<see cref="Provinces.CBuilding.Refuses"/>).</summary>
	Type,

	/// <summary>In a battle or a bombing, or falling back out of one.</summary>
	Fighting,

	/// <summary>Aboard a fleet or an aeroplane.</summary>
	Aboard,

	/// <summary>A fleet or an air unit with land units aboard, which are to be put ashore first.</summary>
	Carrying,

	/// <summary>Run by the AI, or under a headquarters that is.</summary>
	Agent,

	/// <summary>Not in a province with a depot of its country's for its service - a fleet in port, aircraft on the ground at their base there.</summary>
	Place,

	/// <summary>A carrier has air groups aboard, which are to be based elsewhere first.</summary>
	AirGroups,
}
