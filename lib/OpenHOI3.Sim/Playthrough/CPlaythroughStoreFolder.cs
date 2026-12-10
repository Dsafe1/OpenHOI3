using System;
using System.IO;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// Where the records' files go (<c>docs/mechanics/playthrough.md</c>, section 4.3), and the leftovers of a game that died
/// swept away. The user's cache folder, not Documents nor the system's temporary folder: a cache is for what is made
/// again and may be deleted, and is neither synchronised nor backed up - Windows may keep Documents in OneDrive, which
/// would upload a file of a gigabyte rewritten as the game plays - and a temporary folder is held in memory on many
/// Linux systems, which is what the file is there to spare.
/// </summary>
public static class CPlaythroughStoreFolder
{
	/// <summary>
	/// The environment's choice: <c>OPENHOI3_RECORD=memory</c> keeps the record in memory, <c>file</c> puts it in the
	/// file; anything else, the caller's own default.
	/// </summary>
	public const string Variable = "OPENHOI3_RECORD";

	/// <summary>
	/// <c>$XDG_CACHE_HOME/OpenHOI3/record</c> - <c>~/.cache/OpenHOI3/record</c> where that is not set - on Linux,
	/// <c>%LOCALAPPDATA%\OpenHOI3\record</c> on Windows, <c>~/Library/Caches/OpenHOI3/record</c> on macOS.
	/// </summary>
	public static string Default()
	{
		string root;
		if (OperatingSystem.IsWindows())
		{
			root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		}
		else if (OperatingSystem.IsMacOS())
		{
			root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Caches");
		}
		else
		{
			string? cache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
			root = !string.IsNullOrEmpty(cache) && Path.IsPathRooted(cache)
				? cache
				: Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache");
		}
		return Path.Combine(root, "OpenHOI3", "record");
	}

	/// <summary>
	/// The folder the records go in by the environment and the caller's default: <see cref="Default"/> for a file, null for
	/// memory.
	/// </summary>
	public static string? Chosen(bool fileByDefault)
	{
		string? chosen = Environment.GetEnvironmentVariable(Variable);
		bool file = string.Equals(chosen, "memory", StringComparison.OrdinalIgnoreCase) ? false
			: string.Equals(chosen, "file", StringComparison.OrdinalIgnoreCase) || fileByDefault;
		return file ? Default() : null;
	}

	/// <summary>
	/// Every store's file in the folder that no running game holds deleted - one left by a game that died - and how many:
	/// a file that can be opened unshared is no one's, a running game's being held so.
	/// </summary>
	public static int Sweep(string folder)
	{
		if (!Directory.Exists(folder))
		{
			return 0;
		}
		int swept = 0;
		string[] paths;
		try
		{
			paths = Directory.GetFiles(folder, CPlaythroughFileStore.Prefix + "*" + CPlaythroughFileStore.Suffix);
		}
		catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
		{
			// A folder that cannot be read is left as it is: the games made after still make their own files, or memory.
			return 0;
		}
		foreach (string path in paths)
		{
			try
			{
				using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose))
				{
				}
				File.Delete(path);
				swept++;
			}
			catch (Exception held) when (held is IOException or UnauthorizedAccessException)
			{
				// A running game's: left alone.
			}
		}
		return swept;
	}
}
