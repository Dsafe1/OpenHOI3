namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// What kind of unit a box of an order of battle's tree stands for (<see cref="CWikiTreeNode.Tint"/>), which tints its
/// ground slightly (<see cref="EWikiInk.Tint"/>), so that a headquarters, a division, a fleet and an air wing are told
/// apart at a glance. Each renderer chooses the colour for its own page; none for the country at the top.
/// </summary>
public enum EWikiUnitTint
{
	None,

	/// <summary>A theatre, an army group, an army or a corps.</summary>
	Headquarters,

	/// <summary>A division, or a lone brigade.</summary>
	Land,

	/// <summary>A fleet.</summary>
	Naval,

	/// <summary>An air wing.</summary>
	Air,
}
