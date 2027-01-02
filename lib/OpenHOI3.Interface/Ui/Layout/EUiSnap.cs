namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>Where a node's edges are put (<c>docs/mechanics/uilanguage.md</c>, section 10.1, <c>snap</c>).</summary>
public enum EUiSnap
{
	/// <summary>On whole pixels of the screen, after the canvas's stretch and the interface's scale: the default.</summary>
	Pixel,

	/// <summary>On whole canvas units, whatever they come to on the screen.</summary>
	Unit,

	/// <summary>Where layout puts them, fractions and all.</summary>
	None,
}
