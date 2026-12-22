using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui.Conditions;

namespace OpenHOI3.Interface.Ui.Tree;

/// <summary>
/// A declared window's tree as built for one look and one canvas (<c>docs/mechanics/uilanguage.md</c>, sections 11, 12
/// and 18): its root the window, holding what the declaration puts inside it. **The window's elements are the union of
/// what its declaration and every one of its patches place** (11.5), whichever patch's <c>when</c> holds now: each is
/// made once, and the variant that does not place one has it hidden - so a switch of density moves elements and never
/// frees or makes one.
/// </summary>
public sealed class CUiTree
{
	internal CUiTree(string window, CUiTreeNode root, IReadOnlySet<string> elements, List<string> unapplied)
	{
		Window = window;
		Root = root;
		Elements = elements;
		Unapplied = unapplied;
		Nodes = root.Walk().ToList();
		root.Parent = null;
		for (int i = 0; i < Nodes.Count; i++)
		{
			Nodes[i].Id = i;
			foreach (CUiTreeNode child in Nodes[i].Children)
			{
				child.Parent = Nodes[i];
			}
		}
	}

	/// <summary>A small tree of the engine's own over nodes made for it: a list's rail, its track and its thumb.</summary>
	public static CUiTree Of(string window, CUiTreeNode root) =>
		new(window, root, new HashSet<string>(StringComparer.OrdinalIgnoreCase), new List<string>());

	public string Window { get; }

	/// <summary>The window itself, of kind <c>window</c>, its own keys its declaration's.</summary>
	public CUiTreeNode Root { get; }

	/// <summary>Every node, by its <see cref="CUiTreeNode.Id"/>.</summary>
	public IReadOnlyList<CUiTreeNode> Nodes { get; }

	/// <summary>Every element name the declaration and any of its patches place, under any condition.</summary>
	public IReadOnlySet<string> Elements { get; }

	/// <summary>What a patch asked that this tree had no place for, in words: for the inspector; the reader reported it at load.</summary>
	public List<string> Unapplied { get; }

	/// <summary>Its <c>each</c>es, as many times as each stands in it (section 13.3): none, and the tree serves every window of the declaration.</summary>
	public IReadOnlyList<CUiRepeat> Repeats { get; internal init; } = Array.Empty<CUiRepeat>();

	/// <summary>Whether a list one of its <c>each</c>es repeats over is another than the tree was made from.</summary>
	public bool IsPast(Bindings.CUiEntries entries)
	{
		foreach (CUiRepeat repeat in Repeats)
		{
			if (entries.Signature(repeat.Each, repeat.Key) != repeat.Signature)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The element names this variant places and shows under these conditions.</summary>
	public HashSet<string> Placed(IUiConditions conditions)
	{
		var placed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Visit(Root);
		return placed;

		void Visit(CUiTreeNode node)
		{
			if (node != Root && !node.IsPlacedNow(conditions))
			{
				return;
			}
			if (node != Root && node.IsElement)
			{
				placed.Add(node.Name);
			}
			foreach (CUiTreeNode child in node.Children)
			{
				Visit(child);
			}
		}
	}

	/// <summary>The elements of the union this variant leaves hidden: made, and not shown.</summary>
	public IEnumerable<string> Hidden(IUiConditions conditions)
	{
		HashSet<string> placed = Placed(conditions);
		return Elements.Where(name => !placed.Contains(name));
	}

	/// <summary>The first node a name answers to - its name or its block's - depth first; null where none does.</summary>
	public CUiTreeNode? Find(string name) => Nodes.FirstOrDefault(node => node.Answers(name));
}
