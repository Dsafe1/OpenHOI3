namespace OpenHOI3.Interface.Screens;

/// <summary>Whether the player may take a convoy away on the map, or why not. See <c>docs/mechanics/ownconvoys.md</c>, section 7.</summary>
public enum EConvoyRemoval
{
	/// <summary>It is the country's own, or its kind is not seen to by the automatic upkeep.</summary>
	May,

	/// <summary>The automatic upkeep made it and would make it again.</summary>
	Automatic,

	/// <summary>It serves a trade or a lend-lease, which makes and ends its own.</summary>
	Anothers,
}
