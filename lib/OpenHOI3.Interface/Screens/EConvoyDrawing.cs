namespace OpenHOI3.Interface.Screens;

/// <summary>What the convoy tool on the map is at. See <c>docs/mechanics/ownconvoys.md</c>, section 7.</summary>
public enum EConvoyDrawing
{
	/// <summary>It is put away.</summary>
	Off,

	/// <summary>A new convoy's first harbour is asked for.</summary>
	PickStart,

	/// <summary>Its second is.</summary>
	PickEnd,

	/// <summary>A convoy chosen from the list is shown.</summary>
	Shown,

	/// <summary>Seas are being marked.</summary>
	Seas,
}
