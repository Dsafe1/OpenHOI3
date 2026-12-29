using System;
using System.IO;
using OpenHOI3.Content.Mods;
using OpenHOI3.Content.Rules;

namespace OpenHOI3.Content.BattlePlans;

/// <summary>
/// The battle plans a player saved in an earlier version of a mod brought to a new one: each version has a player's folder
/// of its own, so without this the Saved tab would start empty. The versions are those the mod's
/// <c>openhoi_settings_from</c> lines name, as for the settings - an enhanced game's alone.
/// <c>docs/mechanics/battleplans.md</c>, section 15.
/// </summary>
public static class CBattlePlanCarry
{
	/// <summary>The folder of the saved plans in the player's folder, a folder for each country in it.</summary>
	public const string FolderName = "battle plans";

	/// <summary>Where the copy is made before it is given its name, so that one broken off is never taken for a whole one.</summary>
	private const string PartName = "openhoi_battle_plans_part";

	/// <summary>The folder the selected mods' saved plans are in.</summary>
	public static string SavedFolder(CDirectorySettings directories) => Path.Combine(directories.UserFolder, FolderName);

	/// <summary>
	/// Copies the saved plans of the version played last, of those the selected mods name that have such a folder, into the
	/// player's folder - where that has no folder of plans yet - and answers the folder they came from and how many there
	/// were, or null where nothing was copied. Asked apart from the settings, so that a version started before still takes
	/// them; a player who deletes the plans keeps the empty folder, and they do not come back.
	/// </summary>
	public static (string Folder, int Plans)? Carry(CDirectorySettings directories, Action<string>? warn = null)
	{
		string target = SavedFolder(directories);
		if (CPathCase.Find(target) is not null
			|| CEarlierVersions.PlayedLast(directories, folder => Saved(folder) is not null) is not { } from
			|| !CRulesReader.IsEnhanced(directories))
		{
			return null;
		}
		warn ??= CDiagnostics.Warn;
		string source = Saved(from)!;
		string part = Path.Combine(directories.UserFolder, PartName);
		int copied = 0;
		try
		{
			if (Directory.Exists(part))
			{
				Directory.Delete(part, recursive: true);
			}
			foreach (string country in Directory.GetDirectories(source))
			{
				foreach (string file in Directory.GetFiles(country))
				{
					string folder = Path.Combine(part, Path.GetFileName(country));
					Directory.CreateDirectory(folder);
					try
					{
						File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
						copied++;
					}
					catch (Exception e) when (e is IOException or UnauthorizedAccessException)
					{
						warn($"Could not take over the battle plan '{file}' from the earlier version: {e.Message}");
					}
				}
			}
			if (copied == 0)
			{
				if (Directory.Exists(part))
				{
					Directory.Delete(part, recursive: true);
				}
				return null;
			}
			Directory.Move(part, target);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			warn($"Could not take over the battle plans in '{source}' from the earlier version: {e.Message}");
			return null;
		}
		return (from, copied);
	}

	/// <summary>The folder of saved plans in a player's folder, or null where it has none.</summary>
	private static string? Saved(string userFolder)
	{
		return CPathCase.Find(Path.Combine(userFolder, FolderName)) is { } folder && Directory.Exists(folder) ? folder : null;
	}
}
