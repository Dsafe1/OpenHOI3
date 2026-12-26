namespace OpenHOI3.Content.Ui.Shading;

/// <summary>What a token of a <c>.shade</c> file is.</summary>
public enum EShadeTokenKind
{
	Identifier,
	/// <summary>A whole number as written: <c>3</c>.</summary>
	Integer,
	/// <summary>A number with a point or an exponent: <c>0.5</c>, <c>.5</c>, <c>1e-3</c>, the GLSL suffix <c>f</c> left off.</summary>
	Float,
	/// <summary><c>#RRGGBB</c> or <c>#RRGGBBAA</c>, the text without its <c>#</c>: a parameter's default only.</summary>
	Colour,
	/// <summary><c>@group.name</c>, the text without its <c>@</c>: a token of the theme as a parameter's default.</summary>
	Token,
	Symbol,
	End,
}
