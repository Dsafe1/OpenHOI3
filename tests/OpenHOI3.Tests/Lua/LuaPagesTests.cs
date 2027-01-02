using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Logs;
using OpenHOI3.Content.Windows;
using OpenHOI3.Lua;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// The windows a mod defines, against <c>docs/mechanics/modwindows.md</c>: a page for each file of
/// <c>script/openhoi/windows</c>, in the menu's order; a file that fails being no page; a page gathering with the game
/// and drawing without it; a widget's answers; what a page left open ended for it; and a drawing that fails said in
/// the window until the page gathers again.
/// </summary>
public sealed class LuaPagesTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "ohoi-luapages-" + Guid.NewGuid().ToString("N"));
	private readonly List<string> _reports = new();
	private static readonly CCountryTag Ger = new("GER");

	public LuaPagesTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "script", "openhoi", "windows"));
		File.WriteAllText(Path.Combine(_root, "script", "autoexec.lua"), "");
	}

	public void Dispose() => Directory.Delete(_root, recursive: true);

	private void Page(string name, string lua)
	{
		string file = Path.Combine(_root, "script", "openhoi", "windows", name + ".lua");
		Directory.CreateDirectory(Path.GetDirectoryName(file)!);
		File.WriteAllText(file, lua);
	}

	[Fact]
	public void APageInASubfolderIsNamedByItsPathAndTheFolderSaysNothingOfItsTab()
	{
		Page("top", "return { order = 30, Draw = function() end }");
		Page("country/conversion", "return { order = 20, group = 'GROUP_COUNTRY', Draw = function() end }");
		Page("country/deep/flags", "return { order = 10, group = 'GROUP_INSPECTOR', Draw = function(data) OpenHOI3.ImGui.Text(data) end, " +
			"Collect = function() return 'gathered' end }");
		// Two folders may hold a file of one name: they are two pages.
		Page("stats/flags", "return { order = 40, Draw = function() end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			Assert.Equal(new[] { "country/deep/flags", "country/conversion", "top", "stats/flags" }, windows.Pages.Select(page => page.Name));
			Assert.Equal("GROUP_INSPECTOR", windows.Pages[0].Group);
			Assert.Equal("", windows.Pages[3].Group);
			Assert.Empty(_reports);
		}
	}

	private (CAiScripts Scripts, CLuaWindows Windows) Load()
	{
		CDirectorySettings directories = CDirectorySettings.At(_root);
		var scripts = new CAiScripts(directories, _reports.Add);
		return (scripts, new CLuaWindows(scripts, directories, key => key == "SOME_KEY" ? "Some text" : key, _reports.Add));
	}

	private static CGameState State()
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", false) }, new[] { germany });
		germany.Flags.Set("zeta_flag");
		germany.Flags.Set("Alpha_flag");
		germany.Flags.Set("cleared_flag");
		germany.Flags.Clear("cleared_flag");
		state.Flags.Set("world_flag");
		return state;
	}

	/// <summary>
	/// Between machines each player's page is about their own country, whichever of the played comes first; the game's own
	/// scripts are told the same country on every machine.
	/// </summary>
	[Fact]
	public void APageIsToldTheCountryPlayedOnThisMachineAndTheGamesOwnScriptsTheFirstPlayed()
	{
		Page("mine", "return { Collect = function() seen = tostring(CCurrentGameState.GetPlayer()) end, Draw = function() end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var england = new CCountryTag("ENG");
			var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", false) },
				new[] { new CCountry { Tag = Ger, Name = "", DefinitionFile = "" }, new CCountry { Tag = england, Name = "", DefinitionFile = "" } });
			state.Played.Add(Ger);
			state.Played.Add(england);

			windows.Collect(state, windows.Pages.Single(), england);
			Assert.Equal("ENG", scripts.Ask(state, "seen"));
			Assert.Equal("GER", scripts.Ask(state, "tostring(CCurrentGameState.GetPlayer())"));

			windows.Collect(state, windows.Pages.Single(), Ger);
			Assert.Equal("GER", scripts.Ask(state, "seen"));
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void EachFileOfTheFolderIsAPageInTheMenusOrder()
	{
		Page("second", "return { title = 'TITLE_B', order = 20, Draw = function() end }");
		Page("first", "return { title = 'TITLE_A', order = 10, Draw = function() end }");
		Page("also_second", "return { order = 20, Draw = function() end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			Assert.Equal(new[] { "first", "also_second", "second" }, windows.Pages.Select(page => page.Name));
			Assert.Equal(new CModPage("first", "TITLE_A", 10), windows.Pages[0]);
			Assert.Equal("", windows.Pages[1].Title);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageNamesItsTabAndTheTabsAreSortedByTheLowestPlaceAnyOfTheirPagesGives()
	{
		Page("flags", "return { title = 'FLAGS', order = 20, group = 'GROUP_INSPECTOR', group_order = 40, Draw = function() end }");
		Page("variables", "return { title = 'VARS', order = 10, group = 'GROUP_INSPECTOR', Draw = function() end }");
		Page("modifiers", "return { title = 'MODS', order = 5, group = 'GROUP_COUNTRY', group_order = 20, Draw = function() end }");
		Page("loose", "return { Draw = function() end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CModPage flags = windows.Pages.Single(page => page.Name == "flags");
			Assert.Equal("GROUP_INSPECTOR", flags.Group);
			Assert.Equal(40, flags.GroupOrder);
			Assert.Equal("", windows.Pages.Single(page => page.Name == "loose").Group);

			List<CModPageGroup> groups = CModPageGroup.Of(windows.Pages);
			// The pages naming no tab and the Inspector, one of whose pages gives no place, both stand at nought: by key.
			Assert.Equal(new[] { "", "GROUP_INSPECTOR", "GROUP_COUNTRY" }, groups.Select(group => group.Key));
			// A tab's pages by their own order.
			Assert.Equal(new[] { "variables", "flags" }, groups[1].Pages.Select(page => page.Name));
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void TabsAreSortedByPlaceAndThenByKey()
	{
		var pages = new[]
		{
			new CModPage("a", "", 0, "GROUP_STATS", 50),
			new CModPage("b", "", 0, "GROUP_SETUP", 10),
			new CModPage("c", "", 30, "GROUP_SETUP", 10),
			new CModPage("d", "", 30, "GROUP_HELP", 50),
			new CModPage("e", "", 20, "GROUP_SETUP", 10),
		};
		List<CModPageGroup> groups = CModPageGroup.Of(pages);
		Assert.Equal(new[] { "GROUP_SETUP", "GROUP_HELP", "GROUP_STATS" }, groups.Select(group => group.Key));
		Assert.Equal(new[] { "b", "e", "c" }, groups[0].Pages.Select(page => page.Name));
	}

	[Fact]
	public void AFileThatFailsOrDrawsNothingIsNoPageAndIsReported()
	{
		Page("broken", "return {{{");
		Page("drawless", "return { title = 'X' }");
		Page("nothing", "local x = 1");
		Page("good", "return { Draw = function() end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			Assert.Equal(new[] { "good" }, windows.Pages.Select(page => page.Name));
			Assert.Equal(3, _reports.Count);
			Assert.Contains(_reports, report => report.Contains("broken.lua"));
			Assert.Contains(_reports, report => report.Contains("drawless") && report.Contains("has no Draw function"));
			Assert.Contains(_reports, report => report.Contains("nothing") && report.Contains("does not return a table"));
		}
	}

	[Fact]
	public void APageThatAsksForTheEnginesTimingStartsItAndReadsItsHoursStepsAndFigures()
	{
		Page("profile", "local ImGui = OpenHOI3.ImGui local wanted return { "
			+ "Collect = function() if wanted == 'reset' then OpenHOI3.Profile.Reset() end "
			+ "if wanted == 'stop' then OpenHOI3.Profile.Stop() return nil end return OpenHOI3.Profile.Read() end, "
			+ "Draw = function(data) wanted = __wanted if data == nil then ImGui.Text('stopped') return end "
			+ "ImGui.Text('hours ' .. data.hours .. ' days ' .. data.days .. ' last ' .. #data.last) "
			+ "for _, step in ipairs(data.steps) do ImGui.Text(step.name .. ' ' .. step.calls .. ' ' .. tostring(step.part) .. ' [' .. step.parent .. ']') end "
			+ "for _, d in ipairs(data.decisions) do ImGui.Text('decision ' .. d.name .. ' ' .. d.orders .. ' ' .. d.taken .. ' ' "
			+ ".. tostring(d.ms >= d.ask_ms and d.ms >= d.most_ms)) end "
			+ "ImGui.Text('fps ' .. tostring(data.engine.fps) .. ' heap ' .. tostring(data.engine.managed_mb ~= nil)) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			windows.EngineFigures = () => new[] { ("fps", 60.0) };
			CGameState state = State();
			var simulation = new CSimulation(state);
			Assert.Null(state.Profile);

			// The first asking starts the profile; nothing has run under it yet.
			var canvas = new CRecordingCanvas();
			windows.Collect(state, windows.Pages[0], Ger);
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.NotNull(state.Profile);
			Assert.Equal(new[] { "Text hours 0 days 0 last 0", "Text fps 60 heap true" }, canvas.Calls);

			// A day and an hour: 24 hours that turn no day, one that does, each kept; and a step and a part of one.
			simulation.RunHours(25);
			state.Profile!.Steps.Clear();
			// A part is the step's it was timed in; one timed in no step has none.
			string was = state.Profile.Begin("CSupply.RunDaily");
			state.Profile.Add(CTickProfile.PartPrefix + "the carrying", 2000);
			state.Profile.Add("CSupply.RunDaily", 5000);
			state.Profile.End(was);
			state.Profile.Add("  of which loose", 1000);
			// A decision's orders by its name: two of one, the second refused, and one of another that took less in all.
			state.Profile.AddDecision("anschluss", 4000, 1000, taken: true);
			state.Profile.AddDecision("anschluss", 2000, 2000, taken: false);
			state.Profile.AddDecision("danzig_or_war", 100, 50, taken: true);
			canvas.Calls.Clear();
			windows.Collect(state, windows.Pages[0], Ger);
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				"Text hours 24 days 1 last 25", "Text CSupply.RunDaily 1 false []", "Text the carrying 1 true [CSupply.RunDaily]",
				"Text loose 1 true []", "Text decision anschluss 2 1 true", "Text decision danzig_or_war 1 1 true",
				"Text fps 60 heap true",
			}, canvas.Calls);

			// Reset forgets what was counted; Stop ends the profile.
			scripts.Lua.SetGlobal("__wanted", "reset");
			windows.Draw(windows.Pages[0], Ger, new CRecordingCanvas());
			canvas.Calls.Clear();
			windows.Collect(state, windows.Pages[0], Ger);
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal("Text hours 0 days 0 last 0", canvas.Calls[0]);
			scripts.Lua.SetGlobal("__wanted", "stop");
			windows.Draw(windows.Pages[0], Ger, new CRecordingCanvas());
			windows.Collect(state, windows.Pages[0], Ger);
			Assert.Null(state.Profile);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsTheProgramsMemoryAndHasAReportWrittenAsItDraws()
	{
		Page("memory", "local ImGui = OpenHOI3.ImGui return { Collect = function() return {} end, "
			+ "Draw = function() local m = OpenHOI3.Memory.Read() "
			+ "ImGui.Text('own ' .. m.private_mb .. ' heap ' .. m.managed_mb .. ' video ' .. tostring(m.video_mb)) "
			+ "ImGui.Text('report ' .. tostring(OpenHOI3.Memory.Report())) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			const long Mb = 1024 * 1024;
			var figures = new OpenHOI3.Content.Memory.CMemoryFigures(5199 * Mb, 2164 * Mb, 2800 * Mb, 810 * Mb, 1258 * Mb, 1412, 6);
			windows.MemoryFigures = () => figures;
			CGameState state = State();

			// With no screen behind it there are no figures of an engine's and nothing to write a report: both answer nil.
			var canvas = new CRecordingCanvas();
			windows.Collect(state, windows.Pages[0], Ger);
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "Text own 5199 heap 810 video nil", "Text report nil" }, canvas.Calls);

			// The screen's figures and its report's path, asked for as the page draws.
			int written = 0;
			windows.MemoryFigures = () => figures with { Video = 2100 * Mb, Textures = 0, Buffers = 0, Objects = 0, Resources = 0, Nodes = 0 };
			windows.MemoryReport = () => "logs/memory-" + ++written + ".log";
			canvas.Calls.Clear();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "Text own 5199 heap 810 video 2100", "Text report logs/memory-1.log" }, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsTheClassesThereAreMostOfAndTheLargestObjects()
	{
		Page("objects", "local ImGui = OpenHOI3.ImGui return { Collect = function() return {} end, "
			+ "Draw = function() local o = OpenHOI3.Memory.Objects() if o == nil then ImGui.Text('none') return end "
			+ "for _, c in ipairs(o.numerous) do ImGui.Text(c.name .. ' x ' .. c.count) end "
			+ "for _, l in ipairs(o.largest) do ImGui.Text(l.name .. ' ' .. l.mb .. ' ' .. tostring(l.about)) end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			var canvas = new CRecordingCanvas();
			windows.Collect(state, windows.Pages[0], Ger);
			// No screen behind it: nothing to list.
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "Text none" }, canvas.Calls);

			windows.MemoryTop = () => new OpenHOI3.Content.Memory.CMemoryTop(
				new[] { ("Godot.MeshInstance3D", 18553), ("Godot.ShaderMaterial", 12818) },
				new[]
				{
					new OpenHOI3.Content.Memory.CMemoryObject("ImageTexture 2048 x 2048 Rgba8", 16 * 1024 * 1024, true),
					// A name with a tab or a line break of its own stays one record.
					new OpenHOI3.Content.Memory.CMemoryObject("Image 'a\tb\nc'", 1024 * 1024 + 524288, false),
				});
			canvas.Calls.Clear();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				"Text Godot.MeshInstance3D x 18553", "Text Godot.ShaderMaterial x 12818",
				"Text ImageTexture 2048 x 2048 Rgba8 16 true", "Text Image 'a b c' 1.5 false",
			}, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsACountrysVariablesAndTheModifiersItWasGiven()
	{
		Page("inspect", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function(player) return { v = OpenHOI3.CountryVariables(player), m = OpenHOI3.CountryModifiers(player), "
			+ "none = #OpenHOI3.CountryVariables('XXX') + #OpenHOI3.CountryModifiers('XXX') } end, "
			+ "Draw = function(data) "
			+ "for _, v in ipairs(data.v) do ImGui.Text(v.name .. '=' .. v.value) end "
			+ "for _, m in ipairs(data.m) do ImGui.Text(m.name .. '|' .. m.expires .. '|' .. tostring(m.never)) end "
			+ "ImGui.Text('none ' .. data.none) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			CCountry germany = state.Countries[0];
			germany.Variables["zeta"] = new CFixedPoint(12050);
			germany.Variables["Alpha"] = new CFixedPoint(3000);
			germany.Variables["nought"] = CFixedPoint.Zero;
			// Thirty days from 1 January 1936, and one that never ends: a date in year one.
			germany.EventModifiers.Add(OpenHOI3.Sim.Modifiers.CTimedModifier.Given(state, new OpenHOI3.Sim.Modifiers.CModifier("second_given"), 30));
			germany.EventModifiers.Add(OpenHOI3.Sim.Modifiers.CTimedModifier.Given(state, new OpenHOI3.Sim.Modifiers.CModifier("for_ever"), -1));

			var canvas = new CRecordingCanvas();
			windows.Collect(state, windows.Pages[0], Ger);
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				// The variables by name without case, one at nought among them; the modifiers in the order given.
				"Text Alpha=3", "Text nought=0", "Text zeta=12.05",
				"Text second_given|1936.1.31 0:00|false", "Text for_ever|1.1.1 0:00|true",
				"Text none 0",
			}, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageDrawsPanesAPictureAndAsksTheKeyboardAndTheClipboard()
	{
		Page("panes", "local ImGui = OpenHOI3.ImGui return { Draw = function() "
			+ "if ImGui.BeginPanes('two', 2) then ImGui.TableSetupColumn('left', 280) ImGui.TableSetupColumn('right') "
			+ "ImGui.TableNextRow() ImGui.TableNextColumn() "
			+ "if ImGui.IsWindowFocused() and ImGui.IsKeyPressed('DownArrow') and not ImGui.IsKeyPressed('UpArrow') then ImGui.SetScrollHereY(1) end "
			+ "ImGui.TableNextColumn() "
			+ "local w, h = ImGui.ImageSize('gfx/a.tga') ImGui.Image('gfx/a.tga', w * 2, h * 2) "
			+ "local none = ImGui.ImageSize('gfx/missing.png') ImGui.Text('none ' .. none) "
			+ "ImGui.SetClipboardText('copied') "
			// Left open: the panes are a table, and are ended for the page as one.
			+ "end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas { Focused = true };
			canvas.Keys.Add("DownArrow");
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				"BeginTable two 2 panes", "TableSetupColumn left 280", "TableSetupColumn right", "TableNextRow", "TableNextColumn",
				"SetScrollHereY 1", "TableNextColumn", "Image gfx/a.tga 128 64", "Text none 0", "SetClipboardText copied", "EndTable",
			}, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageDrawsATableSortedByTheHeadingClicked()
	{
		Page("sorted", "local ImGui = OpenHOI3.ImGui return { Draw = function() "
			+ "if ImGui.BeginSortedTable('rows', 3) then ImGui.TableSetupColumn('name') "
			+ "ImGui.TableSetupColumn('time', 80, 'start largest') ImGui.TableSetupColumn('note', 0, 'never') ImGui.TableHeadersRow() "
			+ "local column, largest = ImGui.TableSort() ImGui.Text(column .. ' ' .. tostring(largest)) ImGui.EndTable() end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			// A page counts the columns from one; nought is no column, which a canvas that sorts nothing answers.
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				"BeginTable rows 3 sorted", "TableSetupColumn name", "TableSetupColumn time 80 LargestFirst, Starts",
				"TableSetupColumn note Never", "TableHeadersRow", "Text 0 false", "EndTable",
			}, canvas.Calls);

			var clicked = new CRecordingCanvas { Sort = (1, true) };
			windows.Draw(windows.Pages[0], Ger, clicked);
			Assert.Contains("Text 2 true", clicked.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsAndSetsTheWindowsOwnSettings()
	{
		Page("options", "local ImGui, Window = OpenHOI3.ImGui, OpenHOI3.Window return { Draw = function() "
			+ "ImGui.Text(Window.Key() .. ' ' .. Window.Theme() .. ' ' .. Window.Scale() .. ' ' .. tostring(Window.Capturing()) .. ' ' .. table.concat(Window.Themes(), ',')) "
			+ "Window.SetTheme('light') Window.SetScale(1.25) Window.CaptureKey() Window.CancelCapture() Window.ResetLayout() "
			+ "ImGui.Text(Window.Theme() .. ' ' .. tostring(OpenHOI3.ImGui.WindowSetting)) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				"Text Insert dark 1 false dark,light,classic",
				"SetWindowSetting theme light", "SetWindowSetting scale 1.25", "SetWindowSetting key capture",
				"SetWindowSetting key cancel", "SetWindowSetting layout reset",
				// They are the window's, under OpenHOI3.Window, and not among the widgets.
				"Text light nil",
			}, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageDrawsALineThroughAListOfValuesHoweverLong()
	{
		// Nine thousand values: more than a call of the Lua's takes as arguments, which is why they cross as one text.
		Page("plots", "local ImGui = OpenHOI3.ImGui return { Draw = function() "
			+ "ImGui.PlotLines('##a', { 1, 2.5, -3 }, 0, 90, 'three') "
			+ "local long = {} for i = 1, 9000 do long[i] = i end "
			+ "ImGui.PlotLines('##b', long) ImGui.PlotLines('##c', {}) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(3, canvas.Calls.Count);
			Assert.Equal("PlotLines ##a 1,2,-3 90 three", canvas.Calls[0]);
			Assert.StartsWith("PlotLines ##b 1,2,3,", canvas.Calls[1]);
			Assert.EndsWith(",8999,9000 0 ", canvas.Calls[1]);
			Assert.Equal("PlotLines ##c  0 ", canvas.Calls[2]);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void WhatTheLuaPostsAsAPageGathersIsThePagesOrderAndNotTheGamesOutbox()
	{
		// The original's own way of setting a variable, as BlackICE's data functions do it.
		Page("sets", "local ImGui = OpenHOI3.ImGui local want = false return { "
			+ "Collect = function(player) if want then want = false "
			+ "CCurrentGameState.Post(CSetVariableCommand(CCountryDataBase.GetTag(player), CString('national_focus'), CFixedPoint(3))) end "
			+ "return {} end, "
			+ "Draw = function() if ImGui.Button('set') then want = true OpenHOI3.Refresh() end "
			+ "local changed, value = ImGui.InputFloat('##n', 2.5, 2) ImGui.ProgressBar(0.25, 0, '25%') "
			+ "ImGui.Text(tostring(ImGui.IsItemDeactivatedAfterEdit())) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			var canvas = new CRecordingCanvas();
			canvas.Pressed.Add("set");
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "Button set", "InputFloat ##n 2500 2", "ProgressBar 25 25%", "Text false" }, canvas.Calls);
			Assert.True(windows.TakeRefresh());
			Assert.Empty(windows.TakePosted());

			windows.Collect(state, windows.Pages[0], Ger);
			Assert.Empty(state.Outbox);
			var posted = Assert.IsType<OpenHOI3.Sim.Commands.CSetVariableCommand>(Assert.Single(windows.TakePosted()));
			Assert.Equal(Ger, posted.Country);
			Assert.Equal("national_focus", posted.Name);
			Assert.Equal(CFixedPoint.FromInt(3), posted.Value);
			// Nothing was changed by the gathering itself: the order is the screen's to post.
			Assert.False(state.Countries[0].Variables.ContainsKey("national_focus"));
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void ANativePageHandsItsWindowWhatItGatheredAsJsonAndDoesWhatItsKeysAsk()
	{
		// A page whose window a mod declares: docked in the in-game interface, with no Fill; the window is handed what its
		// Collect answered, and its Act posts the original's command as a press in Collect would.
		Page("bar", "local got = '' return { window = 'bar_window', host = 'hud', dock = 'Dock', "
			+ "Collect = function(player) return { days = 120.5, name = 'Ground \\\"Forces\\\"', tiers = { 90, 360 }, on = true, got = got } end, "
			+ "Act = function(action, value, player) got = action .. '=' .. value "
			+ "CCurrentGameState.Post(CSetVariableCommand(CCountryDataBase.GetTag(player), CString('national_focus'), CFixedPoint(tonumber(value)))) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CModPage page = Assert.Single(windows.Pages);
			Assert.True(page.IsNative);
			Assert.Equal(("hud", "Dock"), (page.Host, page.Dock));
			CGameState state = State();
			windows.Collect(state, page, Ger);
			string json = windows.Shown(page)!;
			using (System.Text.Json.JsonDocument read = System.Text.Json.JsonDocument.Parse(json))
			{
				System.Text.Json.JsonElement root = read.RootElement;
				Assert.Equal(120.5, root.GetProperty("days").GetDouble());
				Assert.Equal("Ground \"Forces\"", root.GetProperty("name").GetString());
				Assert.Equal(new[] { 90.0, 360.0 }, root.GetProperty("tiers").EnumerateArray().Select(e => e.GetDouble()));
				Assert.True(root.GetProperty("on").GetBoolean());
			}
			// Filled with no Fill: nothing, and no failure.
			windows.Fill(page, Ger, null!);
			windows.Act(state, page, Ger, "focus", "4");
			var posted = Assert.IsType<OpenHOI3.Sim.Commands.CSetVariableCommand>(Assert.Single(windows.TakePosted()));
			Assert.Equal(CFixedPoint.FromInt(4), posted.Value);
			Assert.Empty(state.Outbox);
			windows.Collect(state, page, Ger);
			Assert.Contains("\"got\":\"focus=4\"", windows.Shown(page));
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void AScreenPageNamesItsScreenAndTheKeyThatOpensIt()
	{
		Page("bice", "return { window = 'bice_window', screen = 'bice', shortcut = 'F9', Collect = function(player) return {} end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CModPage page = Assert.Single(windows.Pages);
			Assert.Equal(("bice", "F9", ""), (page.Screen, page.Shortcut, page.Host));
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsAProvincesOwnFiguresInThousandths()
	{
		Page("province", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function() return { a = OpenHOI3.ProvinceDetails(1), none = OpenHOI3.ProvinceDetails(99) } end, "
			+ "Draw = function(data) local a = data.a "
			+ "ImGui.Text(a.id .. ' ' .. a.supply_pool .. ' ' .. a.fuel_pool .. ' ' .. a.metal .. ' ' .. a.manpower .. ' ' .. a.leadership) "
			+ "ImGui.Text(a.modifiers.local_ic .. ' ' .. a.modifiers.local_rares .. ' ' .. a.modifiers.local_oil) "
			+ "ImGui.Text(tostring(data.none)) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
			var province = new CProvince(1, "Essen", false) { Manpower = new CFixedPoint(340), Leadership = new CFixedPoint(1250) };
			province.Pool[OpenHOI3.Sim.Economy.EGoods.Supplies] = new CFixedPoint(12500);
			province.Pool[OpenHOI3.Sim.Economy.EGoods.Fuel] = new CFixedPoint(700);
			province.CurrentProducing[OpenHOI3.Sim.Economy.EGoods.Metal] = new CFixedPoint(3000);
			province.Modifier.Set("local_ic", new CFixedPoint(50));
			province.Modifier.Set("local_rare_materials", new CFixedPoint(250));
			var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", false), province }, new[] { germany });

			var canvas = new CRecordingCanvas();
			windows.Collect(state, windows.Pages[0], Ger);
			windows.Draw(windows.Pages[0], Ger, canvas);
			// Thousandths throughout, as the mod's own data divides them; nil for a number the map has not.
			Assert.Equal(new[] { "Text 1 12500 700 3000 340 1250", "Text 50 250 0", "Text nil" }, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsACountrysOrderOfBattleEveryUnitWithTheOneOverIt()
	{
		Page("oob", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function(player) return { units = OpenHOI3.OrderOfBattle(player), none = #OpenHOI3.OrderOfBattle('XXX') } end, "
			+ "Draw = function(data) for _, u in ipairs(data.units) do "
			+ "ImGui.Text(u.id .. ' ' .. u.parent .. ' ' .. u.branch .. ' ' .. u.kind .. ' ' .. u.name .. ' ' .. u.province .. ' ' "
			+ ".. (u.leader and (u.leader.name .. ' ' .. u.leader.skill .. '/' .. u.leader.max_skill) or 'nobody') .. ' ' "
			+ ".. u.supply .. ' ' .. u.dug_in .. ' [' .. u.orders .. '] ' .. #u.regiments) end "
			+ "ImGui.Text('none ' .. data.none) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			CCountry germany = state.Countries[0];
			var corps = new OpenHOI3.Sim.Units.CUnit(OpenHOI3.Sim.Units.EUnitKind.Corps, Ger) { Id = 5, Location = 1861, Name = "I. A.K." };
			corps.Leader = new OpenHOI3.Sim.Leaders.CLeader(7) { Name = "Schroth", Skill = 3, MaxSkill = 7 };
			// A name with the game's colour escapes in it, a unit under another, one told to do neither.
			var division = new OpenHOI3.Sim.Units.CUnit(OpenHOI3.Sim.Units.EUnitKind.Division, Ger)
			{
				Id = 9, Location = 1527, Name = "§Y1. Kavallerie-Brigade§W", Parent = corps, DigIn = new CFixedPoint(2500),
				MayReinforce = false, MayUpgrade = false, IsPrioritised = true, SuppliesReceived = new CFixedPoint(500),
			};
			corps.Children.Add(division);
			var fleet = new OpenHOI3.Sim.Units.CUnit(OpenHOI3.Sim.Units.EUnitKind.Navy, Ger) { Id = 12, Location = 30, Name = "Baltische Flotte" };
			germany.Units.Add(corps);
			germany.Units.Add(fleet);

			var canvas = new CRecordingCanvas();
			windows.Collect(state, windows.Pages[0], Ger);
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				// A unit before what stands under it; the top ones in the country's own order.
				"Text 5 0 land Corps I. A.K. 1861 Schroth 3/7 1 0 [reinforcing upgrading] 0",
				"Text 9 5 land Division 1. Kavallerie-Brigade 1527 nobody 0.5 2.5 [priority] 0",
				"Text 12 0 naval Fleet Baltische Flotte 30 nobody 1 0 [reinforcing upgrading] 0",
				"Text none 0",
			}, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsWhereALeaderIs()
	{
		Page("leader", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function() return { a = OpenHOI3.LeaderDetails(7), b = OpenHOI3.LeaderDetails(8), c = OpenHOI3.LeaderDetails(9) } end, "
			+ "Draw = function(data) "
			+ "ImGui.Text(tostring(data.a.active) .. ' ' .. data.a.unit_name .. ' ' .. data.a.province_id) "
			+ "ImGui.Text(tostring(data.b.active) .. ' ' .. tostring(data.b.unit_name) .. ' ' .. tostring(data.b.province_id)) "
			+ "ImGui.Text(tostring(data.c)) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			CCountry germany = state.Countries[0];
			var commanding = new OpenHOI3.Sim.Leaders.CLeader(7) { Country = Ger };
			commanding.Unit = new OpenHOI3.Sim.Units.CUnit(OpenHOI3.Sim.Units.EUnitKind.Army, Ger) { Id = 1, Location = 1861, Name = "Heeresgruppe" };
			var idle = new OpenHOI3.Sim.Leaders.CLeader(8) { Country = Ger };
			state.Leaders[7] = commanding;
			state.Leaders[8] = idle;
			germany.ActiveLeaders.Add(commanding);

			var canvas = new CRecordingCanvas();
			windows.Collect(state, windows.Pages[0], Ger);
			windows.Draw(windows.Pages[0], Ger, canvas);
			// In service with a unit; known and out of service with none; and no leader of that number.
			Assert.Equal(new[] { "Text true Heeresgruppe 1861", "Text false nil nil", "Text nil" }, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageAsksToGatherAgainAsItDrawsAndTheAskingIsTakenOnce()
	{
		Page("asks", "local ImGui = OpenHOI3.ImGui return { Draw = function() "
			+ "if ImGui.Button('again') then OpenHOI3.Refresh() end "
			+ "local w, h = ImGui.GetContentRegionAvail() "
			+ "local changed, text = ImGui.InputTextMultiline('##box', 'two\\nlines', -1, h / 2, true) "
			+ "ImGui.Text(tostring(changed) .. ' ' .. w) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.False(windows.TakeRefresh());
			Assert.Equal(new[] { "Button again", "InputTextMultiline ##box 'two\nlines' -1 150 True", "Text false 400" }, canvas.Calls);

			canvas.Pressed.Add("again");
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.True(windows.TakeRefresh());
			Assert.False(windows.TakeRefresh());
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageGathersWithTheGameAndDrawsWhatItGathered()
	{
		Page("flags", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function(player) return { tag = player, flags = OpenHOI3.CountryFlags(player), world = OpenHOI3.GlobalFlags() } end, "
			+ "Draw = function(data, player) if data == nil then ImGui.Text('nothing yet') return end "
			+ "ImGui.Text(OpenHOI3.Localise('SOME_KEY') .. ' ' .. data.tag .. ' ' .. player) "
			+ "if ImGui.BeginTable('flags', 1) then for _, name in ipairs(data.flags) do "
			+ "ImGui.TableNextRow() ImGui.TableNextColumn() ImGui.Text(name) end ImGui.EndTable() end "
			+ "ImGui.Text(table.concat(data.world, ',')) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CModPage page = windows.Pages[0];
			var canvas = new CRecordingCanvas();
			// Before it has gathered, a page draws with nothing.
			windows.Draw(page, Ger, canvas);
			Assert.Equal(new[] { "Text nothing yet" }, canvas.Calls);

			windows.Collect(State(), page, Ger);
			canvas.Calls.Clear();
			windows.Draw(page, Ger, canvas);
			// The flags sorted by name without case, a cleared one left out.
			Assert.Equal(new[]
			{
				"Text Some text GER GER", "BeginTable flags 1",
				"TableNextRow", "TableNextColumn", "Text Alpha_flag",
				"TableNextRow", "TableNextColumn", "Text zeta_flag",
				"EndTable", "Text world_flag",
			}, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void AWidgetThatTakesAValueAnswersWhetherItChangedAndTheValue()
	{
		Page("widgets", "local ImGui = OpenHOI3.ImGui local text, ticked, choice, pressed = 'old', false, 1, 0 return { "
			+ "Draw = function() local changed "
			+ "changed, text = ImGui.InputText('Filter', text) "
			+ "changed, ticked = ImGui.Checkbox('Auto', ticked) "
			+ "changed, choice = ImGui.Combo('Mode', choice, { 'a', 'b', 'c' }) "
			+ "if ImGui.Button('Refresh') then pressed = pressed + 1 end "
			+ "ImGui.Text(text .. ' ' .. tostring(ticked) .. ' ' .. choice .. ' ' .. pressed) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal("Text old false 1 0", canvas.Calls[^1]);
			Assert.Contains("Combo Mode 0 [a,b,c]", canvas.Calls);

			canvas.Calls.Clear();
			canvas.Typed["Filter"] = "new";
			canvas.Pressed.UnionWith(new[] { "Auto", "Mode", "Refresh" });
			windows.Draw(windows.Pages[0], Ger, canvas);
			// The combo's choice is counted from one on the page's side.
			Assert.Equal("Text new true 3 1", canvas.Calls[^1]);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsTheLogAsItDrawsTheLinesAfterTheLastItHas()
	{
		Page("logs", "local ImGui = OpenHOI3.ImGui local had = 0 return { Draw = function() "
			+ "local read = OpenHOI3.Logs.Read(had) ImGui.Text('from ' .. read.first .. ' to ' .. read.last) "
			+ "for _, line in ipairs(read.lines) do ImGui.Text(line.number .. ' ' .. line.kind .. ' ' .. line.time .. ' ' .. line.text) "
			+ "had = line.number end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var time = new DateTime(2026, 11, 30, 9, 5, 7);
			windows.LogLines = new CLogLines(3);
			windows.LogLines.Add(ELogKind.Info, "lost", time);
			windows.LogLines.Add(ELogKind.Warning, "LUA Error: 100% wrong", time);
			windows.LogLines.Add(ELogKind.Error, "failed\n   at: here (file.cs:12)", time);
			windows.LogLines.Add(ELogKind.Problem, "events/a.txt:4: 'limit' is no condition [UnknownKey]", time);

			// Drawn, not gathered: the log is not the game's, and the oldest line is gone with the ring full.
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				"Text from 2 to 4",
				"Text 2 warning 09:05:07 LUA Error: 100% wrong",
				"Text 3 error 09:05:07 failed\n   at: here (file.cs:12)",
				"Text 4 problem 09:05:07 events/a.txt:4: 'limit' is no condition [UnknownKey]",
			}, canvas.Calls);

			// The next frame reads only what is new.
			windows.LogLines.Add(ELogKind.Info, "new", time);
			canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "Text from 3 to 5", "Text 5 info 09:05:07 new" }, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageInspectsTheInterfaceAsItDrawsChangesAnElementsFontAndPicksOne()
	{
		Page("uifonts", "local ImGui = OpenHOI3.ImGui local UI = OpenHOI3.Interface return { Draw = function() "
			+ "local under = UI.UnderMouse() if under == nil then ImGui.Text('nothing inspects') return end "
			+ "ImGui.Text('held ' .. tostring(under.held) .. ', ' .. #under.elements) "
			+ "for _, e in ipairs(under.elements) do ImGui.Text(e.id .. ' ' .. e.name .. ' ' .. e.kind .. ' ' .. e.file .. ':' .. e.line "
			+ ".. ' ' .. tostring(e.takes_mouse) .. ' ' .. tostring(e.shown) .. ' ' .. tostring(e.has_font) .. ' [' .. e.font .. '/' .. e.declared_font .. '] ' .. e.text) end "
			+ "for _, f in ipairs(UI.Fonts()) do ImGui.Text('font ' .. f.name .. ' ' .. tostring(f.true_type) .. ' ' .. f.file) end "
			+ "ImGui.Text('set ' .. tostring(UI.SetFont(2, 'vic_22', false)) .. ' ' .. tostring(UI.SetFont(1, 'vic_22', true)) .. ' ' .. tostring(UI.SetFont(2, 'nothing'))) "
			+ "ImGui.Text('now ' .. UI.Element(2).font .. ', changed ' .. UI.Changed()) "
			+ "ImGui.Text('restored ' .. UI.Restore() .. ', ' .. UI.Element(2).font .. ', gone ' .. tostring(UI.Element(9))) "
			+ "UI.Pick() ImGui.Text('picking ' .. tostring(UI.Picking()) .. ', picked ' .. tostring(UI.TakePicked())) "
			+ "UI.CancelPick() ImGui.Text('picking ' .. tostring(UI.Picking())) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			// No screen, nothing to inspect: a tool's.
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "Text nothing inspects" }, canvas.Calls);

			// Drawn, not gathered: the interface is the screen's and not the game's.
			var inspector = new CFakeInterfaceInspector();
			windows.Inspector = inspector;
			canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				"Text held false, 2",
				"Text 1 topbar windowType interface/topbar.gui:3 true true false [/] ",
				// A line break in the text crosses as a space; a tab and the colour escapes as they are.
				"Text 2 ic_number instantTextBoxType interface/topbar.gui:40 false true true [Arial12/Arial12] §G21§W/21\tand more",
				"Text font Arial12 false interface/core.gfx",
				"Text font vic_22 true ",
				// A window draws no text and is changed nowhere; a font no file declares is nil.
				"Text set 1 0 nil",
				"Text now vic_22, changed 1",
				"Text restored 1, Arial12, gone nil",
				"Text picking true, picked nil",
				"Text picking false",
			}, canvas.Calls);

			// Held while the mouse is over a page, and an element picked on the interface is taken once.
			inspector.Held = true;
			inspector.Picked = 2;
			canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal("Text held true, 2", canvas.Calls[0]);
			Assert.Equal("Text picking true, picked 2", canvas.Calls[^2]);
			Assert.Null(inspector.Picked);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageListsTheSoundsSetsAVolumeAndTriesASoundAsItDraws()
	{
		Page("sounds", "local ImGui = OpenHOI3.ImGui local S = OpenHOI3.Sounds return { Draw = function() "
			+ "ImGui.Text(table.concat(S.List(), ',')) "
			+ "S.SetVolume('click', 40) ImGui.Text('click ' .. S.Volume('click') .. ', ding ' .. S.Volume('ding')) "
			+ "ImGui.Text('play ' .. tostring(S.Play('ding')) .. ' ' .. tostring(S.Playing('ding'))) "
			+ "S.Stop('ding') ImGui.Text('stopped ' .. tostring(S.Playing('ding'))) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			// A tool has no sounds: an empty list, every volume full and nothing played.
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "Text ", "Text click 100, ding 100", "Text play false false", "Text stopped false" }, canvas.Calls);

			var sounds = new CFakeSoundVolumes();
			windows.SoundVolumes = sounds;
			canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "Text click,ding", "Text click 40, ding 100", "Text play true true", "Text stopped false" }, canvas.Calls);
			Assert.Equal(40, sounds.Volume("click"));
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageDrawsOnlyTheRowsOfALongListInViewAndALoopLeftEarlyIsEnded()
	{
		Page("clipped", "local ImGui = OpenHOI3.ImGui return { Draw = function() "
			+ "for first, last in ImGui.ListClipper(3, 20) do for i = first, last do ImGui.Text('row ' .. i) end end "
			+ "for first, last in ImGui.ListClipper(5) do ImGui.Text(first .. '-' .. last) break end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				"ListClipperBegin 3 20", "ListClipperStep 0 3", "Text row 1", "Text row 2", "Text row 3", "ListClipperStep done",
				// Left in its first run: ended with the drawing, as anything a page leaves open is.
				"ListClipperBegin 5 0", "ListClipperStep 0 5", "Text 1-5", "ListClipperEnd",
			}, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void WhatAPageLeftOpenIsEndedForItAndAScopeThatDidNotOpenIsNot()
	{
		Page("open", "local ImGui = OpenHOI3.ImGui return { Draw = function() "
			+ "ImGui.PushID('row') ImGui.BeginChild('list', 0, 100) "
			+ "if ImGui.BeginTabBar('tabs') then if ImGui.BeginTabItem('one') then ImGui.BeginTable('t', 2) end end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			// Ended the last begun first.
			Assert.Equal(new[] { "EndTable", "EndTabItem", "EndTabBar", "EndChild", "PopID" }, canvas.Calls.TakeLast(5));

			// With every scope answering shut, only what is ended whatever it answered is ended: the child and the id.
			canvas = new CRecordingCanvas { ScopesOpen = false };
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "PushID row", "BeginChild list 0 100", "BeginTabBar tabs", "EndChild", "PopID" }, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageColoursALabelAndAColourItLeftPushedIsPoppedForIt()
	{
		Page("colours", "local ImGui = OpenHOI3.ImGui return { Draw = function() "
			+ "ImGui.PushStyleColor('Text', 0.5, 0.25, 0.25, 1) ImGui.Selectable('unled', false) ImGui.PopStyleColor() "
			+ "ImGui.PushStyleColor('Text', 1, 0, 0) ImGui.PushStyleColor('Button', 0, 0, 1, 1) ImGui.PopStyleColor(2) "
			+ "ImGui.BeginChild('list', 0, 100) ImGui.PushStyleColor('Text', 0, 1, 0, 1) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[]
			{
				"PushStyleColor Text 0.5 0.25 0.25 1", "Selectable unled False", "PopStyleColor",
				// The alpha is the library's opaque where none is given; a count pops so many.
				"PushStyleColor Text 1 0 0 1", "PushStyleColor Button 0 0 1 1", "PopStyleColor", "PopStyleColor",
				// Left pushed inside a child: popped before the child is ended, which the library asks of a window's colours.
				"BeginChild list 0 100", "PushStyleColor Text 0 1 0 1", "PopStyleColor", "EndChild",
			}, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void AColourTheLibraryHasNotIsPushedAsNothingAndItsPopIsToldSo()
	{
		Page("nocolour", "local ImGui = OpenHOI3.ImGui return { Draw = function() "
			+ "ImGui.Text(tostring(ImGui.PushStyleColor('" + CRecordingCanvas.NoSuchColour + "', 1, 0, 0, 1))) ImGui.PopStyleColor(1000000) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "PushStyleColor NoSuchColour 1 0 0 1", "Text false" }, canvas.Calls);
			Assert.Contains(_reports, report => report.Contains("nocolour") && report.Contains("did not begin"));
		}
	}

	[Fact]
	public void ADrawingThatFailsIsSaidInTheWindowUntilThePageGathersAgain()
	{
		Page("failing", "local ImGui = OpenHOI3.ImGui local broken = true return { "
			+ "Collect = function() broken = false return {} end, "
			+ "Draw = function() ImGui.BeginTable('t', 1) if broken then error('it broke') end ImGui.Text('fine') ImGui.EndTable() end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CModPage page = windows.Pages[0];
			var canvas = new CRecordingCanvas();
			windows.Draw(page, Ger, canvas);
			// The table it had begun is ended for it; the failure is reported once.
			Assert.Equal(new[] { "BeginTable t 1", "EndTable" }, canvas.Calls);
			Assert.Single(_reports);
			Assert.Contains("it broke", _reports[0]);

			// From then on its window says why, and its Lua is not run - nothing more is reported.
			canvas.Calls.Clear();
			windows.Draw(page, Ger, canvas);
			windows.Draw(page, Ger, canvas);
			Assert.Equal(2, canvas.Calls.Count);
			Assert.All(canvas.Calls, call => Assert.StartsWith("TextWrapped ", call));
			Assert.Contains("it broke", canvas.Calls[0]);
			Assert.Single(_reports);

			// Gathered again, it is tried again.
			windows.Collect(State(), page, Ger);
			canvas.Calls.Clear();
			windows.Draw(page, Ger, canvas);
			Assert.Equal(new[] { "BeginTable t 1", "Text fine", "EndTable" }, canvas.Calls);
		}
	}

	[Fact]
	public void APageReadsACountrysConversionsAndOrdersOneSetWhileItDraws()
	{
		Page("conversion", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function(player) return OpenHOI3.Conversion(player) end, "
			+ "Draw = function(data, player) "
			+ "ImGui.Text(tostring(data.played) .. ' ' .. tostring(data.energy_conversion.own) .. ' ' .. data.energy_conversion.per_day "
			+ ".. ' ' .. data.crude_oil_conversion.keep .. ' ' .. data.energy_floor) "
			+ "if ImGui.Button('Apply') then "
			+ "ImGui.Text(tostring(OpenHOI3.SetConversion(player, 'crude_oil', true, 20, 100.5, 0))) "
			+ "ImGui.Text(tostring(OpenHOI3.SetConversion(player, 'coal', true, 1, 1, 1))) end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
			CCountry germany = state.Country(Ger)!;
			germany.EnergyConversion.Set(true, CFixedPoint.FromInt(30), CFixedPoint.Zero, CFixedPoint.Zero);
			germany.CrudeOilConversion.Set(false, CFixedPoint.Zero, CFixedPoint.Parse("12.5"), CFixedPoint.Zero);
			CModPage page = windows.Pages[0];
			windows.Collect(state, page, Ger);

			var canvas = new CRecordingCanvas();
			windows.Draw(page, Ger, canvas);
			// Nobody plays it; the energy's setting its own at 30 a day; the crude oil's keep; no IC, so no floor.
			Assert.Equal("Text false true 30 12.5 0", canvas.Calls[0]);
			Assert.Empty(windows.TakePosted());

			// A button pressed: the order is kept for the screen to post, and one that names no conversion is refused.
			canvas.Calls.Clear();
			canvas.Pressed.Add("Apply");
			windows.Draw(page, Ger, canvas);
			Assert.Equal(new[] { "Text true", "Text false" }, canvas.Calls.TakeLast(2));
			var posted = windows.TakePosted();
			Assert.Single(posted);
			Assert.Empty(windows.TakePosted());

			// Posted, it sets what it names and no more.
			posted[0].Execute(state);
			Assert.True(germany.CrudeOilConversion.Own);
			Assert.Equal(CFixedPoint.FromInt(20), germany.CrudeOilConversion.PerDay);
			Assert.Equal(CFixedPoint.Parse("100.5"), germany.CrudeOilConversion.Keep);
			Assert.Equal(CFixedPoint.FromInt(30), germany.EnergyConversion.PerDay);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsThePlayersSliderAutomationAndOrdersALevel()
	{
		Page("sliders", "return { window = 'w', "
			+ "Collect = function(player) return { mine = OpenHOI3.SliderAutomation(player), "
			+ "nobodys = tostring(OpenHOI3.SliderAutomation('XXX')) } end, "
			+ "Act = function(action, value, player) Answered = tostring(OpenHOI3.SetSliderAutomation(player, value)) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			CModPage page = windows.Pages[0];

			// Nobody plays it: it has no automation of a player's.
			windows.Collect(state, page, Ger);
			Assert.DoesNotContain("mine", windows.Shown(page));

			state.Played.Add(Ger);
			state.AutomationOf(Ger).Sliders = 2;
			windows.Collect(state, page, Ger);
			Assert.Contains("\"level\":2", windows.Shown(page));
			Assert.Contains("\"delegated\":false", windows.Shown(page));
			Assert.Contains("\"nobodys\":\"nil\"", windows.Shown(page));

			// A level there is none of is no order; one there is waits for the screen to post it, and sets that level.
			windows.Act(state, page, Ger, "set", "4");
			windows.Act(state, page, Ger, "set", "1.5");
			windows.Act(state, page, Ger, "set", "-1");
			Assert.Empty(windows.TakePosted());
			windows.Act(state, page, Ger, "set", "0");
			OpenHOI3.Sim.Commands.CCommand order = Assert.Single(windows.TakePosted());
			Assert.Equal(2, state.AutomationOf(Ger).Sliders);
			Assert.True(order.MayExecute(state));
			order.Execute(state);
			Assert.Equal(0, state.AutomationOf(Ger).Sliders);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsTheGamesRulesAndSwitchesAFixWhereItsMachineMay()
	{
		Page("fixes", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function(player) return OpenHOI3.Rules() end, "
			+ "Draw = function(data, player) "
			+ "ImGui.Text(tostring(data.enhanced) .. ' ' .. tostring(data.may_change) .. ' ' .. #data.fixes) "
			+ "for _, fix in ipairs(data.fixes) do "
			+ "if fix.name == 'minister_tech_decay' or fix.name == 'tech_repair_cost' then "
			+ "ImGui.Text(fix.name .. ' ' .. tostring(fix.on) .. ' ' .. tostring(fix.at_load)) end end "
			+ "if ImGui.Button('Off') then "
			+ "ImGui.Text(tostring(OpenHOI3.SetFix('minister_tech_decay', false))) "
			+ "ImGui.Text(tostring(OpenHOI3.SetFix('no_such_fix', false))) end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
			CModPage page = windows.Pages[0];
			windows.Collect(state, page, Ger);
			var canvas = new CRecordingCanvas();
			windows.Draw(page, Ger, canvas);
			int fixes = OpenHOI3.Sim.Rules.CFixes.All.Count();
			// Every fix by its name, in the names' order: on, and whether it acts only as the files are read. One that
			// does is on by the folders' rules and not the game's own - and these folders have no rules file.
			Assert.Equal(new[] { $"Text true true {fixes}", "Text minister_tech_decay true false", "Text tech_repair_cost false true" },
				canvas.Calls.Take(3));

			// The order is kept for the screen to post; a name that is no fix is none.
			canvas.Calls.Clear();
			canvas.Pressed.Add("Off");
			windows.Draw(page, Ger, canvas);
			Assert.Equal(new[] { "Text true", "Text false" }, canvas.Calls.TakeLast(2));
			var posted = windows.TakePosted();
			Assert.Single(posted);
			Assert.True(posted[0].MayExecute(state));
			posted[0].Execute(state);
			Assert.False(state.Rules.Has(OpenHOI3.Sim.Rules.EFix.MinisterTechDecay));
			Assert.Equal("enhanced without minister_tech_decay", state.Rules.Text);

			// Gathered again, the page sees it off.
			windows.Collect(state, page, Ger);
			canvas.Calls.Clear();
			canvas.Pressed.Clear();
			windows.Draw(page, Ger, canvas);
			Assert.Contains("Text minister_tech_decay false false", canvas.Calls);

			// On a machine that is not the host's the page is told so and its order is not taken.
			windows.MayGiveHostOrders = () => false;
			windows.Collect(state, page, Ger);
			canvas.Calls.Clear();
			canvas.Pressed.Add("Off");
			windows.Draw(page, Ger, canvas);
			Assert.StartsWith("Text true false ", canvas.Calls[0]);
			Assert.Equal("Text false", canvas.Calls[^2]);
			Assert.Empty(windows.TakePosted());
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsTheGamesChoicesAndSwitchesOneWhereItsMachineMay()
	{
		Page("choices", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function(player) return OpenHOI3.Rules() end, "
			+ "Draw = function(data, player) "
			+ "ImGui.Text(tostring(data.may_change) .. ' ' .. #data.choices) "
			+ "for _, choice in ipairs(data.choices) do ImGui.Text(choice.name .. ' ' .. tostring(choice.on)) end "
			+ "if ImGui.Button('On') then "
			+ "ImGui.Text(tostring(OpenHOI3.SetChoice('sub_surprise_per_ship', true))) "
			+ "ImGui.Text(tostring(OpenHOI3.SetChoice('minister_tech_decay', true))) end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(Array.Empty<OpenHOI3.Sim.Rules.EFix>(),
				new[] { OpenHOI3.Sim.Rules.EChoice.AiLendsNoUnits }));
			CModPage page = windows.Pages[0];
			windows.Collect(state, page, Ger);
			var canvas = new CRecordingCanvas();
			windows.Draw(page, Ger, canvas);
			// Every choice by its name, in the names' order, and whether the game is played with it.
			int choices = OpenHOI3.Sim.Rules.CChoices.All.Count();
			Assert.Equal(new[]
			{
				$"Text true {choices}", "Text ai_lends_no_units true", "Text air_defence_counts false",
				"Text air_reserve_rebase false", "Text amphibious_defence false",
			}, canvas.Calls.Take(5));

			// The order is kept for the screen to post; a name that is no choice - a fix's - is none.
			canvas.Calls.Clear();
			canvas.Pressed.Add("On");
			windows.Draw(page, Ger, canvas);
			Assert.Equal(new[] { "Text true", "Text false" }, canvas.Calls.TakeLast(2));
			var posted = windows.TakePosted();
			Assert.Single(posted);
			Assert.True(posted[0].MayExecute(state));
			posted[0].Execute(state);
			Assert.Equal("enhanced with ai_lends_no_units sub_surprise_per_ship", state.Rules.Text);

			// Gathered again, the page sees it on.
			windows.Collect(state, page, Ger);
			canvas.Calls.Clear();
			canvas.Pressed.Clear();
			windows.Draw(page, Ger, canvas);
			Assert.Contains("Text sub_surprise_per_ship true", canvas.Calls);

			// On a machine that is not the host's the page is told so and its order is not taken.
			windows.MayGiveHostOrders = () => false;
			windows.Collect(state, page, Ger);
			canvas.Calls.Clear();
			canvas.Pressed.Add("On");
			windows.Draw(page, Ger, canvas);
			Assert.Equal($"Text false {choices}", canvas.Calls[0]);
			Assert.Equal("Text false", canvas.Calls[^2]);
			Assert.Empty(windows.TakePosted());
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsTheGamesSeedAndSeedsItAgainWhereItsMachineMay()
	{
		Page("seed", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function(player) return OpenHOI3.Seed() end, "
			+ "Draw = function(data, player) "
			+ "ImGui.Text(tostring(data.seed) .. ' ' .. tostring(data.may_change)) "
			+ "if ImGui.Button('Reseed') then "
			+ "ImGui.Text(tostring(OpenHOI3.Reseed(1234))) "
			+ "ImGui.Text(tostring(OpenHOI3.Reseed(-1))) "
			+ "ImGui.Text(tostring(OpenHOI3.Reseed(1.5))) "
			+ "ImGui.Text(type(OpenHOI3.Reseed())) end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			state.Seed = 77;
			CModPage page = windows.Pages[0];
			windows.Collect(state, page, Ger);
			var canvas = new CRecordingCanvas();
			windows.Draw(page, Ger, canvas);
			Assert.Equal("Text 77 true", canvas.Calls[0]);

			// The seed given is ordered; one that is no whole number of 32 bits is none; none given, one drawn at random.
			canvas.Calls.Clear();
			canvas.Pressed.Add("Reseed");
			windows.Draw(page, Ger, canvas);
			Assert.Equal(new[] { "Text 1234", "Text nil", "Text nil", "Text number" }, canvas.Calls.TakeLast(4));
			var posted = windows.TakePosted();
			Assert.Equal(2, posted.Count);
			Assert.Equal(1234u, Assert.IsType<OpenHOI3.Sim.Commands.CReseedCommand>(posted[0]).Seed);
			Assert.IsType<OpenHOI3.Sim.Commands.CReseedCommand>(posted[1]);
			posted[0].Execute(state);
			windows.Collect(state, page, Ger);
			canvas.Calls.Clear();
			canvas.Pressed.Clear();
			windows.Draw(page, Ger, canvas);
			Assert.Equal("Text 1234 true", canvas.Calls[0]);

			// On a machine that is not the host's the page is told so and its order is not taken.
			windows.MayGiveHostOrders = () => false;
			windows.Collect(state, page, Ger);
			canvas.Calls.Clear();
			canvas.Pressed.Add("Reseed");
			windows.Draw(page, Ger, canvas);
			Assert.Equal("Text 1234 false", canvas.Calls[0]);
			Assert.Equal(new[] { "Text nil", "Text nil", "Text nil", "Text nil" }, canvas.Calls.TakeLast(4));
			Assert.Empty(windows.TakePosted());
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void ASeedDrawnAtRandomIsAWholeNumberOfThirtyTwoBitsAndTheyDoNotShareTheirLeadingBits()
	{
		// Thirty-two presses in a row: each seed whole and in range, and their two highest bits not all alike - which a seed
		// from the clock's ticks, folded, would have been, every one of an afternoon beginning with the same figure.
		Page("seeds", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function(player) return OpenHOI3.Seed() end, "
			+ "Draw = function(data, player) "
			+ "if ImGui.Button('Draw') then local tops, whole = {}, true "
			+ "for i = 1, 32 do local s = OpenHOI3.Reseed() "
			+ "if s == nil or s < 0 or s > 4294967295 or math.floor(s) ~= s then whole = false else tops[math.floor(s / 1073741824)] = true end end "
			+ "local count = 0 for _ in pairs(tops) do count = count + 1 end "
			+ "ImGui.Text(tostring(whole) .. ' ' .. tostring(count > 1)) end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			CModPage page = windows.Pages[0];
			windows.Collect(state, page, Ger);
			var canvas = new CRecordingCanvas();
			canvas.Pressed.Add("Draw");
			windows.Draw(page, Ger, canvas);
			Assert.Equal("Text true true", canvas.Calls[^1]);
			Assert.Equal(32, windows.TakePosted().Count);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageReadsACountrysOffMapIcAndItsTrickleback()
	{
		Page("figures", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function(player) return { ic = OpenHOI3.OffmapIc('ger'), back = OpenHOI3.Trickleback(player), "
			+ "none = tostring(OpenHOI3.OffmapIc('XXX')) .. tostring(OpenHOI3.Trickleback('XXX')) } end, "
			+ "Draw = function(data) ImGui.Text(data.ic .. ' ' .. data.back * 1000 .. ' ' .. data.none) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			CCountry germany = state.Country(Ger)!;
			germany.OffmapIc = 12;
			germany.Modifier.Set("casualty_trickleback", CFixedPoint.Parse("0.2"));
			germany.Technology.Set("casualty_trickleback", CFixedPoint.Parse("0.05"));
			CModPage page = windows.Pages[0];
			windows.Collect(state, page, Ger);

			var canvas = new CRecordingCanvas();
			windows.Draw(page, Ger, canvas);
			Assert.Equal("Text 12 250 nilnil", canvas.Calls[0]);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageDrawsSeveralSeriesIntoOneFrameEachWithItsFirstStepAndColour()
	{
		Page("plots", "local ImGui = OpenHOI3.ImGui return { Draw = function() "
			+ "ImGui.PlotMany('##all', { { first = 10, colour = { 1, 0, 0, 1 }, values = { 1, 2, 3 } }, "
			+ "{ first = 12, values = { 7, 8 } }, { first = 1, values = {} } }, 260) "
			+ "ImGui.PlotMany('##none', {}) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			// A series with no colour is white; one with no values is left out.
			Assert.Equal(new[] { "PlotMany ##all 260 10:1/0/0/1:1,2,3 | 12:1/1/1/1:7,8", "PlotMany ##none 0 " }, canvas.Calls);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APlotAnswersTheStepUnderTheMouseAndTakesItsAxesAndATooltipLeftOpenIsEnded()
	{
		Page("plots", "local ImGui = OpenHOI3.ImGui return { Draw = function() "
			+ "local step = ImGui.PlotMany('##all', { { first = 10, values = { 1, 2, 3 } } }, 90, "
			+ "{ x = 'Date', y = 'mixed', from = 'a', to = 'b' }) "
			+ "ImGui.Text(tostring(step)) "
			+ "if step ~= nil then ImGui.BeginTooltip() ImGui.Text('day ' .. step) end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages[0], Ger, canvas);
			// The mouse elsewhere: nil.
			Assert.Equal(new[] { "PlotMany ##all 90 10:1/1/1/1:1,2,3 axes Date/mixed/a/b", "Text nil" }, canvas.Calls);
			canvas.Calls.Clear();
			canvas.PlotStep = 11;
			windows.Draw(windows.Pages[0], Ger, canvas);
			Assert.Equal(new[] { "PlotMany ##all 90 10:1/1/1/1:1,2,3 axes Date/mixed/a/b", "Text 11", "BeginTooltip",
				"Text day 11", "EndTooltip" }, canvas.Calls);
		}
	}

	[Fact]
	public void APageReadsTheStatisticsRecordAndAsksForItWrittenOut()
	{
		Page("stats", "local ImGui = OpenHOI3.ImGui return { "
			+ "Collect = function(player) local series = OpenHOI3.Statistics.Series(player, 'prod__TotalIc') "
			+ "return { on = OpenHOI3.Statistics.Collecting(), names = #OpenHOI3.Statistics.Names(), "
			+ "countries = table.concat(OpenHOI3.Statistics.Countries(), ','), "
			+ "first = series and series.first_day, values = series and table.concat(series.values, ' '), "
			+ "none = tostring(OpenHOI3.Statistics.Series('XXX', 'prod__TotalIc')) .. tostring(OpenHOI3.Statistics.Series(player, 'nothing')) } end, "
			+ "Draw = function(data) ImGui.Text(tostring(data.on) .. ' ' .. data.countries .. ' ' .. tostring(data.first) .. ' ' "
			+ ".. tostring(data.values) .. ' ' .. data.none .. ' ' .. tostring(data.names > 40)) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
			CCountry germany = state.Country(Ger)!;
			var kept = new OpenHOI3.Sim.Statistics.CCountryStatistics { FirstDayNumber = state.Date.DayNumber, Year = state.Date.Year };
			OpenHOI3.Sim.Statistics.CStatisticSeries series = state.Statistics.Series(state);
			kept.Rows = Enumerable.Range(0, series.Count).Select(_ => new long[OpenHOI3.Sim.Statistics.CStatistics.DaysInYear]).ToArray();
			int day = state.Date.DayNumber - new CDate(state.Date.Year, 1, 1).DayNumber;
			// Kept in hundredths: 258 and 258.5 IC.
			kept.Rows[series.IndexOf("prod__TotalIc")][day] = 25800;
			kept.Rows[series.IndexOf("prod__TotalIc")][day + 1] = 25850;
			kept.EndDay = day + 2;
			state.Statistics.Countries[germany.Tag] = kept;

			CModPage page = windows.Pages[0];
			windows.Collect(state, page, Ger);
			var canvas = new CRecordingCanvas();
			windows.Draw(page, Ger, canvas);
			Assert.Equal($"Text true GER {state.Date.DayNumber} 258 258.5 nilnil true", canvas.Calls[0]);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageAsksThePlaythroughRecordAboutAUnitAndFindsRowsByAText()
	{
		Page("history", "local ImGui = OpenHOI3.ImGui local P = OpenHOI3.Playthrough return { "
			+ "Collect = function(player) local unit = P.Unit(7) "
			+ "return { on = P.Recording(), name = unit.created.name, owner = unit.created.owner, province = unit.created.province, "
			+ "moves = #P.UnitMoves(7), date = unit.created.date, reason = P.Names().reason[unit.removed.reason], "
			+ "german = #P.Find('unit_created', 'owner', 'GER'), none = #P.Find('unit_created', 'owner', 'XXX'), "
			+ "columns = table.concat(P.Tables().unit_moved, ','), later = #P.UnitMoves(7, 30) } end, "
			+ "Draw = function(data) ImGui.Text(tostring(data.on) .. ' ' .. data.name .. ' ' .. data.owner .. ' ' .. data.province .. ' ' "
			+ ".. data.moves .. ' ' .. data.date .. ' ' .. data.reason .. ' ' .. data.german .. ' ' .. data.none .. ' ' "
			+ ".. data.columns .. ' ' .. data.later) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
			OpenHOI3.Sim.Playthrough.CPlaythrough record = state.Playthrough;
			int ger = record.Texts.Of("GER");
			record.TableNamed("unit_created")!.Add(0, 7, ger, (int)OpenHOI3.Sim.Units.EUnitKind.Division, 1861,
				record.Texts.Of("infantry_brigade"), record.Texts.Of("7.Panzer"), 0);
			record.TableNamed("unit_created")!.Add(5, 8, ger, (int)OpenHOI3.Sim.Units.EUnitKind.Division, 1861, 0, 0, 0);
			record.TableNamed("unit_moved")!.Add(10, 7, 1862);
			record.TableNamed("unit_moved")!.Add(40, 7, 1863);
			record.TableNamed("unit_moved")!.Add(50, 8, 1863);
			record.TableNamed("unit_removed")!.Add(60, 7, ger, 1863, (int)OpenHOI3.Sim.Units.EUnitRemoval.Shattered, 0);

			CModPage page = windows.Pages[0];
			windows.Collect(state, page, Ger);
			var canvas = new CRecordingCanvas();
			windows.Draw(page, Ger, canvas);
			Assert.Equal("Text true 7.Panzer GER 1861 2 0.1.1 Shattered 2 0 unit,province 1", canvas.Calls[0]);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageAsksAWarsNameOfTheWarAndTheRecordKeepsNone()
	{
		Page("wars", "local ImGui = OpenHOI3.ImGui local P = OpenHOI3.Playthrough return { "
			+ "Collect = function(player) local war = P.War(2) "
			+ "return { name = war.name, attacker = war.started.attacker, kept = tostring(war.started.name), none = tostring(P.War(9).name) } end, "
			+ "Draw = function(data) ImGui.Text(data.name .. ' ' .. data.attacker .. ' ' .. data.kept .. ' ' .. data.none) end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CGameState state = State();
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
			state.Wars.Add(new OpenHOI3.Sim.Wars.CWar("Spanish Civil War"));
			state.Wars.Add(new OpenHOI3.Sim.Wars.CWar("Second World War"));
			OpenHOI3.Sim.Playthrough.CPlaythrough record = state.Playthrough;
			record.TableNamed("war_started")!.Add(0, 2, record.Texts.Of("GER"), record.Texts.Of("POL"));

			CModPage page = windows.Pages[0];
			windows.Collect(state, page, Ger);
			var canvas = new CRecordingCanvas();
			windows.Draw(page, Ger, canvas);
			// The name is the war's, asked as the page collects; the record's row has none, and a war not there has none.
			Assert.Equal("Text Second World War GER nil nil", canvas.Calls[0]);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void APageThatNamesAWindowIsANativeOneWithItsHostAndOpenerAndNeedsAFillCollectOrActFunction()
	{
		Page("sliders", "return { title = 'T', window = 'my_window', host = 'production', opener = 'my_opener', Fill = function() end }");
		Page("plain", "return { Draw = function() end }");
		Page("broken", "return { window = 'other', Draw = function() end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CModPage native = windows.Pages.Single(page => page.Name == "sliders");
			Assert.True(native.IsNative);
			Assert.Equal(("my_window", "production", "my_opener"), (native.Window, native.Host, native.Opener));
			Assert.False(windows.Pages.Single(page => page.Name == "plain").IsNative);
			// A window named and nothing to fill it with: no page.
			Assert.DoesNotContain(windows.Pages, page => page.Name == "broken");
			Assert.Single(_reports, report => report.Contains("names a window and has no Fill, Collect or Act function"));
		}
	}

	[Fact]
	public void ANativePageFillsItsWindowFromWhatItGatheredAndReadsWhatThePlayerDid()
	{
		Page("form", "local Gui = OpenHOI3.Gui local typed = '' return { window = 'w', "
			+ "Collect = function(player) return { tag = player } end, "
			+ "Fill = function(data, player) "
			+ "Gui.SetText('title', data.tag .. ' ' .. player) "
			+ "if Gui.Edited('amount') then typed = Gui.Text('amount') end "
			+ "Gui.SetText('echo', typed) "
			+ "if Gui.Pressed('apply') then Gui.SetEnabled('apply', false) Gui.SetRows('list', 'entry', 3) Gui.SetText('list#2/name', 'second') end "
			+ "Gui.SetChecked('tick', not Gui.Checked('tick')) "
			+ "Gui.SetColor('swatch', 255, 0, 0) Gui.SetColour('swatch', 0, 128, 0, 64) "
			+ "Gui.SetVisible('extra', false) Gui.SetTooltip('help', 'Help') Gui.SetFrame('icon', 2) "
			+ "if typed == 'bye' then Gui.Close() end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CModPage page = windows.Pages[0];
			windows.Collect(State(), page, Ger);
			var canvas = new CRecordingNativeCanvas();
			canvas.Ticked.Add("tick");
			windows.Fill(page, Ger, canvas);
			Assert.Equal(new[]
			{
				"SetText title GER GER", "SetText echo ", "SetChecked tick False", "SetColour swatch 255 0 0 255",
				"SetColour swatch 0 128 0 64", "SetVisible extra False", "SetTooltip help Help", "SetFrame icon 2",
			}, canvas.Calls);

			// Typed into and pressed: each is answered once.
			canvas.Calls.Clear();
			canvas.Texts["amount"] = "bye";
			canvas.EditedOnce.Add("amount");
			canvas.PressedOnce.Add("apply");
			windows.Fill(page, Ger, canvas);
			Assert.Contains("SetText echo bye", canvas.Calls);
			Assert.Contains("SetEnabled apply False", canvas.Calls);
			Assert.Contains("SetRows list entry 3", canvas.Calls);
			Assert.Contains("SetText list#2/name second", canvas.Calls);
			Assert.Equal("Close", canvas.Calls[^1]);
			Assert.Empty(canvas.PressedOnce);
			Assert.Empty(_reports);
		}
	}

	[Fact]
	public void ANativePageThatFailsIsReportedOnceAndNotFilledUntilItGathersAgain()
	{
		Page("bad", "local Gui = OpenHOI3.Gui local fills = 0 return { window = 'w', "
			+ "Fill = function() fills = fills + 1 Gui.SetText('count', tostring(fills)) if fills == 1 then error('broke', 0) end end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			CModPage page = windows.Pages[0];
			var canvas = new CRecordingNativeCanvas();
			windows.Fill(page, Ger, canvas);
			windows.Fill(page, Ger, canvas);
			Assert.Equal(new[] { "SetText count 1" }, canvas.Calls);
			Assert.Single(_reports, report => report.Contains("broke"));

			windows.Collect(State(), page, Ger);
			windows.Fill(page, Ger, canvas);
			Assert.Equal(new[] { "SetText count 1", "SetText count 2" }, canvas.Calls);
		}
	}

	[Fact]
	public void APageThatAsksTheGameWhileItDrawsFailsAndOneThatEndsWhatItDidNotBeginIsToldSo()
	{
		Page("asks", "return { Draw = function() local date = CCurrentGameState.GetCurrentDate() end }");
		Page("ends", "local ImGui = OpenHOI3.ImGui return { Draw = function() ImGui.EndTable() end }");
		(CAiScripts scripts, CLuaWindows windows) = Load();
		using (scripts)
		{
			var canvas = new CRecordingCanvas();
			windows.Draw(windows.Pages.Single(page => page.Name == "asks"), Ger, canvas);
			windows.Draw(windows.Pages.Single(page => page.Name == "ends"), Ger, canvas);
			// Nothing reached the canvas from either: no game to ask, and an end with nothing open is passed over.
			Assert.Empty(canvas.Calls);
			Assert.Equal(2, _reports.Count);
			Assert.Contains(_reports, report => report.Contains("ends") && report.Contains("did not begin"));
		}
	}
}
