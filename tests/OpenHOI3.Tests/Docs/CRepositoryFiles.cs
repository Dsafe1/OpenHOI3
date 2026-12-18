using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace OpenHOI3.Tests.Docs;

/// <summary>
/// The repository's own files, for a test that sets a document beside the sources it describes. The root is found from
/// where this file was compiled, walking up to the folder that holds the solution - so such a test runs from a checkout
/// and nowhere else, which is where the tests are run.
/// </summary>
public static class CRepositoryFiles
{
	private static readonly Lazy<string> Found = new(() => Find(Here()));

	/// <summary>The folder that holds <c>OpenHOI3.sln</c>.</summary>
	public static string Root => Found.Value;

	/// <summary>The text of a file by its path from the root, forward slashes.</summary>
	public static string Read(string relative)
	{
		return File.ReadAllText(PathOf(relative));
	}

	/// <summary>A file's or a folder's place on the disk by its path from the root.</summary>
	public static string PathOf(string relative)
	{
		return Path.GetFullPath(Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar)));
	}

	/// <summary>
	/// Every C# source under the folders named, each with its path from the root - what a build makes and what the
	/// editor keeps (<c>bin</c>, <c>obj</c>, <c>.godot</c>) left out.
	/// </summary>
	public static IEnumerable<(string Path, string Text)> Sources(params string[] folders)
	{
		foreach (string folder in folders)
		{
			string start = PathOf(folder);
			foreach (string file in Directory.EnumerateFiles(start, "*.cs", SearchOption.AllDirectories).OrderBy(name => name, StringComparer.Ordinal))
			{
				string relative = Path.GetRelativePath(Root, file).Replace('\\', '/');
				if (relative.Split('/').Any(part => part is "bin" or "obj" or ".godot"))
				{
					continue;
				}
				yield return (relative, File.ReadAllText(file));
			}
		}
	}

	private static string Here([CallerFilePath] string path = "")
	{
		return path;
	}

	private static string Find(string from)
	{
		for (string? folder = Path.GetDirectoryName(from); folder is not null; folder = Path.GetDirectoryName(folder))
		{
			if (File.Exists(Path.Combine(folder, "OpenHOI3.sln")))
			{
				return folder;
			}
		}
		throw new InvalidOperationException("no OpenHOI3.sln above " + from + ": these tests read the repository's own files and run from a checkout");
	}
}
