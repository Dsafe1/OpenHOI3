using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// What the engine may mark on the map with a declared <c>marker</c> (<c>docs/mechanics/uilanguage.md</c>, section 11.7):
/// the marker's name and the fields of the <c>data</c> it is handed for each thing marked.
/// </summary>
public sealed record CUiMarkerKind(string Name) : CUiEntry(Name)
{
	public IReadOnlyList<string> Fields { get; init; } = Array.Empty<string>();
}
