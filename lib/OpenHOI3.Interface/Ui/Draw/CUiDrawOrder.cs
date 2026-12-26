using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// The order a window's nodes are drawn and hit in (<c>docs/mechanics/uilanguage.md</c>, section 16): the file's, a later
/// node over an earlier one, for drawing and for the pointer alike; <c>order</c> on a node moves it among its siblings
/// (a stable sort by it, nought where not given). Only what layout laid out is drawn.
/// </summary>
public static class CUiDrawOrder
{
	/// <summary>Each laid box's children in the order drawn.</summary>
	public static IEnumerable<CUiBox> Children(CUiBox box, CUiTree tree) =>
		box.Children.OrderBy(child => child.Node >= 0 && tree.Nodes[child.Node].Props.Get("order") is { } order ? order.Number : 0);

	/// <summary>Every laid box, a parent before its children, in the order drawn.</summary>
	public static IEnumerable<CUiBox> Walk(CUiBox root, CUiTree tree)
	{
		yield return root;
		foreach (CUiBox child in Children(root, tree))
		{
			foreach (CUiBox under in Walk(child, tree))
			{
				yield return under;
			}
		}
	}
}
