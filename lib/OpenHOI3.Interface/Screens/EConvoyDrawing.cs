namespace OpenHOI3.Interface.Screens;

/// <summary>What the convoy tool on the map is at. See <c>docs/mechanics/ownconvoys.md</c>, section 7.</summary>
public enum EConvoyDrawing
{
	/// <summary>The map is in another mode.</summary>
	Off,

	/// <summary>The convoy map mode with no tool in hand: a click on a convoy takes it.</summary>
	Browse,

	/// <summary>A new convoy's first harbour is asked for.</summary>
	PickStart,

	/// <summary>Its second is.</summary>
	PickEnd,

	/// <summary>A convoy clicked, or chosen from the list, is shown.</summary>
	Shown,

	/// <summary>Convoys are being taken away, each by a click.</summary>
	Remove,

	/// <summary>Seas are being marked.</summary>
	Seas,
}
