namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>How a box places its children (<c>docs/mechanics/uilanguage.md</c>, section 10.1).</summary>
public enum EUiBoxKind
{
	/// <summary>Holds no children: a text, a picture, an element, room.</summary>
	Leaf,

	/// <summary>One after another, across.</summary>
	Row,

	/// <summary>One after another, down.</summary>
	Column,

	/// <summary>All in the same rectangle, later over earlier: a window's several nodes, a group.</summary>
	Stack,

	/// <summary>Each where it says: the <c>.gui</c> model.</summary>
	Free,

	/// <summary>In cells of columns and rows.</summary>
	Grid,

	/// <summary>Across, onto further lines as they fill.</summary>
	Flow,
}
