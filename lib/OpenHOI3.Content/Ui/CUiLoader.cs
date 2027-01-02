using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Rules;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// Loads a game's interface language (<c>docs/mechanics/uilanguage.md</c>, sections 6 and 20.1): in an enhanced game
/// alone, every <c>interface/openhoi/ui/**/*.ui</c> file of every layer, the frontmost layer first and one layer's files
/// in the order of their paths; each read and checked, then merged by name, then checked as a whole - and, given the
/// <c>.gui</c> declarations, each window against its own. Each declaration that fails is then reported once with every
/// fault found. With no such folder, or in a faithful game, nothing is read and <see cref="CUiSet.None"/> is answered:
/// the base game loads as it always has.
/// </summary>
public static class CUiLoader
{
	/// <summary>The folder, in each layer, in the folder the original never opens.</summary>
	public const string Folder = "interface/openhoi/ui";

	public const string Extension = ".ui";

	/// <param name="gui">The <c>.gui</c> declarations, against which each window's elements are checked; none to leave that out.</param>
	public static CUiSet Load(CDirectorySettings directories, CGuiTypes? gui = null, Action<string>? problem = null, CUiRegistry? registry = null) =>
		Load(directories, gui, problem, registry, failures: true);

	private static CUiSet Load(CDirectorySettings directories, CGuiTypes? gui, Action<string>? problem, CUiRegistry? registry, bool failures)
	{
		problem ??= CDiagnostics.Problem;
		registry ??= CUiRegistry.Standard;
		if (!CRulesReader.IsEnhanced(directories))
		{
			return CUiSet.None;
		}
		var files = new List<CUiFile>();
		int layer = 0;
		foreach (string folder in directories.LayerFolders(Folder))
		{
			if (Directory.Exists(folder) && directories.MayList(layer, Folder))
			{
				IEnumerable<string> paths = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
					.Where(path => path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
					.OrderBy(path => Path.GetRelativePath(folder, path).Replace('\\', '/'), StringComparer.Ordinal);
				foreach (string path in paths)
				{
					files.Add(CUiReader.ReadFile(path, directories.Relative(path), layer, registry, problem));
				}
			}
			layer++;
		}
		return files.Count == 0 ? CUiSet.None : Build(files, registry, gui, problem, failures);
	}

	/// <summary>
	/// The files read before the <c>.gui</c> declarations are there to check them against, for a loading screen: merged and checked by themselves, what is wrong
	/// with them kept in <paramref name="found"/> for <see cref="Finish"/> to say.
	/// </summary>
	public static CUiSet LoadEarly(CDirectorySettings directories, List<string> found) => Load(directories, null, found.Add, null, failures: false);

	/// <summary>What <see cref="LoadEarly"/> read made what <see cref="Load"/> answers, nothing of it read or kept twice: checked against the declarations, all that was found said. Once for a set.</summary>
	public static CUiSet Finish(CUiSet early, IEnumerable<string> found, CGuiTypes gui, Action<string>? problem = null)
	{
		problem ??= CDiagnostics.Problem;
		foreach (string one in found)
		{
			problem(one);
		}
		if (!early.IsEmpty)
		{
			CUiElementCheck.Check(early, gui, problem);
			ReportFailures(early, problem);
		}
		return early;
	}

	/// <summary>
	/// The texts of fake layers, the frontmost first, each a list of files and their texts: what the tests load, with
	/// every step the client's.
	/// </summary>
	public static CUiSet FromTexts(IReadOnlyList<IReadOnlyList<(string File, string Text)>> layers, Action<string> problem,
		CGuiTypes? gui = null, CUiRegistry? registry = null)
	{
		registry ??= CUiRegistry.Standard;
		var files = new List<CUiFile>();
		for (int layer = 0; layer < layers.Count; layer++)
		{
			foreach ((string file, string text) in layers[layer])
			{
				files.Add(CUiReader.Read(text, file, layer, registry, problem));
			}
		}
		return Build(files, registry, gui, problem);
	}

	/// <summary>Files read, merged, checked as a whole and against the <c>.gui</c> declarations, and each failure reported once.</summary>
	/// <param name="failures">Whether the declarations that fail are reported now, rather than once more of them is checked (<see cref="Finish"/>).</param>
	public static CUiSet Build(IReadOnlyList<CUiFile> files, CUiRegistry registry, CGuiTypes? gui, Action<string> problem, bool failures = true)
	{
		CUiSet set = CUiLayering.Merge(files, registry, problem);
		CUiCrossCheck.Check(set, problem);
		if (gui is not null)
		{
			CUiElementCheck.Check(set, gui, problem);
		}
		if (failures)
		{
			ReportFailures(set, problem);
		}
		return set;
	}

	/// <summary>Each template, window and marker that fails, once, with every fault found; one a layer in front replaces too.</summary>
	private static void ReportFailures(CUiSet set, Action<string> problem)
	{
		foreach (CUiFile file in set.Files)
		{
			foreach (CUiTemplate template in file.Templates.Where(template => template.Failed))
			{
				Report(template, template.Faults, set.Templates.GetValueOrDefault(template.Name) == template,
					"; every window that uses it is built from its .gui declaration");
			}
		}
		foreach (CUiFile file in set.Files)
		{
			foreach (CUiWindow window in file.Windows.Where(window => window.Failed))
			{
				Report(window, window.Faults, window.Theme.Length > 0 || set.Windows.GetValueOrDefault(window.Name) == window,
					window.Theme.Length > 0 ? $" for the theme {window.Theme}, which shows the one declared for all" : ", and is built from its .gui declaration");
			}
			foreach (CUiMarker marker in file.Markers.Where(marker => marker.Failed))
			{
				Report(marker, marker.Faults, marker.Theme.Length > 0 || set.Markers.GetValueOrDefault(marker.Name) == marker,
					marker.Theme.Length > 0 ? $" for the theme {marker.Theme}, which shows the one declared for all" : ", and is not drawn");
			}
		}

		void Report(CUiDeclaration declaration, List<string> faults, bool taken, string outcome)
		{
			string what = $"{declaration.Keyword} {declaration.Name}";
			problem(CDiagnostics.Located(declaration.File, declaration.Line, taken
				? $"{what} fails{outcome}: {string.Join("; ", faults)}"
				: $"{what}, which a layer in front of it replaces, fails: {string.Join("; ", faults)}"));
		}
	}
}
