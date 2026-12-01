using System;

namespace OpenHOI3.Launcher;

/// <summary>
/// Steam's own folder on this machine, as Steam writes it in the registry - off Windows, where Steam puts it
/// (<see cref="OpenHOI3.Content.Launch.CInstallSearch.SteamFolderOffWindows"/>); null without Steam.
/// </summary>
public static class CSteamFolder
{
	public static string? Find()
	{
		if (!OperatingSystem.IsWindows())
		{
			return OpenHOI3.Content.Launch.CInstallSearch.SteamFolderOffWindows();
		}
		try
		{
			return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
		}
		catch (Exception exception) when (exception is System.Security.SecurityException or UnauthorizedAccessException)
		{
			return null;
		}
	}
}
