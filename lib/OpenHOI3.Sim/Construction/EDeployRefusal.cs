namespace OpenHOI3.Sim.Construction;

/// <summary>Why a finished unit may not be put in a province, or that it may. See <c>docs/mechanics/buildqueue.md</c>, section 7.</summary>
public enum EDeployRefusal
{
	None,

	/// <summary>No such province.</summary>
	NoProvince,

	/// <summary>A fleet, and no naval base there.</summary>
	NoNavalBase,

	/// <summary>An air unit, and no air base there.</summary>
	NoAirBase,

	/// <summary>The province is not joined to the country's capital.</summary>
	NotHome,
}
