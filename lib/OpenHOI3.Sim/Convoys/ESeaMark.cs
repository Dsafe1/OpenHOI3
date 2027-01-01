namespace OpenHOI3.Sim.Convoys;

/// <summary>What a country has its convoys do about a sea province. See <c>docs/mechanics/ownconvoys.md</c>, section 3.</summary>
public enum ESeaMark
{
	/// <summary>Nothing: a country's table of marks holds no such province.</summary>
	None,

	/// <summary>They go there only where there is no other way.</summary>
	Avoid,

	/// <summary>They do not go there, and one with no other way does not sail.</summary>
	Never,
}
