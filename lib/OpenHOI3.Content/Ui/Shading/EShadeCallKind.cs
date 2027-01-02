namespace OpenHOI3.Content.Ui.Shading;

/// <summary>What a call in a <c>.shade</c> file calls.</summary>
public enum EShadeCallKind
{
	/// <summary>A type's constructor: <c>vec2(...)</c>.</summary>
	Constructor,
	/// <summary>One of the file's own functions.</summary>
	Function,
	BuiltIn,
	/// <summary>A picture param read, <c>logo(p)</c>.</summary>
	Picture,
	/// <summary>A picture param read blurred, <c>logo_blurred(p, 2.0)</c>.</summary>
	PictureBlurred,
}
