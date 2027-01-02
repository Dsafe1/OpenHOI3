using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Interface.Ui.Check;

/// <summary>
/// A window as the check looks at it (<c>docs/mechanics/uilanguage.md</c>, section 20.2): its tree, its boxes laid out at
/// one canvas shape and scale, and its nodes' computed styles - what the check tool makes under every theme, density and
/// shape, and what the client's <c>--uicheck</c> has from the windows actually laid out.
/// </summary>
public sealed class CUiLaidWindow
{
	public CUiLaidWindow(CUiTree tree, CUiBox root, IReadOnlyDictionary<int, CUiComputedStyle> styles, double scale = 1)
	{
		Tree = tree;
		Root = root;
		Styles = styles;
		Scale = scale;
		Boxes = CUiDrawOrder.Walk(root, tree).Where(box => box.Node >= 0).ToDictionary(box => box.Node);
	}

	public CUiTree Tree { get; }

	public CUiBox Root { get; }

	public IReadOnlyDictionary<int, CUiComputedStyle> Styles { get; }

	/// <summary>Each laid box by its node.</summary>
	public IReadOnlyDictionary<int, CUiBox> Boxes { get; }

	/// <summary>Canvas units to the screen's pixels: the canvas's stretch times the interface's scale.</summary>
	public double Scale { get; }

	public string Window => Tree.Window;

	public CUiTreeNode Node(CUiBox box) => Tree.Nodes[box.Node];
}
