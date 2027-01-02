using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// One form of a built-in function: what it returns and takes, by the language's type names, <c>genType</c> standing as
/// GLSL's does for <c>float</c> or a vector, the same one throughout a call.
/// </summary>
public sealed record CShadeSignature(string Returns, IReadOnlyList<string> Parameters)
{
	public const string GenType = "genType";

	public override string ToString() => $"{Returns}({string.Join(", ", Parameters)})";
}
