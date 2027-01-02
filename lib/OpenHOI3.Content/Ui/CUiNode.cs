using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A node of a declared tree (<c>docs/mechanics/uilanguage.md</c>, section 10): its kind, its keys as read, its children
/// in the order written, and where it was written. A container's <c>block = name</c> and a hole's name are
/// <see cref="BlockName"/>; a <c>use</c>'s fillings are its keys of that name, blocks of nodes.
/// </summary>
public sealed class CUiNode
{
	public CUiNode(CUiKind kind, CUiProps props, IReadOnlyList<CUiNode> children, string file, int line)
	{
		Kind = kind;
		Props = props;
		Children = children;
		File = file;
		Line = line;
	}

	public CUiKind Kind { get; }

	public CUiProps Props { get; }

	public IReadOnlyList<CUiNode> Children { get; }

	public string File { get; }

	public int Line { get; }

	/// <summary>Its <c>name</c>: an element's is the original's; a part's only where something refers to it.</summary>
	public string Name => Props.Text("name");

	/// <summary>The name a patch or a <c>use</c> knows it by: a container's <c>block</c>, or a hole's <c>name</c>.</summary>
	public string BlockName => Kind.Family == EUiKindFamily.Hole ? Name : Props.Text("block");

	public bool IsElement => Kind.Family == EUiKindFamily.Element;

	/// <summary>For a <c>use</c>: the template it names.</summary>
	public string Template => Props.Text("template");

	/// <summary>Every node under this one, this one first, depth first in the order written; a use's fillings with them.</summary>
	/// <param name="filled">The holes a <c>use</c> fills, whose own default is then not there.</param>
	public IEnumerable<CUiNode> Walk(IReadOnlySet<string>? filled = null)
	{
		yield return this;
		if (filled is not null && Kind.Family == EUiKindFamily.Hole && filled.Contains(Name))
		{
			yield break;
		}
		foreach (CUiNode child in Children)
		{
			foreach (CUiNode under in child.Walk(filled))
			{
				yield return under;
			}
		}
		foreach (CUiProp prop in Props.All)
		{
			if (prop.Value.Form != EUiValueForm.Nodes)
			{
				continue;
			}
			foreach (CUiNode given in prop.Value.Nodes)
			{
				foreach (CUiNode under in given.Walk(filled))
				{
					yield return under;
				}
			}
		}
	}

	public override string ToString() => Name.Length > 0 ? $"{Kind.Name} {Name}" : Kind.Name;

	/// <summary>Every node of these trees, depth first.</summary>
	public static IEnumerable<CUiNode> WalkAll(IEnumerable<CUiNode> roots, IReadOnlySet<string>? filled = null)
	{
		foreach (CUiNode root in roots)
		{
			foreach (CUiNode node in root.Walk(filled))
			{
				yield return node;
			}
		}
	}

	internal static readonly IReadOnlyList<CUiNode> None = Array.Empty<CUiNode>();
}
