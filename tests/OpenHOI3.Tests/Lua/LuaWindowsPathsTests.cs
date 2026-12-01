using System;
using System.IO;
using System.Text;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// A mod's script opens files by paths written for Windows - '\' between the names, any case - as BlackICE's
/// <c>autoexec.lua</c> puts <c>.\tfh\mod\BlackICE 15.1\script\utility\stats\?.lua</c> on <c>package.path</c>. On Windows
/// the C library reads them so; elsewhere <see cref="CLuaWindowsPaths"/> does. Each case holds on either.
/// </summary>
public sealed class LuaWindowsPathsTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "ohoi-luapaths-" + Guid.NewGuid().ToString("N"));

	public LuaWindowsPathsTests()
	{
		string stats = Path.Combine(_root, "tfh", "mod", "Some Mod", "script", "utility", "stats");
		Directory.CreateDirectory(stats);
		File.WriteAllText(Path.Combine(stats, "Stats.lua"), "STATS_LOADED = 42");
		File.WriteAllText(Path.Combine(_root, "tfh", "mod", "Some Mod", "options.txt"), "first line\nsecond line\n");
	}

	public void Dispose() => Directory.Delete(_root, recursive: true);

	private CLuaState Open()
	{
		var lua = new CLuaState();
		lua.OpenLibraries("base", "package", "table", "string", "io");
		CLuaWindowsPaths.Install(lua, () => _root);
		return lua;
	}

	private static object? Ask(CLuaState lua, string body)
	{
		lua.Run(Encoding.Latin1.GetBytes("function __ask() " + body + " end"), "=test");
		return lua.Call("__ask", 1)[0];
	}

	/// <summary>The fixture's root written as a Lua string, its separators made '\' after it as a mod writes them.</summary>
	private string Root => _root.Replace("\\", "\\\\");

	[Fact]
	public void A_module_is_required_through_a_package_path_written_with_backslashes()
	{
		using CLuaState lua = Open();
		Assert.Equal(42.0, Ask(lua,
			"package.path = package.path .. ';" + Root + "\\\\tfh\\\\mod\\\\Some Mod\\\\script\\\\utility\\\\stats\\\\?.lua' " +
			"require('stats') return STATS_LOADED"));
	}

	[Fact]
	public void A_file_is_opened_by_a_path_written_with_backslashes()
	{
		using CLuaState lua = Open();
		Assert.Equal("first line", Ask(lua,
			"local f = io.open('" + Root + "\\\\tfh\\\\mod\\\\Some Mod\\\\Options.TXT', 'r') " +
			"local line = f:read('*l') f:close() return line"));
	}

	[Fact]
	public void A_module_nowhere_still_fails_as_require_fails()
	{
		using CLuaState lua = Open();
		Assert.Equal(false, Ask(lua, "return (pcall(require, 'no_such_module'))"));
	}

	[Fact]
	public void A_relative_path_is_taken_against_the_working_folder_and_found_without_case()
	{
		if (OperatingSystem.IsWindows())
		{
			return;
		}
		string fixedPath = CLuaWindowsPaths.Fix("tfh\\MOD\\some mod\\options.txt", _root);
		Assert.Equal(Path.Combine(_root, "tfh", "mod", "Some Mod", "options.txt"), fixedPath);
		Assert.Equal(Path.Combine(_root, "tfh", "mod", "Some Mod", "new.txt"), CLuaWindowsPaths.Fix("TFH\\mod\\SOME MOD\\new.txt", _root));
		Assert.Equal("nowhere/at/all.txt", CLuaWindowsPaths.Fix("nowhere\\at\\all.txt", _root));
	}
}
