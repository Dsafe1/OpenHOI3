using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Conditions;

namespace OpenHOI3.Interface.Ui.Tree;

/// <summary>
/// A node of a window's tree once built (<c>docs/mechanics/uilanguage.md</c>, sections 10, 12 and 13.2): its templates
/// instantiated, its parameters replaced, every patch that holds applied. Its <c>when</c>s are kept as data and asked as
/// the conditions change: **a <c>when</c> of conditions alone says whether the node is there; one that also holds keys
/// sets them while it holds and leaves the node there either way** (13.2's badge turned on end for one frame). A hole a
/// template's use filled stays a node of its own, which draws nothing and whose children are laid out as its parent's,
/// so that a patch can still name its block.
/// </summary>
public sealed class CUiTreeNode
{
	public CUiTreeNode(CUiKind kind, CUiProps props, string file, int line, IReadOnlyList<CUiWhen> whens)
	{
		Kind = kind;
		Props = props;
		File = file;
		Line = line;
		Whens = whens;
	}

	/// <summary>Its place among the tree's nodes, depth first, from nought: what the surface, the hits and the draw list name it by.</summary>
	public int Id { get; internal set; }

	public CUiKind Kind { get; internal set; }

	public CUiProps Props { get; internal set; }

	public List<CUiTreeNode> Children { get; } = new();

	public CUiTreeNode? Parent { get; internal set; }

	public string File { get; }

	public int Line { get; }

	public IReadOnlyList<CUiWhen> Whens { get; internal set; }

	/// <summary>The template it came from, where a use made it: for the inspector.</summary>
	public string Template { get; internal set; } = "";

	/// <summary>The window whose declaration placed it: an element's type.</summary>
	public string Window { get; internal set; } = "";

	/// <summary>
	/// The entry of an <c>each</c> it was made for (section 13.3), by the list and the entry's key, one inside another after it;
	/// empty for a node no <c>each</c> repeats. A name inside an entry is that entry's own.
	/// </summary>
	public string Entry { get; internal set; } = "";

	/// <summary>The theme's ground it stands on (section 8.6), by <see cref="CUiGrounds"/>; empty for what its window stands on.</summary>
	public string Ground { get; set; } = "";

	/// <summary>Whether its screen made it and put it at a place, so that no declaration names it (section 11.4).</summary>
	public bool IsPlaced { get; internal set; }

	/// <summary>How far from its place's point its screen says it stands, in the files' pixels.</summary>
	public (double X, double Y)? Offset { get; internal set; }

	/// <summary>Whether a patch hid it, or a variant does not place it (section 11.5): an element stays made and is hidden.</summary>
	public bool Hidden { get; internal set; }

	public string Name => Props.Text("name");

	/// <summary>The name a patch knows it by: a container's <c>block</c>, or a hole's name.</summary>
	public string BlockName => Kind.Family == EUiKindFamily.Hole ? Name : Props.Text("block");

	public bool IsElement => Kind.Family == EUiKindFamily.Element;

	public bool IsHole => Kind.Family == EUiKindFamily.Hole;

	public bool IsContainer => Kind.Family == EUiKindFamily.Container;

	/// <summary>Whether something names it: its name or its block's name.</summary>
	public bool Answers(string name) =>
		name.Length > 0 && (Name.Equals(name, StringComparison.OrdinalIgnoreCase) || BlockName.Equals(name, StringComparison.OrdinalIgnoreCase));

	/// <summary>Whether another node, of a tree built under another look, was made from the same line for the same entry and has its name.</summary>
	public bool IsDeclaredAs(CUiTreeNode other) => Line == other.Line && Kind.Name == other.Kind.Name && File == other.File && Window == other.Window
		&& Name.Equals(other.Name, StringComparison.OrdinalIgnoreCase) && Entry.Equals(other.Entry, StringComparison.OrdinalIgnoreCase);

	/// <summary>Whether it is there under these conditions: not hidden, and every <c>when</c> of conditions alone holding.</summary>
	public bool IsPresent(IUiConditions conditions)
	{
		if (Hidden)
		{
			return false;
		}
		foreach (CUiWhen when in Whens)
		{
			if (when.Sets.Count == 0 && !CUiConditionEval.Holds(when, new CUiNodeConditions(conditions, EmptyStates, Name, Window)))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>Whether it takes a place at all under these conditions: present, and not said to be away (<c>shown = no</c>, its own or a <c>when</c>'s).</summary>
	public bool IsPlacedNow(IUiConditions conditions) =>
		IsPresent(conditions) && EffectiveProps(conditions).Get("shown") is not { Form: EUiValueForm.Bool, Number: 0 };

	/// <summary>Its keys under these conditions: each <c>when</c> that holds and sets keys laid over them, in the order written.</summary>
	public CUiProps EffectiveProps(IUiConditions? conditions, IReadOnlySet<string>? states = null)
	{
		if (conditions is null || Whens.All(when => when.Sets.Count == 0))
		{
			return Props;
		}
		var props = Props.All.Where(prop => prop.Key != "when").ToList();
		foreach (CUiWhen when in Whens)
		{
			if (when.Sets.Count > 0 && CUiConditionEval.Holds(when, new CUiNodeConditions(conditions, states ?? EmptyStates, Name, Window)))
			{
				foreach (CUiProp set in when.Sets.All)
				{
					props.RemoveAll(prop => prop.Key.Equals(set.Key, StringComparison.OrdinalIgnoreCase));
					props.Add(set);
				}
			}
		}
		return new CUiProps(props);
	}

	/// <summary>This node and every node under it, depth first in the order drawn.</summary>
	public IEnumerable<CUiTreeNode> Walk()
	{
		yield return this;
		foreach (CUiTreeNode child in Children)
		{
			foreach (CUiTreeNode under in child.Walk())
			{
				yield return under;
			}
		}
	}

	/// <summary>Its children as layout places them: a hole's spliced in where it stands.</summary>
	public IEnumerable<CUiTreeNode> Laid()
	{
		foreach (CUiTreeNode child in Children)
		{
			if (child.IsHole)
			{
				foreach (CUiTreeNode inner in child.Laid())
				{
					yield return inner;
				}
				continue;
			}
			yield return child;
		}
	}

	public override string ToString() => Name.Length > 0 ? $"{Kind.Name} {Name}" : BlockName.Length > 0 ? $"{Kind.Name} [{BlockName}]" : Kind.Name;

	internal static readonly IReadOnlySet<string> EmptyStates = new HashSet<string>();
}
