using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Godot;
using OpenHOI3.Gui;

namespace OpenHOI3.Debug;

/// <summary>
/// Every element on the screen written into a file, a line each (<c>--click=drawn:path</c>): whether it shows, where it stands and how large, turned and tinted,
/// what picture it draws and whether a declared window draws in its stead. Two of one run are set side by side: what lives on over a change of theme
/// must be again as it was once that theme is back (<c>docs/mechanics/uilanguage.md</c>, section 8.4). Nodes the engine named itself are told by their
/// kind and their place among their like, for those are made anew.
/// </summary>
public static class CDrawnLog
{
	public static void Write(Node root, string path)
	{
		var into = new StringBuilder();
		Add(into, root, "");
		File.WriteAllText(path, into.ToString());
		GD.Print($"--click: drawn {path}");
	}

	private static void Add(StringBuilder into, Node node, string within)
	{
		var like = new Dictionary<string, int>();
		foreach (Node child in node.GetChildren(true))
		{
			string name = child.Name.ToString();
			string kind = name.StartsWith('@') ? child.GetType().Name : name;
			int place = like[kind] = like.GetValueOrDefault(kind) + 1;
			string path = within + "/" + kind + (place > 1 ? "#" + place : "");
			if (child is Control control)
			{
				Rect2 rect = control.GetGlobalRect();
				into.Append(path).Append('\t').Append(control.IsVisibleInTree() ? "shown" : control.Visible ? "within" : "hidden")
					.Append(FormattableString.Invariant($"\t{rect.Position.X:0.#} {rect.Position.Y:0.#} {rect.Size.X:0.#} {rect.Size.Y:0.#}"))
					.Append(FormattableString.Invariant($"\tturned {control.Rotation:0.###} scale {control.Scale.X:0.##} {control.Scale.Y:0.##}"))
					.Append('\t').Append(control.Modulate.ToHtml()).Append(' ').Append(control.SelfModulate.ToHtml())
					.Append(control is CGuiObject { IsBare: true } || control.HasMeta(CGuiObject.BareMeta) ? "\tbare" : "\town");
				if (control is TextureRect picture)
				{
					into.Append("\tpicture ").Append(picture.Texture?.GetInstanceId() ?? 0);
				}
				if (control.Material is { } material)
				{
					into.Append("\tthrough ").Append(material is ShaderMaterial { Shader: { } shader } ? shader.GetInstanceId() : 0);
				}
				into.Append('\n');
			}
			Add(into, child, path);
		}
	}
}
