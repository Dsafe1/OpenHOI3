using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// Which folder the map editor writes a mod's map into, for each mod edited (<c>docs/mapeditor.md</c>, section 3):
/// <c>openhoi_mapeditor.txt</c> in the player's folder, ours and UTF-8, a line a mod, <c>"BlackICE GitHub" = "C:/..."</c>. A mod
/// played may be a copy of the folder its maker works in, and an edit of the copy would be lost with the next one.
/// </summary>
public static class CMapEditorFolders
{
	public const string FileName = "openhoi_mapeditor.txt";

	/// <summary>The folder remembered for a mod, or null.</summary>
	public static string? Of(string userFolder, string mod) => Read(userFolder).GetValueOrDefault(mod);

	public static void Remember(string userFolder, string mod, string folder)
	{
		Dictionary<string, string> folders = Read(userFolder);
		folders[mod] = folder.Replace('\\', '/');
		Directory.CreateDirectory(userFolder);
		File.WriteAllText(Path.Combine(userFolder, FileName), "# The folder the map editor writes each mod's map into (docs/mapeditor.md).\n" +
			string.Concat(folders.OrderBy(one => one.Key, StringComparer.Ordinal).Select(one => $"\"{one.Key}\" = \"{one.Value}\"\n")), new UTF8Encoding(false));
	}

	private static Dictionary<string, string> Read(string userFolder)
	{
		string path = Path.Combine(userFolder, FileName);
		var folders = new Dictionary<string, string>(StringComparer.Ordinal);
		if (File.Exists(path))
		{
			foreach (ClausewitzNode line in ClausewitzParser.Parse(File.ReadAllText(path, Encoding.UTF8)).Children)
			{
				if (line.Key is { } mod && line.Value is { Length: > 0 } folder)
				{
					folders[mod.Trim('"')] = folder;
				}
			}
		}
		return folders;
	}
}
