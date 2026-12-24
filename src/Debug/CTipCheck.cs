using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Ui;

namespace OpenHOI3.Debug;

/// <summary>
/// What a script's <c>tips</c>, <c>cuts</c> and <c>small</c> write in the log of what is on screen, for whoever words a mod's tooltips: every
/// key, icon and part to press that says nothing under the pointer - with the words it has -, every key that is off with what
/// it says, and every text drawn cut, with where it stands; and its <c>small</c>, every text drawn smaller than its style asks.
/// </summary>
public static class CTipCheck
{
	/// <summary>A line for each element of a name in a window that says nothing in a tooltip, or is off, those alike counted together.</summary>
	public static IEnumerable<string> Silent(Node host, CTooltips tooltips)
	{
		var said = new List<string>();
		Walk(host.GetTree().Root, node =>
		{
			switch (node)
			{
				case CGuiButton button when tooltips.Words(button) is var words && (words.Length == 0 || button.IsOff):
					said.Add($"{(button.IsCheckbox ? "checkbox" : "button")} {PathOf(button)}{(button.IsOff ? " OFF" : "")} words '{CColouredText.Strip(button.CaptionText)}'"
						+ (words.Length == 0 ? "" : $" says '{CColouredText.Strip(words).Replace("\n", "\\n")}'"));
					break;
				case CGuiIcon icon when tooltips.Words(icon) is "":
					said.Add($"icon {PathOf(icon)}");
					break;
				case CUiSurface surface:
					said.AddRange(surface.SilentKeys().Select(key => $"key {surface.WindowName}/{key}"));
					break;
			}
		});
		return said.GroupBy(line => line).Select(same => same.Key + (same.Count() > 1 ? $" x{same.Count()}" : "")).OrderBy(line => line, System.StringComparer.Ordinal);
	}

	/// <summary>Every text drawn cut on screen and the middle of what is seen of it, in the order the windows were made.</summary>
	public static List<(string Whole, Vector2 At)> Cut(Node host)
	{
		var cut = new List<(string, Vector2)>();
		Rect2 screen = host.GetViewport().GetVisibleRect();
		Walk(host.GetTree().Root, node =>
		{
			if (node is CUiSurface surface)
			{
				cut.AddRange(surface.CutWords().Where(words => screen.HasPoint(words.At)));
			}
		});
		return cut;
	}

	/// <summary>Every text on screen drawn smaller than its style asks, in the order the windows were made.</summary>
	public static List<(string Words, double Drawn, double Asked, Vector2 At)> Small(Node host)
	{
		var small = new List<(string, double, double, Vector2)>();
		Rect2 screen = host.GetViewport().GetVisibleRect();
		Walk(host.GetTree().Root, node =>
		{
			if (node is CUiSurface surface)
			{
				small.AddRange(surface.SmallWords().Where(words => screen.HasPoint(words.At)));
			}
		});
		return small;
	}

	private static string PathOf(CGuiObject element)
	{
		for (Node? node = element.GetParent(); node is not null; node = node.GetParent())
		{
			if (node is CGuiWindow { GuiType.Name: { Length: > 0 } name })
			{
				return name + "/" + element.GuiType?.Name;
			}
		}
		return "/" + element.GuiType?.Name;
	}

	private static void Walk(Node node, System.Action<Node> seen)
	{
		if (node is CanvasItem { Visible: false } or CanvasLayer { Visible: false })
		{
			return;
		}
		seen(node);
		foreach (Node child in node.GetChildren())
		{
			Walk(child, seen);
		}
	}
}
