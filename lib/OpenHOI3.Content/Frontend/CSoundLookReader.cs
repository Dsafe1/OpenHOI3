using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// Reads a mod's <c>interface/openhoi/sounds.txt</c> (<c>docs/mechanics/frontendlook.md</c>, section 8.5): in an enhanced
/// game alone, every <c>sound</c> of every layer's file, a sound's way taken from the frontmost layer that gives it one, and the
/// <c>sound_group</c>s of the frontmost layer that has any. A
/// key the engine does not know is reported and passed over, a figure out of its range reported and held to it.
/// </summary>
public static class CSoundLookReader
{
	/// <summary>The file, relative to a layer, in the folder the original never opens.</summary>
	public const string FileName = "interface/openhoi/sounds.txt";

	public const string SoundKey = "sound";

	public const string GroupKey = "sound_group";

	/// <summary>What the folders declare; <see cref="CSoundLooks.None"/> in a faithful game and where no layer has the file.</summary>
	public static CSoundLooks Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return CSoundLooks.None;
		}
		Dictionary<string, CSoundLook> table = CSoundLooks.NewTable();
		var groups = new List<CSoundGroup>();
		foreach (string folder in directories.LayerFolders(Path.GetDirectoryName(FileName)!.Replace('\\', '/')))
		{
			if (CPathCase.Find(Path.Combine(folder, Path.GetFileName(FileName))) is not { } path)
			{
				continue;
			}
			try
			{
				var own = new List<CSoundGroup>();
				foreach (CSoundLook look in Read(ClausewitzParser.ParseFile(path), path, warn, own))
				{
					table.TryAdd(look.Name, look);
				}
				if (groups.Count == 0)
				{
					groups = own;
				}
			}
			catch (Exception e) when (e is IOException or FormatException)
			{
				warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			}
		}
		return table.Count == 0 && groups.Count == 0 ? CSoundLooks.None : new CSoundLooks(table, groups);
	}

	/// <summary>One file's text. For tests, which have no folder.</summary>
	public static CSoundLooks Parse(string text, Action<string>? warn = null)
	{
		Dictionary<string, CSoundLook> table = CSoundLooks.NewTable();
		var groups = new List<CSoundGroup>();
		foreach (CSoundLook look in Read(ClausewitzParser.Parse(text), "text", warn ?? CDiagnostics.Problem, groups))
		{
			table.TryAdd(look.Name, look);
		}
		return new CSoundLooks(table, groups);
	}

	private static IEnumerable<CSoundLook> Read(ClausewitzNode root, string file, Action<string> warn, List<CSoundGroup> groups)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (ClausewitzNode node in root.Children)
		{
			if (string.Equals(node.Key, GroupKey, StringComparison.OrdinalIgnoreCase) && node.IsBlock)
			{
				groups.Add(Group(node, file, warn));
				continue;
			}
			if (!string.Equals(node.Key, SoundKey, StringComparison.OrdinalIgnoreCase) || !node.IsBlock)
			{
				warn(CDiagnostics.Located(file, node.Line, $"'{node.Key ?? node.Value}' is not a {SoundKey} or a {GroupKey} block, which is all {FileName} holds"));
				continue;
			}
			var block = new CFrontEndLookReader.CBlock(node, file, warn);
			var look = new CSoundLook
			{
				Name = block.Text("name", ""),
				Pitch = block.Float("pitch", 1f, 0.25f, 4f),
				Once = block.Bool("once", false),
				Volume = block.Float("volume", 1f, 0f, 1f),
				Length = block.Float("length", 0f, 0f, 30f),
				Muffle = block.Float("muffle", 0f, 0f, 20000f),
			};
			block.Done();
			if (look.Name.Length == 0)
			{
				warn(CDiagnostics.Located(file, node.Line, $"a {SoundKey} names no sound, and is left out"));
				continue;
			}
			if (!seen.Add(look.Name))
			{
				warn(CDiagnostics.Located(file, node.Line, $"{look.Name} is given a {SoundKey} twice in one file; the first is taken"));
				continue;
			}
			yield return look;
		}
	}

	private static CSoundGroup Group(ClausewitzNode node, string file, Action<string> warn)
	{
		var block = new CFrontEndLookReader.CBlock(node, file, warn);
		var group = new CSoundGroup(block.Text("title", ""), block.Words("sounds"), block.Bool("others", false), block.Bool("hidden", false));
		block.Done();
		return group;
	}
}
