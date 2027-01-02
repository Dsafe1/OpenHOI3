using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Interface.Ui.Tokens;

/// <summary>
/// One context of an axis of the look (<c>docs/mechanics/uilanguage.md</c>, section 8.3): a theme, a density. A name; a
/// block of token overrides; for an axis with parents, its parent; and the contexts of later axes given inside it - a
/// theme's own densities - for what they change under it alone. Nothing here knows which axis it is of.
/// </summary>
public sealed class CUiAxisContext
{
	public CUiAxisContext(string axis, string name, CUiTokens tokens, CUiDeclaration? declaration)
	{
		Axis = axis;
		Name = name;
		Tokens = tokens;
		Declaration = declaration;
	}

	public string Axis { get; }

	public string Name { get; }

	public CUiTokens Tokens { get; }

	/// <summary>The theme or density it was read from; null for an implicit one, the density <c>default</c>.</summary>
	public CUiDeclaration? Declaration { get; }

	/// <summary>The context it inherits from; empty for a root.</summary>
	public string Parent { get; init; } = "";

	/// <summary>Whether a circle of parents was cut here: its parent is not followed (section 8.2).</summary>
	public bool ParentCut { get; init; }

	public bool IsDefault { get; init; }

	/// <summary>Contexts of later axes given inside this one, by axis, then by name.</summary>
	public Dictionary<string, Dictionary<string, CUiAxisContext>> Nested { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>A density's <c>below</c>: it is had by itself on a narrower canvas (section 18).</summary>
	public CUiValue? Below { get; init; }

	/// <summary>Whether it may be chosen; if not it is had by its <see cref="Below"/> alone.</summary>
	public bool Offered { get; init; } = true;

	/// <summary>What the inspector and a report call where a token came from: <c>theme black_ice</c>.</summary>
	public string Label => Declaration is null ? $"{Axis} {Name}" : $"{Declaration.Keyword} {Name}";

	public override string ToString() => Label;
}
