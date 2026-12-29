using System;
using System.IO;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Content.Mods;

/// <summary>
/// The player's folders of the earlier versions of the selected mods, those their <c>openhoi_settings_from</c> lines name:
/// what a new version takes the player's settings and saved battle plans from (<c>docs/mechanics/settings.md</c>, section 3).
/// </summary>
public static class CEarlierVersions
{
	/// <summary>
	/// The player's folder of the version played last: the one whose <c>settings.txt</c> was written last, a game writing
	/// it each time it is left. Of two written at once the one named first; null where none has one. With
	/// <paramref name="where"/>, of the folders it holds for alone.
	/// </summary>
	public static string? PlayedLast(CDirectorySettings directories, Func<string, bool>? where = null)
	{
		string? last = null;
		DateTime written = default;
		foreach (CMod mod in directories.Mods)
		{
			foreach (string userDir in mod.SettingsFrom ?? Array.Empty<string>())
			{
				string folder = Path.GetFullPath(directories.UserFolderWith(mod, userDir));
				if (CPathCase.FileExists(Path.Combine(folder, CUserSettingsReader.FileName), out string settings)
					&& File.GetLastWriteTimeUtc(settings) is var time && (last is null || time > written)
					&& (where is null || where(folder)))
				{
					(last, written) = (folder, time);
				}
			}
		}
		return last;
	}
}
