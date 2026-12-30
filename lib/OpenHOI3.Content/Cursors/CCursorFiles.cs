using System;
using System.Collections.Generic;
using System.IO;

namespace OpenHOI3.Content.Cursors;

/// <summary>
/// The original's thirteen cursor files, in the order it loads them, which is each one's number (<see cref="ECursor"/>):
/// <c>gfx/cursors/</c> and the name, **the install's own folder alone** - the original hands the path to Windows, past
/// its own search of the layers, so neither Their Finest Hour's folder nor a mod's is read (*inferred*). A file missing
/// or not read leaves its cursor to the system's arrow, and says so. See <c>docs/mechanics/cursors.md</c>, section 1.
/// *Ours*: in an enhanced game a mod's own, by the same name in <c>gfx/openhoi/cursors/</c> of the frontmost layer that
/// has one, stands for the install's - a folder the original never opens, so the mod stays valid in it - and a theme of
/// the mod's names a folder of its own, or the install's (section 5).
/// </summary>
public static class CCursorFiles
{
	public const string Folder = "gfx/cursors/";

	/// <summary>Where an enhanced mod's own cursors are, by the original's names.</summary>
	public const string ModFolder = "gfx/openhoi/cursors/";

	/// <summary>What a theme names in place of a folder to have the install's own cursors, with the mod's over them passed by.</summary>
	public const string Original = "original";

	public static readonly string[] Names =
	{
		"normal.cur", "busy.ani", "cant_move.cur", "dragselect.ani", "selected.cur", "no_move.ani", "friendly_move.ani",
		"attack_move.ani", "embark.cur", "exploration.cur", "deploy_valid.ani", "deploy_not_valid.cur", "objective.cur",
	};

	/// <summary>
	/// Every cursor, by number; null where a file is missing or not read. One a theme's folder does not hold is the mod's, and
	/// one the mod does not have the install's.
	/// </summary>
	/// <param name="themed">What the theme names: a folder of the layers', <see cref="Original"/>, or empty for the mod's own.</param>
	public static CCursorImage?[] Load(CDirectorySettings directories, Action<string>? warn = null, string themed = "")
	{
		warn ??= CDiagnostics.Warn;
		var cursors = new CCursorImage?[Names.Length];
		bool enhanced = Rules.CRulesReader.IsEnhanced(directories);
		bool original = themed.Equals(Original, StringComparison.OrdinalIgnoreCase);
		string folder = themed.Length > 0 && !original ? themed.TrimEnd('/', '\\') + "/" : "";
		for (int number = 0; number < Names.Length; number++)
		{
			string path = CPathCase.Correct(Path.Combine(directories.GameRoot, Folder + Names[number]));
			if (enhanced && !original)
			{
				string? own = folder.Length > 0 ? Found(directories, folder + Names[number]) : null;
				if (folder.Length > 0 && own is null)
				{
					warn($"cursors: '{folder}{Names[number]}' of the theme is in no layer; the mod's own or the install's stands for it");
				}
				path = own ?? Found(directories, ModFolder + Names[number]) ?? path;
			}
			if (!File.Exists(path))
			{
				warn($"cursors: '{Folder}{Names[number]}' is not in the install; the system's arrow stands for it");
				continue;
			}
			string file = path;
			cursors[number] = CCursorFile.Read(File.ReadAllBytes(path), problem => warn(CDiagnostics.Located(file, 0, problem)));
		}
		return cursors;
	}

	private static string? Found(CDirectorySettings directories, string relative) =>
		directories.Resolve(relative) is { } path && File.Exists(path) ? path : null;
}
