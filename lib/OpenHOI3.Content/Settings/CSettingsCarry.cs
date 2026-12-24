using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content.Messages;
using OpenHOI3.Content.Mods;
using OpenHOI3.Content.Rules;

namespace OpenHOI3.Content.Settings;

/// <summary>
/// The player's settings brought from an earlier version of a mod to a new one, as the new one is first started: each
/// version has a player's folder of its own, so without this it would start on the defaults. The mod's <c>.mod</c> file
/// names the versions, by its <c>openhoi_settings_from</c> lines - an enhanced game's alone, the original having no such
/// thing. <c>docs/mechanics/settings.md</c>, section 3.
/// </summary>
public static class CSettingsCarry
{
	/// <summary>
	/// What is copied. <c>settings.txt</c> last: it is what says that a version was started before, so a copying broken off
	/// is taken up again at the next start.
	/// </summary>
	private static readonly string[] FileNames =
	{
		CEnhancedSettingsFile.FileName, CMessageTypes.CustomFile, CUserSettingsReader.FileName,
	};

	/// <summary>
	/// Copies the settings of the version played last, of those the selected mods name, into the player's folder - where
	/// that has no <c>settings.txt</c> yet - and answers the folder they came from and the files copied, or null where
	/// nothing was. A file already there is left as it is. To be called before any setting is read.
	/// </summary>
	public static (string Folder, IReadOnlyList<string> Files)? Carry(CDirectorySettings directories, Action<string>? warn = null)
	{
		if (CPathCase.FileExists(CUserSettingsReader.DefaultPath(directories), out _) || PlayedLast(directories) is not { } from
			|| !CRulesReader.IsEnhanced(directories))
		{
			return null;
		}
		var copied = new List<string>();
		foreach (string name in FileNames)
		{
			string target = Path.Combine(directories.UserFolder, name);
			if (!CPathCase.FileExists(Path.Combine(from, name), out string source) || CPathCase.FileExists(target, out _))
			{
				continue;
			}
			try
			{
				Directory.CreateDirectory(directories.UserFolder);
				File.Copy(source, target);
				copied.Add(name);
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
				(warn ?? CDiagnostics.Warn)($"Could not take over '{source}' from the earlier version: {e.Message}");
			}
		}
		return copied.Count > 0 ? (from, copied) : null;
	}

	/// <summary>
	/// The player's folder of the version played last: the one whose <c>settings.txt</c> was written last, a game writing
	/// it each time it is left. Of two written at once the one named first; null where none has one.
	/// </summary>
	private static string? PlayedLast(CDirectorySettings directories)
	{
		string? last = null;
		DateTime written = default;
		foreach (CMod mod in directories.Mods)
		{
			foreach (string userDir in mod.SettingsFrom ?? Array.Empty<string>())
			{
				string folder = Path.GetFullPath(directories.UserFolderWith(mod, userDir));
				if (CPathCase.FileExists(Path.Combine(folder, CUserSettingsReader.FileName), out string settings)
					&& File.GetLastWriteTimeUtc(settings) is var time && (last is null || time > written))
				{
					(last, written) = (folder, time);
				}
			}
		}
		return last;
	}
}
