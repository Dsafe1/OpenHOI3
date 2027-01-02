namespace OpenHOI3.Content.Ui.Values;

/// <summary>What a value read from a file is, as written (<c>docs/mechanics/uilanguage.md</c>, section 7).</summary>
public enum EUiValueForm
{
	/// <summary>A bare figure: a number, a time, a whole number, a length in canvas units.</summary>
	Number,

	/// <summary>A length's <c>fill</c>: what room is left, shared by <c>grow</c>.</summary>
	Fill,

	/// <summary>A length's <c>fit</c>: as large as what it holds.</summary>
	Fit,

	/// <summary>A length's share of the parent's inner size, <c>40%</c>.</summary>
	Percent,

	Colour,

	Bool,

	/// <summary>One of a key's words, written small.</summary>
	Word,

	/// <summary>A name, or a text: as written.</summary>
	Text,

	/// <summary>A token of the theme, <c>@group.name</c>.</summary>
	Token,

	/// <summary>A quoted expression, parsed into a tree.</summary>
	Expression,

	/// <summary>A quoted binding that is the whole of the value: <c>"[element:threat.plain|ramp:threat]"</c>.</summary>
	Binding,

	/// <summary>A value in a template holding a parameter, <c>$name$</c>: read as its key's type once the template is used.</summary>
	Param,

	/// <summary>Values in braces: a list, a pair, edges.</summary>
	List,

	/// <summary>Keys in braces, read by a schema.</summary>
	Block,

	/// <summary>Nodes in braces.</summary>
	Nodes,
}
