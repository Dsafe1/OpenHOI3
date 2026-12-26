namespace OpenHOI3.Content.Ui.Schema;

/// <summary>How a value type is read (<c>docs/mechanics/uilanguage.md</c>, section 7); its row is in <c>CUiValueTypes</c>.</summary>
public enum EUiType
{
	/// <summary>A bare number, a <c>number</c> token, or an expression.</summary>
	Number,

	/// <summary>A whole number.</summary>
	Integer,

	/// <summary>Seconds, nought or more.</summary>
	Time,

	/// <summary><c>12</c>, <c>@size.gap</c>, <c>fill</c>, <c>fit</c>, <c>40%</c>, or an expression.</summary>
	Length,

	/// <summary><c>"#RRGGBBAA"</c>, <c>"#RRGGBB"</c>, <c>{ r g b a }</c>, <c>{ r g b }</c>, <c>@colour.x</c>, or an expression.</summary>
	Colour,

	/// <summary><c>yes</c> or <c>no</c>.</summary>
	Bool,

	/// <summary>One of the words its key lists.</summary>
	Word,

	/// <summary>A name: an element, a style, a template.</summary>
	Name,

	/// <summary>A text: a localisation key, or a quoted text with bindings.</summary>
	Text,

	/// <summary>A <c>sound</c> token or a sound's name.</summary>
	Sound,

	/// <summary>A <c>text</c> token: a way of writing.</summary>
	TextStyle,

	/// <summary>A <c>motion</c> token, or a block of a time and an ease, or an approach.</summary>
	Motion,

	/// <summary>An ease's name, or a block of <c>cubic_bezier</c> or <c>steps</c>.</summary>
	Ease,

	/// <summary>One length, or two or four in braces.</summary>
	Edges,

	/// <summary>Two figures in braces: <c>{ x y }</c>.</summary>
	Pair,

	/// <summary>A list in braces of values of one type.</summary>
	List,

	/// <summary>A block read by a schema of its own.</summary>
	Block,

	/// <summary>A block of nodes.</summary>
	Nodes,

	/// <summary>Anything, kept as written: a template's parameter, a fact's value, a key a patch sets.</summary>
	Any,
}
