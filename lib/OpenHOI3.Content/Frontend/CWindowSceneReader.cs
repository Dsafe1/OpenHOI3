using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// Reads a mod's <c>interface/openhoi/scenes.txt</c> (<c>docs/mechanics/frontendlook.md</c>, section 10): in an enhanced
/// game alone, every <c>window_scene</c> of every layer's file - a window drawn with a Godot scene of the mod's own, its
/// path relative to the mod as every other file is - a window's scene taken from the frontmost layer that gives it one.
/// A scene whose file is in no layer is reported and left out, the window keeping its <c>.gui</c> declaration.
/// </summary>
public static class CWindowSceneReader
{
	/// <summary>The file, relative to a layer, in the folder the original never opens.</summary>
	public const string FileName = "interface/openhoi/scenes.txt";

	public const string SceneKey = "window_scene";

	/// <summary>What the folders declare; <see cref="CWindowScenes.None"/> in a faithful game and where no layer has the file.</summary>
	public static CWindowScenes Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return CWindowScenes.None;
		}
		var table = new Dictionary<string, CWindowScene>(StringComparer.OrdinalIgnoreCase);
		foreach (string folder in directories.LayerFolders(Path.GetDirectoryName(FileName)!.Replace('\\', '/')))
		{
			if (CPathCase.Find(Path.Combine(folder, Path.GetFileName(FileName))) is not { } path)
			{
				continue;
			}
			try
			{
				foreach ((string window, string scene, int line) in Read(ClausewitzParser.ParseFile(path), path, warn))
				{
					if (table.ContainsKey(window))
					{
						continue;
					}
					string file = directories.Resolve(scene);
					if (!File.Exists(file))
					{
						warn(CDiagnostics.Located(path, line, $"{window}'s scene '{scene}' is in no layer; the window keeps its .gui declaration"));
						continue;
					}
					table[window] = new CWindowScene(window, scene, file);
				}
			}
			catch (Exception e) when (e is IOException or FormatException)
			{
				warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			}
		}
		return table.Count == 0 ? CWindowScenes.None : new CWindowScenes(table);
	}

	/// <summary>One file's declarations, unresolved: each window, its scene's path and the line. For tests, which have no folder.</summary>
	public static IReadOnlyList<(string Window, string Scene, int Line)> Parse(string text, Action<string>? warn = null)
	{
		return new List<(string, string, int)>(Read(ClausewitzParser.Parse(text), "text", warn ?? CDiagnostics.Problem));
	}

	private static IEnumerable<(string Window, string Scene, int Line)> Read(ClausewitzNode root, string file, Action<string> warn)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (ClausewitzNode node in root.Children)
		{
			if (!string.Equals(node.Key, SceneKey, StringComparison.OrdinalIgnoreCase) || !node.IsBlock)
			{
				warn(CDiagnostics.Located(file, node.Line, $"'{node.Key ?? node.Value}' is not a {SceneKey} block, which is all {FileName} holds"));
				continue;
			}
			var block = new CFrontEndLookReader.CBlock(node, file, warn);
			string window = block.Text("window", "");
			string scene = block.Text("scene", "");
			block.Done();
			if (window.Length == 0 || scene.Length == 0)
			{
				block.Report($"a {SceneKey} needs both a window and a scene, and is left out");
				continue;
			}
			if (!scene.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase) && !scene.EndsWith(".scn", StringComparison.OrdinalIgnoreCase))
			{
				block.Report($"{window}'s scene '{scene}' is not a .tscn or .scn file, and is left out");
				continue;
			}
			if (!seen.Add(window))
			{
				warn(CDiagnostics.Located(file, node.Line, $"{window} is given a {SceneKey} twice in one file; the first is taken"));
				continue;
			}
			yield return (window, scene, node.Line);
		}
	}
}
