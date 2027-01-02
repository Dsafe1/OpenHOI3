namespace OpenHOI3.Content.Ui.Values;

/// <summary>What a node of an expression's tree is (<c>docs/mechanics/uilanguage.md</c>, section 7).</summary>
public enum EUiExprKind
{
	/// <summary>A figure, in canvas units or as a bare number.</summary>
	Number,

	/// <summary>A share of the parent's inner size, <c>40%</c>.</summary>
	Percent,

	/// <summary>A colour written <c>#RRGGBB</c> or <c>#RRGGBBAA</c>.</summary>
	Colour,

	/// <summary>A token, <c>@group.name</c>.</summary>
	Token,

	/// <summary>An edge or a size of a named rectangle: <c>parent.width</c>, <c>window:unitpanel.right</c>.</summary>
	Anchor,

	/// <summary>A template's parameter, <c>$name$</c>, replaced as the template is used.</summary>
	Param,

	/// <summary>A function of the registry's: <c>min</c>, <c>mix</c>...</summary>
	Call,

	Add,
	Subtract,
	Multiply,
	Divide,
	Negate,
}
