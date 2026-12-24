namespace OpenHOI3.Interface.Screens;

/// <summary>The orders a mod's keys put the list of headquarters a unit may be attached to in (<c>docs/mechanics/attaching.md</c>, section 2).</summary>
public enum EAttachmentOrder
{
	/// <summary>The original's: by rank and distance at once, as its insertion leaves them.</summary>
	AsGiven,

	/// <summary>The nearest first.</summary>
	Distance,

	/// <summary>By their names.</summary>
	Name,

	/// <summary>The lowest headquarters first, the nearest of each rank before the others.</summary>
	Rank,
}
