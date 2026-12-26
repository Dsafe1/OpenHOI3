using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// A name the shading language gives every file (<c>docs/mechanics/uilanguage.md</c>, section 15.4): an input read as a
/// value, with its <see cref="Type"/>, or a function with its forms. Each has the capability a <c>.ui</c> file's
/// <c>requires</c> names it by and the version of the language that added it (section 21). One not
/// <see cref="Available"/> is reserved - its name refused, a use of it reported as not yet built. <see cref="Screen"/>
/// marks what only a file that says <c>reads screen;</c> may use.
/// </summary>
public sealed record CShadeBuiltIn(
	string Name,
	EShadeBuiltInKind Kind,
	EShadeType Type,
	IReadOnlyList<CShadeSignature> Signatures,
	string Capability,
	int Version,
	string Is,
	bool Screen = false,
	bool Available = true);
