using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Launch;
using OpenHOI3.Content.Mods;

namespace OpenHOI3.UiCheck;

/// <summary>
/// The install and the mods the check reads, as the savegame tool takes them (<c>docs/savecheck.md</c>): an install named,
/// or found as the client finds one - walking up from the repository for a <c>Hearts of Iron 3</c> folder, then, off
/// Windows, Steam's libraries; <c>mod=&lt;name&gt;</c> lays the mod of <c>tfh/mod/&lt;name&gt;.mod</c> over it, <c>mod=A|B</c>
/// several, the dependency last; <c>userdir=</c> is the player's folder a descriptor outside the install is listed from.
/// </summary>
internal static class CUiCheckDirectories
{
	/// <summary>The install with the mods laid over it; null with the reason written to <paramref name="error"/>.</summary>
	public static CDirectorySettings? Open(string? install, string? mod, string? userDir, string repository, TextWriter error)
	{
		CDirectorySettings? directories = install is not null ? CDirectorySettings.Named(Path.GetFullPath(install)) : Find(repository);
		if (directories is null)
		{
			error.WriteLine(install is not null
				? $"{install} is not an install of Hearts of Iron 3: it has no interface, gfx and localisation folders"
				: "no install of Hearts of Iron 3 was found beside the repository or in Steam's libraries; name it as the first argument");
			return null;
		}
		if (userDir is not null)
		{
			directories = directories.WithDocumentsFolder(Path.GetFullPath(userDir));
		}
		if (mod is null)
		{
			return directories;
		}
		var problems = new List<string>();
		string[] names = mod.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		IReadOnlyList<CMod> mods = CModReader.Select(directories.GameRoot, directories.DocumentsFolder,
			names.Select(name => CModReader.VirtualPathFor(directories.GameRoot, directories.DocumentsFolder, name)).ToList(), problems.Add);
		foreach (string problem in problems)
		{
			error.WriteLine("mod: " + problem);
		}
		if (mods.Count == 0)
		{
			error.WriteLine($"mod: no mod called {mod} was found in {Path.Combine(directories.GameRoot, "tfh", "mod")} or the player's folder");
			return null;
		}
		return directories.WithMods(mods);
	}

	private static CDirectorySettings? Find(string repository)
	{
		if (CDirectorySettings.Discover(repository) is { } beside)
		{
			return beside;
		}
		if (OperatingSystem.IsWindows())
		{
			return null;
		}
		List<string> steam = CInstallSearch.SteamLibraries(CInstallSearch.SteamFolderOffWindows())
			.Select(library => Path.Combine(library, "steamapps", "common", CInstallSearch.SteamFolder)).ToList();
		return CInstallSearch.Find(steam) is { } found ? CDirectorySettings.Named(found) : null;
	}

	/// <summary>The repository the tool was built in: the first folder up from it with <c>fonts/readme.md</c>; null where none.</summary>
	public static string? Repository(string from)
	{
		for (DirectoryInfo? dir = new(from); dir is not null; dir = dir.Parent)
		{
			if (File.Exists(Path.Combine(dir.FullName, "fonts", "readme.md")))
			{
				return dir.FullName;
			}
		}
		return null;
	}
}
