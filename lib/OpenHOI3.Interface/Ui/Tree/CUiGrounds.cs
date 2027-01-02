using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Tree;

/// <summary>
/// What each node of a tree stands on (<c>docs/mechanics/uilanguage.md</c>, section 8.6). **A ground begins with the node that
/// names it, or whose style does, and is had by all that is inside it - and, in a <c>stack</c>, by all that is laid over it
/// after it where it fills the stack**: the words a window lays over a key or a row's card. The nearest is had; <c>none</c> is
/// the theme's own again. Asked once as a tree is made, and only under a theme that has grounds.
/// </summary>
public static class CUiGrounds
{
	public static void Stand(CUiTreeNode root, CUiLook look)
	{
		if (look.HasGrounds)
		{
			Stand(root, "", new CUiStyleSheet(look), new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
		}
	}

	private static void Stand(CUiTreeNode node, string on, CUiStyleSheet sheet, Dictionary<string, string> styles)
	{
		string own = Own(node, sheet, styles);
		node.Ground = own.Length > 0 ? own : on;
		string under = node.Ground;
		foreach (CUiTreeNode child in node.Children)
		{
			Stand(child, under, sheet, styles);
			if (node.Kind.Name == "stack" && Fills(child) && child.Ground != under)
			{
				under = child.Ground;
			}
		}
	}

	private static string Own(CUiTreeNode node, CUiStyleSheet sheet, Dictionary<string, string> styles)
	{
		if (node.Props.Text("stands_on") is { Length: > 0 } named)
		{
			return named;
		}
		string style = node.Props.Text("style");
		if (style.Length == 0)
		{
			return "";
		}
		if (!styles.TryGetValue(style, out string? ground))
		{
			styles[style] = ground = sheet.GroundOf(style);
		}
		return ground;
	}

	/// <summary>Whether a child covers the stack it is in: as wide and as high as it, or of no size of its own.</summary>
	private static bool Fills(CUiTreeNode child) => new[] { "width", "height" }.All(side =>
		child.Props.Get(side) is not { } length || length.Form == EUiValueForm.Fill || length is { Form: EUiValueForm.Percent, Number: >= 100 });
}
