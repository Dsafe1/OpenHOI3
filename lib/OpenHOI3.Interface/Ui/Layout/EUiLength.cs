namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>What a length is (<c>docs/mechanics/uilanguage.md</c>, section 10.1).</summary>
public enum EUiLength
{
	/// <summary>So many canvas units.</summary>
	Fixed,

	/// <summary>As large as what it holds.</summary>
	Fit,

	/// <summary>What room is left, shared by <c>grow</c>.</summary>
	Fill,

	/// <summary>A share of the parent's inner size less its gaps.</summary>
	Percent,

	/// <summary>An expression that holds a percentage or measures from <c>parent</c>: known on the way down.</summary>
	Computed,
}
