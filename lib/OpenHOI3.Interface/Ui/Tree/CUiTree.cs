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

	/// <summary>Every <c>place</c> any variant has, and every window inside this one that any variant lays out in it.</summary>
	public IReadOnlySet<string> Places { get; internal init; } = new HashSet<string>();
	public IReadOnlySet<string> LaidInside { get; internal init; } = new HashSet<string>();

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

	/// <summary>
	/// Where a node of the window's tree under another look stands in this one, by the line that declares it, its name and its
	/// entry: a patch of a density's has other nodes, and what a number named there is another here, or none. -1 where this tree
	/// has it not, or has another number of them, so that which it was cannot be said.
	/// </summary>
	public int Again(CUiTree was, int node)
	{
		if (ReferenceEquals(was, this) || node < 0 || node >= was.Nodes.Count)
		{
			return node >= 0 && node < Nodes.Count ? node : -1;
		}
		CUiTreeNode sought = was.Nodes[node];
		List<CUiTreeNode> before = was.Nodes.Where(sought.IsDeclaredAs).ToList(), now = Nodes.Where(sought.IsDeclaredAs).ToList();
		return before.Count == now.Count ? now[before.IndexOf(sought)].Id : -1;
	}

	/// <summary>
	/// Whether a window of that name stands in this one under the look the tree was built for, wherever the declaration has it: in its own
	/// lines, in a template it uses or in what a patch puts there. Not one that only another theme's declaration of the window places.
	/// </summary>
	public bool HasWindow(string window) => Nodes.Any(node => node != Root && node.IsElement && node.Kind.Name == "window"
		&& node.Name.Equals(window, StringComparison.OrdinalIgnoreCase));

	/// <summary>The first node a name answers to - its name or its block's - depth first; null where none does.</summary>
	public CUiTreeNode? Find(string name) => Nodes.FirstOrDefault(node => node.Answers(name));
}
