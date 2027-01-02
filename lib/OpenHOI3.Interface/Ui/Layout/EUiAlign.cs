namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>Where a child stands across its parent's direction (<c>docs/mechanics/uilanguage.md</c>, section 10.1, <c>align</c>).</summary>
public enum EUiAlign
{
	Start,
	Centre,
	End,

	/// <summary>As wide as the parent's inner size across, under its own most.</summary>
	Stretch,
}
