using System;
using System.Collections.Generic;
using System.IO;

namespace OpenHOI3.Content.Cursors;

/// <summary>
/// The original's thirteen cursor files, in the order it loads them, which is each one's number (<see cref="ECursor"/>):
/// <c>gfx/cursors/</c> and the name, **the install's own folder alone** - the original hands the path to Windows, past
/// its own search of the layers, so neither Their Finest Hour's folder nor a mod's is read (*inferred*). A file missing
/// or not read leaves its cursor to the system's arrow, and says so. See <c>docs/mechanics/cursors.md</c>, section 1.
/// </summary>
public static class CCursorFiles
{
	public const string Folder = "gfx/cursors/";

	public static readonly string[] Names =
	{
		"normal.cur", "busy.ani", "cant_move.cur", "dragselect.ani", "selected.cur", "no_move.ani", "friendly_move.ani",
		"attack_move.ani", "embark.cur", "exploration.cur", "deploy_valid.ani", "deploy_not_valid.cur", "objective.cur",
	};

	/// <summary>Every cursor of the install's folder, by number; null where a file is missing or not read.</summary>
	public static CCursorImage?[] Load(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Warn;
		var cursors = new CCursorImage?[Names.Length];
		for (int number = 0; number < Names.Length; number++)
		{
			string path = CPathCase.Correct(Path.Combine(directories.GameRoot, Folder + Names[number]));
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
}
