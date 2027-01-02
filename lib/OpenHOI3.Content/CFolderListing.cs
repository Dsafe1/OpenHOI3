using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace OpenHOI3.Content;

/// <summary>
/// What a folder holds, as .NET's own listing gives it: whole paths, in the file system's order, a link to a folder a folder.
/// For the folders of game files, which hold thousands.
///
/// It stands in for .NET's listing on Linux before .NET 10, which can end the game there: it looks for a name's end 64
/// bytes at a time on a processor with AVX-512, without asking where the C library's buffer ends, and where the last name
/// of a full buffer (32 KB, some 700 names) stands at the end of a thread's heap that reads memory nobody has - an
/// <c>AccessViolationException</c>, which no handler catches. Seen once in some 65 starts of BlackICE, in the play
/// checksum's walk (<c>docs/linux.md</c>, section 4.6). .NET 10 looks for the end as C does, and so does this.
/// </summary>
public static class CFolderListing
{
	/// <summary>Whether the folder is read here and not by .NET: <c>dirent</c> is laid out so on every 64-bit Linux.</summary>
	public static bool Own { get; } = OperatingSystem.IsLinux() && Environment.Is64BitProcess && Environment.Version.Major < 10;

	private const int TypeAt = 18, NameAt = 19;                     // struct dirent: d_type, d_name
	private const byte Unknown = 0, Folder = 4, Link = 10;          // d_type's DT_UNKNOWN, DT_DIR, DT_LNK

	/// <summary>Every file and folder in it.</summary>
	public static IEnumerable<string> Entries(string folder)
	{
		return Own ? Read(folder, null) : Directory.EnumerateFileSystemEntries(folder);
	}

	/// <summary>The files in it.</summary>
	public static IEnumerable<string> Files(string folder)
	{
		return Own ? Read(folder, false) : Directory.EnumerateFiles(folder);
	}

	/// <summary>The folders in it.</summary>
	public static IEnumerable<string> Folders(string folder)
	{
		return Own ? Read(folder, true) : Directory.EnumerateDirectories(folder);
	}

	/// <summary>The files in it and in every folder under it.</summary>
	public static IEnumerable<string> FilesBelow(string folder)
	{
		var left = new Stack<string>();
		left.Push(folder);
		while (left.TryPop(out string? next))
		{
			foreach (string file in Files(next))
			{
				yield return file;
			}
			foreach (string below in Folders(next))
			{
				left.Push(below);
			}
		}
	}

	private static List<string> Read(string folder, bool? folders)
	{
		var paths = new List<string>();
		nint open = folder.Length == 0 || folder.Contains('\0') ? 0 : OpenDir(folder);
		if (open == 0)
		{
			// Not there, no folder, not to be read: .NET says which, by the error whoever asks is ready for.
			paths.AddRange(folders switch
			{
				null => Directory.EnumerateFileSystemEntries(folder),
				true => Directory.EnumerateDirectories(folder),
				false => Directory.EnumerateFiles(folder),
			});
			return paths;
		}
		try
		{
			while (true)
			{
				nint entry = ReadDir(open);
				if (entry == 0)
				{
					int error = Marshal.GetLastPInvokeError();
					return error == 0 ? paths : throw new IOException($"{folder}: {Marshal.GetPInvokeErrorMessage(error)}");
				}
				string name = Marshal.PtrToStringUTF8(entry + NameAt)!;
				if (name is "." or "..")
				{
					continue;
				}
				string path = Path.Join(folder, name);
				byte type = Marshal.ReadByte(entry, TypeAt);
				if (folders is null || folders == (type == Folder || (type is Link or Unknown && Directory.Exists(path))))
				{
					paths.Add(path);
				}
			}
		}
		finally
		{
			_ = CloseDir(open);
		}
	}

	[DllImport("libc", EntryPoint = "opendir")]
	private static extern nint OpenDir([MarshalAs(UnmanagedType.LPUTF8Str)] string path);

	[DllImport("libc", EntryPoint = "readdir", SetLastError = true)]
	private static extern nint ReadDir(nint folder);

	[DllImport("libc", EntryPoint = "closedir")]
	private static extern int CloseDir(nint folder);
}
