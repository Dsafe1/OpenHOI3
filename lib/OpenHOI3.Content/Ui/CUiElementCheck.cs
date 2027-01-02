using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A declared window against its <c>.gui</c> declaration (<c>docs/mechanics/uilanguage.md</c>, sections 11.1 and 20.1).
/// The window must be one of the files'; every element placed - in its tree, in the templates it uses, in its patches,
/// which are its variants - must be a child of its type's of that name and of its kind, or the window fails; every
/// name of its type's that nothing places and <c>omit</c> does not list is reported by name.
/// </summary>
public static class CUiElementCheck
{
	public static void Check(CUiSet set, CGuiTypes gui, Action<string> problem)
	{
		foreach (CUiWindow window in set.EveryWindow)
		{
			CGuiWindowType? type = TypeOf(gui, window);
			if (type is null && set.Registry.OwnWindows.ContainsKey(window.Name))
			{
				// The engine's own (11.9): of no file, and with no element of one.
				foreach ((CUiNode node, string name) in Elements(window.Content, set, NoParams, new HashSet<CUiTemplate>()))
				{
					window.Faults.Add($"line {node.Line}: {CUiValueReader.Article(node.Kind.Name)} called {name}: {window.Name} is the engine's own and holds no element");
				}
				continue;
			}
			if (type is null)
			{
				window.Faults.Add($"no window of the .gui files is called {window.Window}" +
					(window.Within.Length > 0 ? $" inside {window.Within}" : ""));
				continue;
			}
			var placed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			IEnumerable<CUiNode> patched = set.Patches.Where(patch => window.Theme.Length == 0 && !patch.OnTemplate && window.Is(patch.Name))
				.SelectMany(patch => patch.Ops).SelectMany(op => op.Nodes);
			foreach ((CUiNode node, string name) in Elements(window.Content.Concat(patched).ToList(), set, NoParams, new HashSet<CUiTemplate>()))
			{
				placed.Add(name);
				// A screen's place is a positionType, which the files declare at the top level and not in a window.
				if (node.Kind.GuiKeywords.Contains("positiontype"))
				{
					// Or an icon of the window's own that is there only to say where: the battle window's left_pos. Or a window of the files
					// at the top level that the screen puts in this one, at a place of its name: the mark on a save's row.
					if (gui.FindPosition(name) is null && type.Find<CGuiType>(name) is not CGuiIconType && gui.FindWindow(name) is null)
					{
						window.Faults.Add($"line {node.Line}: a place called {name}, which no positionType or top windowType of the .gui files is, nor an iconType of the window's");
					}
					continue;
				}
				if (type.Find<CGuiType>(name) is not { } element)
				{
					// A window of the files at the top level that the screen puts in this one: placed, not built here.
					if (node.Kind.Name == "window" && gui.FindWindow(name) is not null)
					{
						set.PutIn.Add($"{window.Window}/{name}");
						continue;
					}
					window.Faults.Add($"line {node.Line}: {CUiValueReader.Article(node.Kind.Name)} called {name}, which window {window.Window}'s .gui " +
						"declaration does not have");
					continue;
				}
				if (node.Kind.Name == "window" && set.FindWindow(name, window.Window) is { } inner && (inner.Props.Has("enter") || inner.Props.Has("leave")))
				{
					set.PutIn.Add($"{window.Window}/{name}");       // it comes and goes by itself: drawn by a surface of its own (11.2)
				}
				if (!node.Kind.GuiKeywords.Contains(element.Keyword.ToLowerInvariant()))
				{
					window.Faults.Add($"line {node.Line}: {name} is a {element.Keyword} in the .gui files, not {CUiValueReader.Article(node.Kind.Name)}" +
						(KindOf(set.Registry, element.Keyword) is { } right ? $"; write `{right} = {{ name = \"{name}\" }}`" : ""));
				}
			}
			foreach (string omitted in window.Omit)
			{
				if (type.Find<CGuiType>(omitted) is null)
				{
					problem(CDiagnostics.Located(window.File, window.Line,
						$"window {window.Name} omits {omitted}, which its .gui declaration does not have"));
				}
			}
			var omit = new HashSet<string>(window.Omit, StringComparer.OrdinalIgnoreCase);
			List<string> loose = type.Children.Select(child => child.Name)
				.Where(name => name.Length > 0 && !placed.Contains(name) && !omit.Contains(name))
				.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
			if (loose.Count > 0 && window.Theme.Length == 0)
			{
				problem(CDiagnostics.Located(window.File, window.Line,
					$"window {window.Name} neither places nor omits {string.Join(", ", loose)}: they are not built"));
			}
		}
	}

	private static readonly IReadOnlyDictionary<string, string> NoParams = new Dictionary<string, string>();

	/// <summary>
	/// The window of the <c>.gui</c> files a declaration is: where it names a parent, the one inside it, or a row its screen
	/// makes there, whose type stands by itself; else the one of its name at the top level or inside any.
	/// </summary>
	public static CGuiWindowType? TypeOf(CGuiTypes gui, CUiWindow window)
	{
		if (window.Within.Length > 0)
		{
			return Anywhere(gui, window.Within) is { } parent ? Inside(parent, window.Window) ?? gui.FindWindow(window.Window) : null;
		}
		return Anywhere(gui, window.Window);
	}

	private static CGuiWindowType? Anywhere(CGuiTypes gui, string name) => gui.FindWindow(name)
		?? gui.All.OfType<CGuiWindowType>().Select(top => Inside(top, name)).FirstOrDefault(found => found is not null);

	private static CGuiWindowType? Inside(CGuiWindowType parent, string name)
	{
		foreach (CGuiWindowType child in parent.Children.OfType<CGuiWindowType>())
		{
			if (child.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
			{
				return child;
			}
			if (Inside(child, name) is { } deeper)
			{
				return deeper;
			}
		}
		return null;
	}

	/// <summary>The kind of node a <c>.gui</c> keyword is, for a report's suggestion.</summary>
	private static string? KindOf(CUiRegistry registry, string keyword) =>
		registry.Kinds.Values.FirstOrDefault(kind => kind.GuiKeywords.Contains(keyword.ToLowerInvariant()))?.Name;

	/// <summary>
	/// Every element of a tree, with its name - inside the templates it uses too, their parameters replaced by what the
	/// use gives - each template once along a path.
	/// </summary>
	private static IEnumerable<(CUiNode Node, string Name)> Elements(IReadOnlyList<CUiNode> roots, CUiSet set,
		IReadOnlyDictionary<string, string> parameters, HashSet<CUiTemplate> open, IReadOnlySet<string>? filled = null)
	{
		foreach (CUiNode node in CUiNode.WalkAll(roots, filled))
		{
			if (node.IsElement && node.Props.Get("name") is { } name)
			{
				string text = name.Form == EUiValueForm.Param ? Substitute(name.Text, parameters) : name.Text;
				if (text.Length > 0 && !text.Contains('$'))
				{
					yield return (node, text);
				}
			}
			if (node.Kind.Name == "use" && set.Templates.TryGetValue(node.Template, out CUiTemplate? template) && open.Add(template))
			{
				var given = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
				foreach (CUiParam param in template.Parameters)
				{
					if (param.Default is { } fallback)
					{
						given[param.Name] = fallback.Text;
					}
				}
				foreach (CUiProp prop in node.Props.All.Where(prop => prop.Unchecked))
				{
					given[prop.Key] = prop.Value.Form == EUiValueForm.Param ? Substitute(prop.Value.Text, parameters) : prop.Value.Text;
				}
				var fills = new HashSet<string>(node.Props.All.Where(prop => prop.Value.Form == EUiValueForm.Nodes).Select(prop => prop.Key),
					StringComparer.OrdinalIgnoreCase);
				foreach ((CUiNode inner, string innerName) in Elements(template.Content, set, given, open, fills))
				{
					yield return (inner, innerName);
				}
				open.Remove(template);
			}
		}
	}

	private static string Substitute(string text, IReadOnlyDictionary<string, string> parameters)
	{
		foreach ((string name, string value) in parameters)
		{
			text = text.Replace("$" + name + "$", value, StringComparison.OrdinalIgnoreCase);
		}
		return text;
	}
}
