using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// A window of this engine's own that no <c>.gui</c> file declares and the engine makes where a mod declares it
/// (<c>docs/mechanics/uilanguage.md</c>, section 11.9): it holds no element, and is told what it shows as facts.
/// </summary>
public sealed record CUiOwnWindow(string Name) : CUiEntry(Name)
{
	public IReadOnlyList<string> Facts { get; init; } = Array.Empty<string>();
}
