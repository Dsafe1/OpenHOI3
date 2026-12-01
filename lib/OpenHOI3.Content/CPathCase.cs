using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;

namespace OpenHOI3.Content;

/// <summary>
/// Finds a file or folder the way Windows does, without case, on a file system that tells case apart.
///
/// The original was written for Windows, and its files - and every mod's - name each other with whatever case came to
/// hand: Their Finest Hour's own <c>interface/arrows.gfx</c> asks for <c>gfx/fx/arrow.fx</c>, which is
/// <c>gfx/FX/arrow.fx</c> on disk, and some 290 references of the base game are like it. On Windows (and on macOS's
/// default file system) the file system answers them; on Linux this does. A path is taken as it is written wherever it
/// exists so, and only otherwise looked for name by name without case; where a folder holds two names that differ only in
/// case, the first by ordinal order is taken, so that the answer is the same on every machine.
///
/// The listings are kept, each with the folder's time of last change, and listed again when that has moved: a folder
/// the game writes to - the saves, the replays, the map cache - is then never answered from a stale listing. Not game
/// state: a cache of what the file system holds, shared by every session of the process.
/// </summary>
public static class CPathCase
{
	/// <summary>Whether names of different case are different files here: off Windows and macOS.</summary>
	public static bool Sensitive { get; } = !OperatingSystem.IsWindows() && !OperatingSystem.IsMacOS();

	private sealed record Listing(DateTime Changed, Dictionary<string, string> Names);

	private static readonly ConcurrentDictionary<string, Listing> Listings = new(StringComparer.Ordinal);

	/// <summary>
	/// The path of the file or folder a path names, with the case it has on disk; or null where there is none, with case
	/// or without. Where the file system does not tell case apart, the path itself where it exists.
	/// </summary>
	public static string? Find(string path)
	{
		if (path.Length == 0)
		{
			return null;
		}
		if (File.Exists(path) || Directory.Exists(path))
		{
			return path;
		}
		if (!Sensitive)
		{
			return null;
		}
		string full;
		try
		{
			full = Path.GetFullPath(path);
		}
		catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
		{
			return null;
		}
		string current = Path.GetPathRoot(full) ?? "";
		foreach (string part in full[current.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
		{
			string exact = Path.Combine(current, part);
			if (Directory.Exists(exact) || File.Exists(exact))
			{
				current = exact;
				continue;
			}
			if (Entry(current, part) is not { } actual)
			{
				return null;
			}
			current = Path.Combine(current, actual);
		}
		return current;
	}

	/// <summary>The path with the case it has on disk where there is one, or else the path as given.</summary>
	public static string Correct(string path)
	{
		return Sensitive ? Find(path) ?? path : path;
	}

	/// <summary>Whether a file is at a path, with case or without; and its path on disk.</summary>
	public static bool FileExists(string path, out string actual)
	{
		if (!Sensitive)
		{
			actual = path;
			return File.Exists(path);
		}
		actual = Find(path) ?? path;
		return File.Exists(actual);
	}

	/// <summary>The name in a folder that matches one without case, or null.</summary>
	private static string? Entry(string folder, string name)
	{
		DateTime changed;
		try
		{
			if (!Directory.Exists(folder))
			{
				return null;
			}
			changed = Directory.GetLastWriteTimeUtc(folder);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return null;
		}
		if (!Listings.TryGetValue(folder, out Listing? listing) || listing.Changed != changed)
		{
			var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			var entries = new List<string>();
			try
			{
				foreach (string entry in Directory.EnumerateFileSystemEntries(folder))
				{
					entries.Add(Path.GetFileName(entry));
				}
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
				return null;
			}
			entries.Sort(StringComparer.Ordinal);
			foreach (string entry in entries)
			{
				names.TryAdd(entry, entry);
			}
			listing = new Listing(changed, names);
			Listings[folder] = listing;
		}
		return listing.Names.TryGetValue(name, out string? actual) ? actual : null;
	}
}
