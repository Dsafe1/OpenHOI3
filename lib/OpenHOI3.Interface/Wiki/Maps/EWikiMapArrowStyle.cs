namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>What an arrow on a map tells, and so how it is drawn.</summary>
public enum EWikiMapArrowStyle
{
	/// <summary>A move forward: a broad arrow.</summary>
	Advance,

	/// <summary>A move back: a broken one.</summary>
	Retreat,

	/// <summary>An attack from a province into its neighbour: a short, sharp one across their line.</summary>
	Attack,
}
