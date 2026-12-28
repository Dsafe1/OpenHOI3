using System;
using System.IO;
using System.Text;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// For a test run that may not write into the install: the files a script opens for writing go below a folder of the
/// run's own, which the variable <see cref="Variable"/> names. A mod's Lua writes where the original's does -
/// BlackICE's <c>lua_output.txt</c> beside the executable, at every load - and the client's working folder is the
/// install (<c>docs/mechanics/mods.md</c>, section 6). Without the variable nothing is installed and every function is
/// Lua's own.
///
/// With it, <c>io.open</c> with a mode that writes and <c>io.output</c> are given the same path below that folder; a
/// file read is the one written there where there is one, else the install's. <c>os.remove</c> and <c>os.rename</c>
/// reach only what was written there, and <c>os.execute</c> and <c>io.popen</c> run nothing, since what a command
/// writes cannot be told. See <c>docs/controllink.md</c>, section 5.
/// </summary>
public static class CLuaWriteGuard
{
	/// <summary>The environment variable that names the folder; unset or empty, scripts write where they say.</summary>
	public const string Variable = "OPENHOI3_LUA_WRITES";

	private const string Maker = @"
local place, written = __ohoi_place, __ohoi_written
__ohoi_place, __ohoi_written = nil, nil
local open, lines, input, output = io.open, io.lines, io.input, io.output
local dofile0, loadfile0, remove, rename = dofile, loadfile, os.remove, os.rename
local function reads(name)
	if type(name) == 'string' then return written(name) or name end
	return name
end
io.open = function(name, mode)
	if type(name) ~= 'string' then return open(name, mode) end
	if type(mode) == 'string' and string.find(mode, '[wa+]') then
		return open(place(name, string.sub(mode, 1, 1) ~= 'w'), mode)
	end
	return open(reads(name), mode)
end
io.lines = function(name, ...)
	if name == nil then return lines() end
	return lines(reads(name), ...)
end
io.input = function(file) if file == nil then return input() end return input(reads(file)) end
io.output = function(file)
	if type(file) == 'string' then return output(place(file, false)) end
	if file == nil then return output() end
	return output(file)
end
dofile = function(name) return dofile0(reads(name)) end
loadfile = function(name) return loadfile0(reads(name)) end
os.remove = function(name)
	local own = written(name)
	if own == nil then return nil, tostring(name) .. ': not removed, the install is protected' end
	return remove(own)
end
os.rename = function(from, to)
	local own = written(from)
	if own == nil then return nil, tostring(from) .. ': not renamed, the install is protected' end
	return rename(own, place(to, false))
end
os.execute = function(command)
	if command == nil then return 0 end
	return 1
end
io.popen = function(command) return nil, 'not run, the install is protected' end";

	/// <summary>The folder the variable names, or null where scripts write where they say.</summary>
	public static string? Folder =>
		Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } folder ? Path.GetFullPath(folder) : null;

	/// <summary>
	/// Wraps the state's file functions, before any script runs. <paramref name="workingFolder"/> answers the folder a
	/// relative path is taken against.
	/// </summary>
	public static void Install(CLuaState lua, string? folder, Func<string> workingFolder)
	{
		if (folder is null)
		{
			return;
		}
		lua.SetGlobal("__ohoi_place", (CLuaFunction)(call => call.Return(Place(call.String(1), call.Boolean(2), folder, workingFolder()))));
		lua.SetGlobal("__ohoi_written", (CLuaFunction)(call => call.Return(Written(call.String(1), folder, workingFolder()))));
		lua.Run(Encoding.Latin1.GetBytes(Maker), "=OpenHOI3");
	}

	/// <summary>
	/// Where a path is written below the folder, its folders made: one below the working folder by its place there, any
	/// other below <c>elsewhere</c> by its full path. With <paramref name="keep"/> - a file added to or changed in place -
	/// the original is copied there first, so that the script finds in it what it would have found.
	/// </summary>
	public static string Place(string path, bool keep, string folder, string workingFolder)
	{
		string placed = PlaceOf(path, folder, workingFolder);
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(placed)!);
			string original = Path.GetFullPath(path, Path.GetFullPath(workingFolder));
			if (keep && !File.Exists(placed) && File.Exists(original))
			{
				File.Copy(original, placed);
				File.SetAttributes(placed, FileAttributes.Normal);
			}
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
		{
			// The opening fails as it would for any path that cannot be written, and says so to the script.
		}
		return placed;
	}

	/// <summary>The file a script wrote under that path, or null where it wrote none.</summary>
	public static string? Written(string path, string folder, string workingFolder)
	{
		string placed = PlaceOf(path, folder, workingFolder);
		return File.Exists(placed) ? placed : null;
	}

	private static string PlaceOf(string path, string folder, string workingFolder)
	{
		string full = Path.GetFullPath(path, Path.GetFullPath(workingFolder));
		// A path already in the run's folder is itself: a script may hold one it was given.
		if (IsBelow(full, folder))
		{
			return full;
		}
		return IsBelow(full, workingFolder)
			? Path.Combine(folder, Path.GetRelativePath(workingFolder, full))
			: Path.Combine(folder, "elsewhere", full.Replace(":", "").TrimStart('\\', '/'));
	}

	private static bool IsBelow(string path, string folder)
	{
		string relative = Path.GetRelativePath(folder, path);
		return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
	}
}
