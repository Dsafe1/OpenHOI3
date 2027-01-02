using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Lua;
using OpenHOI3.Lua.Global;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// The global <c>OpenHOI3</c> as a whole, against <c>docs/mechanics/mods.md</c>, section 6, and
/// <c>docs/mechanics/modwindows.md</c>, section 6: what every state holds, what the screens' state holds beside it -
/// the one list of the global's members, which fails when a member comes or goes without it - and that everything
/// there came through a part.
/// </summary>
public sealed class LuaGlobalTests : IDisposable
{
	/// <summary>What every state holds: all an AI script may count on.</summary>
	private static readonly string[] InEveryState = { "Enhanced", "Files", "Fixes", "Log" };

	/// <summary>What the screens' state holds beside those, once a mod's pages are loaded.</summary>
	private static readonly string[] ForThePages =
	{
		"CombatTally", "Conversion", "CountryFlags", "CountryModifiers", "CountryVariables", "DateOf", "DayNumber",
		"GlobalFlags", "Gui", "ImGui", "Interface", "LastCombats", "LeaderDetails", "Localise", "Logs", "Map", "Memory",
		"OffmapIc",
		"OrderOfBattle", "Playthrough", "Profile", "ProvinceDetails", "Refresh", "Reseed", "Rules", "Seed", "SetChoice",
		"SetConversion", "SetFix", "SetSliderAutomation", "SliderAutomation", "Sounds", "Statistics", "Today", "Trickleback", "Wiki", "Window",
	};

	/// <summary>The names under the global, sorted and joined.</summary>
	private const string Keys =
		"(function() local keys = {} for name in pairs(OpenHOI3) do keys[#keys + 1] = name end " +
		"table.sort(keys) return table.concat(keys, ',') end)()";

	/// <summary>How many globals are left of those a part's natives are handed over by.</summary>
	private const string Handovers =
		"(function() local count = 0 for name in pairs(_G) do " +
		"if type(name) == 'string' and string.sub(name, 1, #'" + CLuaGlobal.HandoverPrefix + "') == '" + CLuaGlobal.HandoverPrefix + "' " +
		"then count = count + 1 end end return count end)()";

	private readonly string _root = Path.Combine(Path.GetTempPath(), "ohoi-luaglobal-" + Guid.NewGuid().ToString("N"));
	private readonly List<string> _reports = new();

	public LuaGlobalTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "script", "openhoi", "windows"));
		File.WriteAllText(Path.Combine(_root, "script", "autoexec.lua"), "");
	}

	public void Dispose() => Directory.Delete(_root, recursive: true);

	private static object? Ask(CLuaState lua, string expression)
	{
		lua.Run(Encoding.Latin1.GetBytes("function __ask() return " + expression + " end"), "=test");
		return lua.Call("__ask", 1)[0];
	}

	private static string Sorted(IEnumerable<string> names) => string.Join(",", names.OrderBy(name => name, StringComparer.Ordinal));

	[Fact]
	public void EveryStateHoldsTheFirstStepAndNoMore()
	{
		using var scripts = new CAiScripts(CDirectorySettings.At(_root), _reports.Add);
		Assert.Equal(Sorted(InEveryState), Ask(scripts.Lua, Keys));
		Assert.Equal(new[] { "Files", "Enhanced", "Fixes", "Log" }, scripts.Global.Members);
		Assert.Equal(0.0, Ask(scripts.Lua, Handovers));
		Assert.Empty(_reports);
	}

	[Fact]
	public void TheScreensStateHoldsWhatThePagesAreGivenBesideIt()
	{
		CDirectorySettings directories = CDirectorySettings.At(_root);
		using var scripts = new CAiScripts(directories, _reports.Add);
		_ = new CLuaWindows(scripts, directories, key => key, _reports.Add);
		// What is in the table, what the parts say they put there, and the list above are one list.
		Assert.Equal(Sorted(InEveryState.Concat(ForThePages)), Ask(scripts.Lua, Keys));
		Assert.Equal(Sorted(InEveryState.Concat(ForThePages)), Sorted(scripts.Global.Members));
		Assert.Equal(scripts.Global.Members.Count, scripts.Global.Parts.Sum(part => part.Members.Count));
		Assert.Equal(0.0, Ask(scripts.Lua, Handovers));
		Assert.Empty(_reports);
	}

	[Fact]
	public void AMemberTwoPartsNameIsRefused()
	{
		using var lua = new CLuaState();
		lua.OpenLibraries("base", "table", "string");
		CLuaGlobal global = CLuaGlobal.Create(lua);
		global.Add(new CLuaFiles(() => _root));
		Assert.Throws<InvalidOperationException>(() => global.Add(new CLuaFiles(() => _root)));
		Assert.Equal(new[] { "Files" }, global.Members);
	}

	[Fact]
	public void APartWhoseLuaFailsIsNoPartAndLeavesNoNativeBehind()
	{
		using var lua = new CLuaState();
		lua.OpenLibraries("base", "table", "string");
		CLuaGlobal global = CLuaGlobal.Create(lua);
		Assert.Throws<CLuaException>(() => global.Add(new Broken()));
		Assert.Empty(global.Parts);
		Assert.Empty(global.Members);
		Assert.Equal(0.0, Ask(lua, Handovers));
	}

	/// <summary>A part whose glue raises an error after its native was handed over.</summary>
	private sealed class Broken : ILuaGlobalPart
	{
		public IReadOnlyList<string> Members { get; } = new[] { "Broken" };

		public IReadOnlyDictionary<string, CLuaFunction> Natives { get; } = new Dictionary<string, CLuaFunction>
		{
			["answer"] = call => call.Return(1.0),
		};

		public string Glue => "OpenHOI3.Broken = answer error('on purpose', 0)";
	}
}
