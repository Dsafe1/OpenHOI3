using System;
using System.IO;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Content.Map;

/// <summary>
/// Reads a mod's <c>interface/openhoi/maplook.txt</c> (<c>docs/mechanics/mapdraw.md</c>, section 9): in an enhanced
/// game alone, its <c>map_look</c> from the frontmost layer whose file has one. A key the engine does not know is
/// reported and passed over.
/// </summary>
public static class CMapLookReader
{
	/// <summary>The file, relative to a layer, in the folder the original never opens.</summary>
	public const string FileName = "interface/openhoi/maplook.txt";

	public const string LookKey = "map_look";

	public static CMapLook Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return CMapLook.None;
		}
		foreach (string folder in directories.LayerFolders(Path.GetDirectoryName(FileName)!.Replace('\\', '/')))
		{
			if (CPathCase.Find(Path.Combine(folder, Path.GetFileName(FileName))) is not { } path)
			{
				continue;
			}
			try
			{
				if (Read(ClausewitzParser.ParseFile(path), path, warn) is { } look)
				{
					return look;
				}
			}
			catch (Exception e) when (e is IOException or FormatException)
			{
				warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			}
		}
		return CMapLook.None;
	}

	/// <summary>One file's text. For tests, which have no folder.</summary>
	public static CMapLook Parse(string text, Action<string> warn)
	{
		return Read(ClausewitzParser.Parse(text), "text", warn) ?? CMapLook.None;
	}

	private static CMapLook? Read(ClausewitzNode root, string file, Action<string> warn)
	{
		CMapLook? look = null;
		foreach (ClausewitzNode node in root.Children)
		{
			if (node.Key?.Equals(LookKey, StringComparison.OrdinalIgnoreCase) == true && node.IsBlock && look is null)
			{
				var block = new CFrontEndLookReader.CBlock(node, file, warn);
				look = new CMapLook(block.Bool("near_at_every_height", false),
					block.Has("border_cutoff") ? block.Float("border_cutoff", 500f, 0f, 100000f) : null);
				block.Done();
				continue;
			}
			warn(CDiagnostics.Located(file, node.Line, $"'{node.Key ?? node.Value}' is not read in {FileName}: it holds one {LookKey}"));
		}
		return look;
	}
}
