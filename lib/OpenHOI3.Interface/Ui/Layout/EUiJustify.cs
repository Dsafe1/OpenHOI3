namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>Where a row's or a column's children stand along it (<c>docs/mechanics/uilanguage.md</c>, section 10.1, <c>justify</c>).</summary>
public enum EUiJustify
{
	Start,
	Centre,
	End,

	/// <summary>The first at the start, the last at the end, the room left shared between them.</summary>
	Between,
}
