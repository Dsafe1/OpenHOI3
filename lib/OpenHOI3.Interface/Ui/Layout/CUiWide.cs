using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// A panel made as large as the room it stands in (<c>docs/mechanics/uilanguage.md</c>, section 10.4): the container that
/// <c>widens</c>, and the <c>wide_area</c> round it - the window itself where nothing round it says it is one. While the
/// panel grows it is laid out in that room over the page, which stands as it did with the panel's place kept free; once it
/// <see cref="Covers"/> the page, nothing else of the area is laid out at all.
/// </summary>
public sealed class CUiWide
{
	private readonly HashSet<CUiTreeNode> _way = new(ReferenceEqualityComparer.Instance);

	public CUiWide(CUiTreeNode panel)
	{
		Panel = panel;
		CUiTreeNode at = panel;
		while (at.Parent is { } above)
		{
			at = above;
			_way.Add(at);
			if (at.Props.Get("wide_area")?.IsTrue == true)
			{
				break;
			}
		}
		Area = at;
	}

	public CUiTreeNode Panel { get; }

	public CUiTreeNode Area { get; }

	/// <summary>Whether it has all of its room, and the page under it is not laid out.</summary>
	public bool Covers { get; init; }

	/// <summary>How large it was in its place, which is kept so while the page is still seen.</summary>
	public (double W, double H) Kept { get; init; }

	/// <summary>Whether a node is the area or something the panel stands in inside it.</summary>
	public bool IsOnTheWay(CUiTreeNode node) => _way.Contains(node);

	/// <summary>Whether the panel lies over a node, or over where it would be: all of the area but the panel and what holds it.</summary>
	public bool Hides(CUiTreeNode node)
	{
		if (!Covers || IsOnTheWay(node))
		{
			return false;
		}
		for (CUiTreeNode? at = node; at is not null; at = at.Parent)
		{
			if (at == Panel)
			{
				return false;
			}
			if (at == Area)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether a node is a panel that can be made wide.</summary>
	public static bool Widens(CUiTreeNode node) => node.Props.Get("widens") is { } widens && !(widens.Form == Content.Ui.Values.EUiValueForm.Bool && !widens.IsTrue);

	/// <summary>The panel of a name, that of the window that asks before another's; null where there is none.</summary>
	public static CUiTreeNode? Find(IEnumerable<CUiTreeNode> panels, string name, string window = "")
	{
		List<CUiTreeNode> named = panels.Where(panel => name.Length > 0 && panel.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
		return named.FirstOrDefault(panel => panel.Window.Equals(window, StringComparison.OrdinalIgnoreCase)) ?? named.FirstOrDefault();
	}
}
