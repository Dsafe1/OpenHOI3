using System;
using System.IO;
using System.Text;
using OpenHOI3.Lua.Global;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// What the global <c>OpenHOI3</c> says of the rules, against <c>docs/enhanced.md</c>, <i>The shape</i>:
/// <c>Enhanced</c> false and no fix in a faithful game, true with each fix that is on in an enhanced one.
/// </summary>
public sealed class LuaRulesTests
{
	private static CLuaState Open(CRules rules)
	{
		var lua = new CLuaState();
		lua.OpenLibraries("base", "package", "table", "string", "math");
		CLuaGlobal global = CLuaGlobal.Create(lua);
		global.Add(new CLuaFiles(Path.GetTempPath));
		global.Add(new CLuaRules(rules));
		return lua;
	}

	private static object? Ask(CLuaState lua, string expression)
	{
		lua.Run(Encoding.Latin1.GetBytes("function __ask() return " + expression + " end"), "=test");
		return lua.Call("__ask", 1)[0];
	}

	[Fact]
	public void AFaithfulGameSaysSoAndHasNoFix()
	{
		using CLuaState lua = Open(new CRules());
		Assert.Equal(false, Ask(lua, "OpenHOI3.Enhanced"));
		Assert.Equal(true, Ask(lua, "next(OpenHOI3.Fixes) == nil"));
		Assert.Equal(true, Ask(lua, "type(OpenHOI3.Files) == 'table'"));
	}

	[Fact]
	public void AnEnhancedGameNamesTheFixesThatAreOn()
	{
		using CLuaState all = Open(new CRules(Array.Empty<EFix>()));
		Assert.Equal(true, Ask(all, "OpenHOI3.Enhanced"));
		Assert.Equal(true, Ask(all, "OpenHOI3.Fixes.minister_tech_decay"));

		using CLuaState without = Open(new CRules(new[] { EFix.MinisterTechDecay }));
		Assert.Equal(true, Ask(without, "OpenHOI3.Enhanced"));
		Assert.Equal(true, Ask(without, "OpenHOI3.Fixes.minister_tech_decay == nil"));
	}

	[Fact]
	public void TheScriptsAreToldTheGamesRulesNotTheFolders()
	{
		string root = Path.Combine(Path.GetTempPath(), "openhoi3-luarules-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(Path.Combine(root, "script"));
		Directory.CreateDirectory(Path.Combine(root, "common"));
		File.WriteAllText(Path.Combine(root, "common", "openhoi_enhanced.txt"), "");
		File.WriteAllText(Path.Combine(root, "script", "autoexec.lua"), "AtLoad = OpenHOI3.Fixes.minister_tech_decay");
		try
		{
			var scripts = new OpenHOI3.Lua.CAiScripts(OpenHOI3.Content.CDirectorySettings.At(root), _ => { });
			// The folders turn every fix on; a save of a game that went without one keeps going without it.
			OpenHOI3.Sim.CGameState saved = Game(new CRules(new[] { EFix.MinisterTechDecay }));
			Assert.Equal(true, scripts.Ask(saved, "AtLoad"));
			Assert.Equal(true, scripts.Ask(saved, "OpenHOI3.Enhanced and OpenHOI3.Fixes.minister_tech_decay == nil"));

			// A fix switched in the running game is told at the next call.
			saved.Rules.Set(EFix.MinisterTechDecay, true);
			Assert.Equal(true, scripts.Ask(saved, "OpenHOI3.Fixes.minister_tech_decay"));

			// Another game handed in is told its own.
			Assert.Equal(false, scripts.Ask(Game(new CRules()), "OpenHOI3.Enhanced"));
		}
		finally
		{
			Directory.Delete(root, recursive: true);
		}
	}

	private static OpenHOI3.Sim.CGameState Game(CRules rules)
	{
		var state = new OpenHOI3.Sim.CGameState(new OpenHOI3.Sim.CDate(1936, 1, 1),
			new[] { new OpenHOI3.Sim.Provinces.CProvince(0, "", isSea: false) },
			Array.Empty<OpenHOI3.Sim.Countries.CCountry>());
		state.Rules.CopyFrom(rules);
		return state;
	}
}
