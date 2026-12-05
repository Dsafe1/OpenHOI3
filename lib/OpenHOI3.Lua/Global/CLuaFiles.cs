using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// <c>OpenHOI3.Files</c>, in every state: the folder structure the original's scripts reach through a native module
/// this engine cannot load. <c>OpenHOI3.Files[path]</c> is the names of the files in a folder - its subfolders left out,
/// in the order the file system lists them, as LuaFileSystem's <c>lfs.dir</c> gives them on Windows - or nil where there
/// is no such folder. A relative path is taken against the working folder, as the original's are; a folder is listed
/// the first time it is asked for and kept. <c>docs/mechanics/mods.md</c>, section 6.
/// </summary>
public sealed class CLuaFiles : ILuaGlobalPart
{
	/// <summary>What separates two names in the one string the listing crosses into Lua as; no file name holds it.</summary>
	private const char Separator = '\n';

	private readonly Func<string> _workingFolder;

	/// <param name="workingFolder">
	/// Answers the folder a relative path is taken against when a folder is first asked for - the process's working
	/// folder in a game, a fixture's in a test.
	/// </param>
	public CLuaFiles(Func<string> workingFolder)
	{
		_workingFolder = workingFolder;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "Files" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["list"] = List,
	};

	public string Glue =>
		"OpenHOI3.Files = setmetatable({}, { __index = function(files, path) " +
		"if type(path) ~= 'string' then return nil end " +
		"local joined = list(path) " +
		"if joined == nil then return nil end " +
		"local names = {} " +
		"for name in string.gmatch(joined, '[^\\n]+') do names[#names + 1] = name end " +
		"rawset(files, path, names) " +
		"return names end })";

	/// <summary>The files of a folder joined by the separator, or nil where it is not a folder or cannot be read.</summary>
	private int List(CLuaCall call)
	{
		string path = call.String(1);
		string folder = OpenHOI3.Content.CPathCase.Correct(Path.Combine(_workingFolder(), path.Replace('\\', '/').Replace('/', Path.DirectorySeparatorChar)));
		if (!Directory.Exists(folder))
		{
			return call.Return(null);
		}
		try
		{
			var names = new StringBuilder();
			// The file system's own order, unsorted, as lfs.dir walks it. That is NTFS's on Windows, where the original
			// runs - by name, without case - and a mod's scripts were written against it; elsewhere the file system's
			// order is no order at all (ext4's is by a hash), so NTFS's is made.
			IEnumerable<string> files = Directory.EnumerateFiles(folder);
			if (!OperatingSystem.IsWindows())
			{
				files = files.OrderBy(file => Path.GetFileName(file), StringComparer.OrdinalIgnoreCase);
			}
			foreach (string file in files)
			{
				if (names.Length > 0)
				{
					names.Append(Separator);
				}
				names.Append(Path.GetFileName(file));
			}
			return call.Return(names.ToString());
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			return call.Return(null);
		}
	}
}
