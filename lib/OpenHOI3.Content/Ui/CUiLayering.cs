using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// Merges every layer's files by name, not by file (<c>docs/mechanics/uilanguage.md</c>, section 6): a definition is
/// taken from the frontmost layer that has one of its kind and name, whichever file it stands in; two of one kind and
/// name in one layer, the first is taken and the second reported; every layer's patches apply, the rearmost's first.
/// A file that requires a capability this engine lacks is read as if its windows, styles, templates, patches and
/// markers were not there, so a layer behind it may still give them.
/// </summary>
public static class CUiLayering
{
	/// <param name="files">Every file read, each with its layer; within a layer, in the order read.</param>
	public static CUiSet Merge(IReadOnlyList<CUiFile> files, CUiRegistry registry, Action<string> problem)
	{
		List<CUiFile> ordered = files.OrderBy(file => file.Layer).ToList();     // stable: one layer's keep their order
		var set = new CUiSet(registry, ordered);
		foreach (IGrouping<int, CUiFile> layer in ordered.GroupBy(file => file.Layer))
		{
			List<CUiFile> layerFiles = layer.ToList();
			Take(set.Themes, layerFiles.SelectMany(file => file.Themes), problem);
			Take(set.Densities, layerFiles.SelectMany(file => file.Densities), problem);
			Take(set.Styles, layerFiles.Where(file => !file.LeftOut).SelectMany(file => file.Styles), problem);
			Take(set.Columns, layerFiles.SelectMany(file => file.Columns), problem);
			Take(set.Templates, layerFiles.Where(file => !file.LeftOut).SelectMany(file => file.Templates), problem);
			List<CUiWindow> windows = layerFiles.Where(file => !file.LeftOut).SelectMany(file => file.Windows).ToList();
			Take(set.Windows, windows.Where(window => window.Theme.Length == 0), problem);
			TakeThemed(set.ThemeWindows, windows, window => window.Theme, problem);
			Take(set.Materials, layerFiles.SelectMany(file => file.Materials), problem);
			Take(set.Effects, layerFiles.SelectMany(file => file.Effects), problem);
			Take(set.Animations, layerFiles.SelectMany(file => file.Animations), problem);
			List<CUiMarker> markers = layerFiles.Where(file => !file.LeftOut).SelectMany(file => file.Markers).ToList();
			Take(set.Markers, markers.Where(marker => marker.Theme.Length == 0), problem);
			TakeThemed(set.ThemeMarkers, markers, marker => marker.Theme, problem);
			var canvases = new Dictionary<string, CUiCanvas>(StringComparer.OrdinalIgnoreCase);
			Take(canvases, layerFiles.SelectMany(file => file.Canvases), problem);
			set.Canvas ??= canvases.Values.FirstOrDefault();
			foreach (CUiFile file in layerFiles)
			{
				set.Masks.UnionWith(file.Masks);
			}
		}
		foreach (CUiFile file in ordered.AsEnumerable().Reverse().GroupBy(file => file.Layer).SelectMany(layer => layer.Reverse()))
		{
			if (!file.LeftOut)
			{
				set.Patches.AddRange(file.Patches);
			}
		}
		set.DefaultTheme = DefaultTheme(set, ordered, problem);
		return set;
	}

	/// <summary>One layer's definitions of a kind that a theme has whole for itself, each under its theme's name.</summary>
	private static void TakeThemed<T>(Dictionary<string, Dictionary<string, T>> taken, IEnumerable<T> layer, Func<T, string> themeOf, Action<string> problem)
		where T : CUiDeclaration
	{
		foreach (IGrouping<string, T> theme in layer.Where(declaration => themeOf(declaration).Length > 0).GroupBy(themeOf, StringComparer.OrdinalIgnoreCase))
		{
			if (!taken.TryGetValue(theme.Key, out Dictionary<string, T>? own))
			{
				taken[theme.Key] = own = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
			}
			Take(own, theme, problem);
		}
	}

	/// <summary>One layer's definitions of a kind: the first of a name taken, unless a layer in front gave one.</summary>
	private static void Take<T>(Dictionary<string, T> taken, IEnumerable<T> layer, Action<string> problem) where T : CUiDeclaration
	{
		var first = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
		foreach (T declaration in layer)
		{
			if (first.TryGetValue(declaration.Name, out T? earlier))
			{
				problem(CDiagnostics.Located(declaration.File, declaration.Line,
					$"a second {declaration.Keyword} called {declaration.Name} in one layer; the first, at " +
					$"{CDiagnostics.Located(earlier.File, earlier.Line, "").TrimEnd(':', ' ')}, is taken"));
				continue;
			}
			first[declaration.Name] = declaration;
			taken.TryAdd(declaration.Name, declaration);
		}
	}

	/// <summary>
	/// The theme taken where the player has chosen none (section 8.2): the one that says <c>default = yes</c>; where none
	/// does, the first declared in the rearmost layer that declares any. Two that say it: the frontmost is taken.
	/// </summary>
	private static CUiTheme? DefaultTheme(CUiSet set, List<CUiFile> ordered, Action<string> problem)
	{
		List<CUiTheme> saying = set.Themes.Values.Where(theme => theme.IsDefault).OrderBy(theme => theme.Layer).ToList();
		foreach (CUiTheme other in saying.Skip(1))
		{
			problem(CDiagnostics.Located(other.File, other.Line,
				$"theme {other.Name} says it is the default, as {saying[0].Name} does; {saying[0].Name} is taken"));
		}
		if (saying.Count > 0)
		{
			return saying[0];
		}
		CUiFile? rearmost = ordered.LastOrDefault(file => file.Themes.Count > 0);
		if (rearmost is null)
		{
			return null;
		}
		CUiTheme first = ordered.Where(file => file.Layer == rearmost.Layer).SelectMany(file => file.Themes).First();
		return set.Themes.GetValueOrDefault(first.Name);
	}
}
