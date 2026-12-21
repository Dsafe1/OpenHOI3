using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Schema;

/// <summary>
/// A value type of the language (<c>docs/mechanics/uilanguage.md</c>, section 7): how it is read, and the token groups a
/// reference in its place may name.
/// </summary>
public sealed record CUiValueType(string Name, EUiType Type) : CUiEntry(Name)
{
	/// <summary>The groups an <c>@group.name</c> may name where this type is wanted; none where a token may not stand.</summary>
	public IReadOnlyList<string> TokenGroups { get; init; } = Array.Empty<string>();

	/// <summary>Whether it is written as a block in braces, as a scalar, or either.</summary>
	public bool TakesBlock { get; init; }

	public bool TakesScalar { get; init; } = true;
}
