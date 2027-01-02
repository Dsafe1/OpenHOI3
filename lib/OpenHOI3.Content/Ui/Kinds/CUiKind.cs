using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// A kind of node (<c>docs/mechanics/uilanguage.md</c>, section 10): its family, its schema - every key it takes, a
/// child's own keys among them - and, for an element, the <c>.gui</c> kinds it may stand for. One class in
/// <c>Kinds/</c> makes each; <see cref="CUiKinds"/> lists them.
/// </summary>
public sealed record CUiKind(string Name, EUiKindFamily Family, CUiSchema Schema) : CUiEntry(Name)
{
	/// <summary>For an element: the <c>.gui</c> keywords its declaration may have, written small (section 10.3).</summary>
	public IReadOnlyList<string> GuiKeywords { get; init; } = Array.Empty<string>();

	/// <summary>The class a screen holds for it, for the reference.</summary>
	public string ScreenClass { get; init; } = "";

	public bool TakesNodes => Schema.TakesNodes;

	public bool IsElement => Family == EUiKindFamily.Element;
}
