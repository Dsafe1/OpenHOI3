using System;
using System.IO;
using System.Text;
using OpenHOI3.Content;

namespace OpenHOI3.Lua.Native;

/// <summary>
/// Off Windows, the paths a mod's script opens files by, read as Windows reads them. The original's scripts were written
/// for Windows, where the C library's <c>fopen</c> takes '\' as well as '/' and finds a name in any case: BlackICE's
/// <c>autoexec.lua</c> puts <c>.\tfh\mod\BlackICE 15.1\script\utility\stats\?.lua</c> on <c>package.path</c> and requires
/// <c>stats</c> through it, which on Linux names no file at all. So, off Windows only, <c>io.open</c>, <c>io.lines</c>,
/// <c>io.input</c>, <c>io.output</c>, <c>dofile</c> and <c>loadfile</c> are given the path with '\' made '/' and found
/// without case where the file system tells case apart (<see cref="CPathCase"/>), and a searcher after the engine's own
/// walks <c>package.path</c> the same way, where Lua's own would call <c>fopen</c> with the path as written. On Windows
/// nothing is installed and every one of them is Lua's own. A relative path is taken against the working folder, as the
/// original's are (<c>docs/mechanics/mods.md</c>, section 6).
/// </summary>
public static class CLuaWindowsPaths
{
	private const string Maker =
		"local fix = __ohoi_path __ohoi_path = nil " +
		"local function fixed(name) if type(name) == 'string' then return fix(name) end return name end " +
		"local open, lines, input, output, dofile0, loadfile0 = io.open, io.lines, io.input, io.output, dofile, loadfile " +
		"io.open = function(name, ...) return open(fixed(name), ...) end " +
		"io.lines = function(name, ...) return lines(fixed(name), ...) end " +
		"io.input = function(file) return input(fixed(file)) end " +
		"io.output = function(file) return output(fixed(file)) end " +
		"dofile = function(name) return dofile0(fixed(name)) end " +
		"loadfile = function(name) return loadfile0(fixed(name)) end " +
		"table.insert(package.loaders, 3, function(name) " +
		"local path = string.gsub(name, '%.', '/') " +
		"local tried = '' " +
		"for template in string.gmatch(package.path, '[^;]+') do " +
		"local file = fixed((string.gsub(template, '%?', path))) " +
		"local handle = open(file, 'r') " +
		"if handle then handle:close() " +
		"local chunk, problem = loadfile0(file) " +
		"if chunk == nil then error(\"error loading module '\" .. name .. \"' from file '\" .. file .. \"':\\n\\t\" .. problem, 0) end " +
		"return chunk end " +
		"tried = tried .. \"\\n\\tno file '\" .. file .. \"'\" " +
		"end " +
		"return tried end)";

	/// <summary>
	/// Wraps the state's file functions and adds the searcher, off Windows; after the engine's searcher is in place, so that
	/// this one comes after it. <paramref name="workingFolder"/> answers the folder a relative path is taken against.
	/// </summary>
	public static void Install(CLuaState lua, Func<string> workingFolder)
	{
		if (OperatingSystem.IsWindows())
		{
			return;
		}
		lua.SetGlobal("__ohoi_path", (CLuaFunction)(call => call.Return(Fix(call.String(1), workingFolder()))));
		lua.Run(Encoding.Latin1.GetBytes(Maker), "=OpenHOI3");
	}

	/// <summary>
	/// A path as Windows would read it: '\' made '/', and the file - or, for one not yet made, its folder - as the file
	/// system has it. A path that names nothing is given back with its separators made '/' and nothing else.
	/// </summary>
	public static string Fix(string written, string workingFolder)
	{
		string path = written.Replace('\\', '/');
		string full = Path.IsPathRooted(path) ? path : Path.Combine(workingFolder, path);
		if (CPathCase.Find(full) is { } found)
		{
			return found;
		}
		if (Path.GetDirectoryName(full) is { Length: > 0 } folder && CPathCase.Find(folder) is { } foundFolder)
		{
			return Path.Combine(foundFolder, Path.GetFileName(full));
		}
		return path;
	}
}
