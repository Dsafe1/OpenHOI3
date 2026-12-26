using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// A material of the engine's, by name (<c>docs/mechanics/uilanguage.md</c>, section 15.2): its parameters, which a
/// layer using it may set beside its own keys. Each is a <c>.shade</c> file shipped with the engine; where its
/// parameters are not yet listed (<see cref="ParametersListed"/> false) any is let through to the shading language's
/// check, which knows them from the file.
/// </summary>
public sealed record CUiEngineMaterial(string Name) : CUiEntry(Name)
{
	public IReadOnlyList<string> Parameters { get; init; } = Array.Empty<string>();

	public bool ParametersListed { get; init; }

	/// <summary>Whether it reads what is behind it, which a group's buffer would hide (section 15.3).</summary>
	public bool ReadsScreen { get; init; }
}
