using System;
using System.Collections.Generic;
using System.Globalization;

namespace OpenHOI3.Content.Ui.Values;

/// <summary>
/// A value as a file wrote it, typed by its key's schema (<c>docs/mechanics/uilanguage.md</c>, section 7): a figure, a
/// colour, a word, a text, a token, an expression's tree, a binding, a list, a block of keys or of nodes. Nothing is
/// resolved here: tokens, expressions and bindings are <c>Interface/Ui</c>'s to follow, once every layer is merged.
/// </summary>
public sealed class CUiValue
{
	public EUiValueForm Form { get; init; }

	/// <summary>A <see cref="EUiValueForm.Number"/>'s or a <see cref="EUiValueForm.Percent"/>'s figure; a bool's 1 or 0.</summary>
	public double Number { get; init; }

	public CUiColour Colour { get; init; }

	/// <summary>A word, a text or a name; an expression's, a binding's or a parameter's text as written.</summary>
	public string Text { get; init; } = "";

	public CUiTokenRef? Token { get; init; }

	public CUiExpr? Expression { get; init; }

	/// <summary>A text's or a binding's bindings, outermost first (section 13.3).</summary>
	public IReadOnlyList<CUiBinding> Bindings { get; init; } = Array.Empty<CUiBinding>();

	/// <summary>A list's items, a pair's two figures, edges' one, two or four.</summary>
	public IReadOnlyList<CUiValue> Items { get; init; } = Array.Empty<CUiValue>();

	/// <summary>A block's keys, read by its schema.</summary>
	public CUiProps? Block { get; init; }

	/// <summary>A block's nodes: what a node holds, a hole's filling, a patch's new block.</summary>
	public IReadOnlyList<CUiNode> Nodes { get; init; } = Array.Empty<CUiNode>();

	/// <summary>The line of the file it was written on.</summary>
	public int Line { get; init; }

	public bool IsTrue => Form == EUiValueForm.Bool && Number != 0;

	/// <summary>
	/// Edges as their four, upper, right, lower, left (section 7): one figure is all four; two are upper-and-lower and
	/// sides; four are each. Null for anything else.
	/// </summary>
	public CUiValue[]? Edges()
	{
		if (Form != EUiValueForm.List)
		{
			return new[] { this, this, this, this };
		}
		return Items.Count switch
		{
			1 => new[] { Items[0], Items[0], Items[0], Items[0] },
			2 => new[] { Items[0], Items[1], Items[0], Items[1] },
			4 => new[] { Items[0], Items[1], Items[2], Items[3] },
			_ => null,
		};
	}

	public override string ToString() => Form switch
	{
		EUiValueForm.Number => Number.ToString(CultureInfo.InvariantCulture),
		EUiValueForm.Percent => Number.ToString(CultureInfo.InvariantCulture) + "%",
		EUiValueForm.Fill => "fill",
		EUiValueForm.Fit => "fit",
		EUiValueForm.Colour => Colour.ToString(),
		EUiValueForm.Bool => IsTrue ? "yes" : "no",
		EUiValueForm.Token => Token!.ToString(),
		EUiValueForm.List => "{ " + string.Join(" ", Items) + " }",
		EUiValueForm.Block => "{ ... }",
		EUiValueForm.Nodes => $"{{ {Nodes.Count} nodes }}",
		_ => Text,
	};
}
