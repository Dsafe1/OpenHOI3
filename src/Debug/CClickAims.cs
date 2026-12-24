using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenHOI3.Gui;

namespace OpenHOI3.Debug;

/// <summary>
/// What a script's <c>press:</c>, <c>click:</c>, <c>rclick:</c> and <c>over:</c> name, found on screen by the interface files' own
/// names, so that a script is the same at every size of the window and under every density: <c>alert_button</c>;
/// <c>menu/save_button</c>, the one within the other however deep; <c>unit_entry/name#3</c> the third such seen, in the order they
/// stand in the tree, and <c>#-1</c> the last. A <c>key</c> of a declared window's own is found by the <c>name</c> its declaration gives it, after
/// whatever controls have the name: it is drawn on its window and is no control itself.
/// </summary>
public static class CClickAims
{
	/// <summary>The control of a name that is seen, or the window with a key of it, and where its middle is; null with the reason in the log where there is none.</summary>
	public static (Control Control, Vector2 Middle)? Find(Node host, string written)
	{
		string path = written;
		int which = 1;
		int hash = written.LastIndexOf('#');
		if (hash >= 0 && int.TryParse(written[(hash + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int asked))
		{
			which = asked;
			path = written[..hash];
		}
		string[] names = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
		var found = new List<(Control Control, Vector2 Middle)>();
		var keys = new List<(Control Control, Vector2 Middle)>();
		if (names.Length > 0)
		{
			Gather(host.GetTree().Root, names, 0, found, keys);
			found.AddRange(keys);
		}
		int at = which > 0 ? which - 1 : found.Count + which;
		if (at < 0 || at >= found.Count)
		{
			GD.Print($"--click: nothing seen is '{written}' ({found.Count} of the name).");
			return null;
		}
		return found[at];
	}

	private static void Gather(Node node, string[] names, int matched, List<(Control Control, Vector2 Middle)> found, List<(Control Control, Vector2 Middle)> keys)
	{
		if (node is CanvasItem { Visible: false } or CanvasLayer { Visible: false })
		{
			return;
		}
		if (NameOf(node).Equals(names[matched], StringComparison.OrdinalIgnoreCase))
		{
			if (matched == names.Length - 1)
			{
				if (node is Control control)
				{
					found.Add((control, Ui.CUiLeanPane.Seen(control, control.Size / 2f)));
				}
			}
			else
			{
				matched++;
			}
		}
		if (matched == names.Length - 1 && node is Ui.CUiSurface surface)
		{
			keys.AddRange(surface.KeysNamed(names[matched]).Select(middle => ((Control)surface, Ui.CUiLeanPane.Seen(surface, middle))));
		}
		foreach (Node child in node.GetChildren())
		{
			Gather(child, names, matched, found, keys);
		}
	}

	private static string NameOf(Node node) => node is CGuiObject { GuiType.Name: { Length: > 0 } name } ? name : node.Name.ToString();
}
