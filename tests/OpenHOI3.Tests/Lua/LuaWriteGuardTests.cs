using System;
using System.IO;
using System.Text;
using OpenHOI3.Lua.Global;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// The guard on what a mod's scripts write (<c>docs/controllink.md</c>, section 5): with a folder given nothing below the
/// working folder changes, and a script still finds what it wrote; with none, Lua's own functions stand.
/// </summary>
public sealed class LuaWriteGuardTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "ohoi-luaguard-" + Guid.NewGuid().ToString("N"));

	public LuaWriteGuardTests()
	{
		Directory.CreateDirectory(Path.Combine(Install, "script"));
		File.WriteAllText(Path.Combine(Install, "output.txt"), "old\n");
		File.WriteAllText(Path.Combine(Install, "script", "part.lua"), "part = 7");
	}

	private string Install => Path.Combine(_root, "install");

	private string Writes => Path.Combine(_root, "writes");

	public void Dispose() => Directory.Delete(_root, recursive: true);

	private CLuaState Open(bool guarded = true)
	{
		var lua = new CLuaState();
		lua.OpenLibraries("base", "package", "table", "io", "os", "string", "math");
		CLuaWriteGuard.Install(lua, guarded ? Writes : null, () => Install);
		// The paths of a script are taken against the install, which is not this test's working folder.
		lua.SetGlobal("install", Install.Replace('\\', '/'));
		return lua;
	}

	private static object? Run(CLuaState lua, string body)
	{
		lua.Run(Encoding.Latin1.GetBytes("function __ask() " + body + " end"), "=test");
		return lua.Call("__ask", 1)[0];
	}

	[Fact]
	public void What_a_script_adds_to_a_file_goes_to_the_runs_folder_with_what_the_file_held()
	{
		using CLuaState lua = Open();
		Run(lua, "local f = io.open('output.txt', 'a') f:write('new') f:close()");
		Assert.Equal("old\n", File.ReadAllText(Path.Combine(Install, "output.txt")));
		Assert.Equal("old\nnew", File.ReadAllText(Path.Combine(Writes, "output.txt")).Replace("\r", ""));
	}

	[Fact]
	public void A_script_reads_what_it_wrote_and_else_the_install()
	{
		using CLuaState lua = Open();
		Assert.Equal("old", Run(lua, "local f = io.open(install .. '/output.txt') local l = f:read('*l') f:close() return l"));
		Run(lua, "local f = io.open(install .. '/output.txt', 'w') f:write('mine') f:close()");
		Assert.Equal("mine", Run(lua, "local f = io.open('output.txt') local l = f:read('*l') f:close() return l"));
		Assert.Equal("mine", Run(lua, "for l in io.lines('output.txt') do return l end"));
		Assert.Equal("old\n", File.ReadAllText(Path.Combine(Install, "output.txt")));
	}

	[Fact]
	public void A_new_file_in_a_new_folder_and_one_outside_the_install_go_there_too()
	{
		using CLuaState lua = Open();
		string outside = Path.Combine(_root, "outside.txt");
		lua.SetGlobal("outside", outside);
		Run(lua, "local f = io.open('stats/day.csv', 'w') f:write('1') f:close()");
		Run(lua, "local f = io.open(outside, 'w') f:write('2') f:close()");
		Run(lua, "io.output('default.txt') io.write('3') io.close()");
		Assert.False(Directory.Exists(Path.Combine(Install, "stats")));
		Assert.True(File.Exists(Path.Combine(Writes, "stats", "day.csv")));
		Assert.False(File.Exists(outside));
		Assert.Equal("3", File.ReadAllText(Path.Combine(Writes, "default.txt")));
	}

	[Fact]
	public void Nothing_of_the_install_is_removed_or_renamed_and_no_command_is_run()
	{
		using CLuaState lua = Open();
		lua.SetGlobal("made", Path.Combine(Install, "made"));
		Assert.Null(Run(lua, "return os.remove('output.txt')"));
		Assert.Null(Run(lua, "return os.rename('output.txt', 'gone.txt')"));
		Assert.NotEqual(0.0, Convert.ToDouble(Run(lua, "return os.execute('mkdir \"' .. made .. '\"')")));
		Assert.Null(Run(lua, "return io.popen('dir')"));
		Assert.Equal(new[] { "output.txt" }, Array.ConvertAll(Directory.GetFiles(Install), file => Path.GetFileName(file)));
		Assert.False(Directory.Exists(Path.Combine(Install, "made")));
		Run(lua, "local f = io.open('own.txt', 'w') f:close()");
		Assert.Equal(true, Run(lua, "return os.rename('own.txt', 'renamed.txt')"));
		Assert.Equal(true, Run(lua, "return os.remove('renamed.txt')"));
	}

	[Fact]
	public void Scripts_are_still_loaded_and_the_helpers_are_gone()
	{
		using CLuaState lua = Open();
		Run(lua, "dofile(install .. '/script/part.lua')");
		Assert.Equal(7.0, Convert.ToDouble(Run(lua, "return part")));
		Assert.Null(Run(lua, "return __ohoi_place or __ohoi_written"));
	}

	[Fact]
	public void Without_a_folder_a_script_writes_where_it_says()
	{
		using CLuaState lua = Open(guarded: false);
		Run(lua, "local f = io.open(install .. '/output.txt', 'w') f:write('changed') f:close()");
		Assert.Equal("changed", File.ReadAllText(Path.Combine(Install, "output.txt")));
	}
}
