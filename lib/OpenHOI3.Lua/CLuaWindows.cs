using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Windows;
using OpenHOI3.Lua.Global;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Lua;

/// <summary>
/// The windows a mod defines for an enhanced game, as its Lua gives them (<c>docs/mechanics/modwindows.md</c>). Every
/// <c>.lua</c> file of <c>script/openhoi/windows</c>, over all the layers, is a page: the file returns a table with
/// the key of its name (<c>title</c>), its place on the menu (<c>order</c>), and two functions -
/// <c>Collect(player)</c>, which reads the game and answers whatever the page will show, and
/// <c>Draw(data, player)</c>, which draws that with <c>OpenHOI3.ImGui</c> (<see cref="CLuaImGui"/>). So a page is
/// added by adding its file, and nothing lists the pages in one place a submod would have to overwrite. The folder's
/// subfolders are walked too, for a mod to keep its pages in order by: a page's name is its path below the folder,
/// and a folder says nothing of the tab a page stands under.
///
/// The two are apart because a page is drawn every frame, the frames in which the game's hours run beside it among
/// them: <c>Draw</c> is given no game to ask, and reads only what <c>Collect</c> kept when the game stood still.
/// The pages run in a Lua state the screens have for themselves, never the one the AI's ministers run in.
///
/// What a page is given under <c>OpenHOI3</c> is put there here, before the first page is run: the second step of
/// <see cref="CLuaGlobal"/>, a part a subject, listed in the constructor.
/// </summary>
public sealed class CLuaWindows : IModPages
{
	/// <summary>The folder a mod keeps its pages in, a file a page.</summary>
	public const string Folder = "script/openhoi/windows";

	/// <summary>
	/// The Lua the pages are kept and called through: each page's table by its name, and what its <c>Collect</c> last
	/// answered. No part of the global - a page never sees these.
	/// </summary>
	private const string Glue = @"
local pages, data = {}, {}
function __ohoi_window_register(name, page)
	if type(page) ~= 'table' then error('the page ' .. name .. ' does not return a table', 0) end
	-- A page that names a window is a native one and fills it, or hands it what to show; any other draws itself.
	local native = type(page.window) == 'string' and page.window ~= ''
	if native and type(page.Fill) ~= 'function' and type(page.Collect) ~= 'function'
		and type(page.Act) ~= 'function' then
		error('the page ' .. name .. ' names a window and has no Fill, Collect or Act function', 0)
	end
	if not native and type(page.Draw) ~= 'function' then error('the page ' .. name .. ' has no Draw function', 0) end
	pages[name] = page
	return tostring(page.title or ''), tonumber(page.order) or 0, tostring(page.group or ''), tonumber(page.group_order) or 0,
		native and page.window or '', tostring(page.host or ''), tostring(page.opener or ''), tostring(page.dock or ''),
		tostring(page.screen or ''), tostring(page.shortcut or '')
end
function __ohoi_window_fill(name, player)
	local page = pages[name]
	if type(page.Fill) == 'function' then page.Fill(data[name], player) end
end
-- A value as JSON, for a declared window: a table whose keys run 1 to n an array, any other an object; what JSON cannot hold null.
local function json(value, depth)
	local kind = type(value)
	if kind == 'boolean' then return value and 'true' or 'false' end
	if kind == 'number' then
		if value ~= value or value == math.huge or value == -math.huge then return '0' end
		return string.format('%.10g', value)
	end
	if kind == 'string' then
		return '""' .. value:gsub('[%c""\\]', function(c) return string.format('\\u%04x', string.byte(c)) end) .. '""'
	end
	if kind ~= 'table' or depth > 16 then return 'null' end
	local n = #value
	local parts = {}
	if n > 0 then
		for i = 1, n do parts[i] = json(value[i], depth + 1) end
		return '[' .. table.concat(parts, ',') .. ']'
	end
	for key, item in pairs(value) do
		local k = type(key)
		if k == 'string' or k == 'number' then
			parts[#parts + 1] = json(tostring(key), depth + 1) .. ':' .. json(item, depth + 1)
		end
	end
	return '{' .. table.concat(parts, ',') .. '}'
end
function __ohoi_window_shown(name)
	return json(data[name], 0)
end
function __ohoi_window_act(name, player, action, value)
	local page = pages[name]
	if type(page.Act) == 'function' then page.Act(action, value, player) end
end
function __ohoi_window_collect(name, player)
	local page = pages[name]
	if type(page.Collect) == 'function' then data[name] = page.Collect(player) end
end
function __ohoi_window_draw(name, player)
	pages[name].Draw(data[name], player)
end";

	private readonly CAiScripts _scripts;
	private readonly Action<string> _report;
	private readonly List<CModPage> _pages = new();

	/// <summary>Why each page's drawing failed, shown in its window until the page is gathered again.</summary>
	private readonly Dictionary<string, string> _failed = new(StringComparer.Ordinal);

	/// <summary>The game the parts' reads are answered from while a page gathers, and the orders the pages gave.</summary>
	private readonly CLuaPageGame _game = new();

	// The parts this class speaks to after they are added; the others only answer the pages.
	private readonly CLuaPageCalls _calls;
	private readonly CLuaFixSwitches _fixes;
	private readonly CLuaReseed _reseed;
	private readonly CLuaProfile _profile;
	private readonly CLuaLogs _logs = new();
	private readonly CLuaMemory _memory = new();
	private readonly CLuaInterface _interface = new();
	private readonly CLuaSounds _sounds = new();
	private readonly CLuaImGui _widgets = new();
	private readonly CLuaGui _gui = new();

	/// <summary>A page's file as Lua runs it: made the game's character set where its mod writes UTF-8 (<c>CModLuaSource</c>).</summary>
	private readonly Content.Charsets.CModLuaSource _source;

	/// <param name="scripts">The Lua state the screens have for themselves, the install's scripts loaded.</param>
	/// <param name="localise">The localisation, which a page asks through <c>OpenHOI3.Localise</c>.</param>
	public CLuaWindows(CAiScripts scripts, CDirectorySettings directories, Func<string, string> localise, Action<string>? report = null)
	{
		_scripts = scripts;
		_report = report ?? CDiagnostics.Warn;
		_source = new Content.Charsets.CModLuaSource(directories, _report);
		_calls = new CLuaPageCalls(localise);
		// The rules the folders give a new game, which a fix that acts as the files are read went by.
		_fixes = new CLuaFixSwitches(_game, Content.Rules.CRulesReader.Read(directories, _ => { }));
		_reseed = new CLuaReseed(_game);
		_profile = new CLuaProfile(_game);

		// The global's second step (CLuaGlobal): what a page is given, beside the Files, Enhanced and Fixes every state
		// has. Each Add is a part, under the members it puts under OpenHOI3; no part leans on another.
		CLuaGlobal global = scripts.Global;
		try
		{
			// What a page asks of the screen that shows it: Localise, Refresh, Wiki.
			global.Add(_calls);

			// What a page reads of the game, in its Collect:
			// CountryFlags, GlobalFlags, CountryVariables, CountryModifiers, OffmapIc, Trickleback
			global.Add(new CLuaCountryReads(_game));
			// LeaderDetails, ProvinceDetails, OrderOfBattle
			global.Add(new CLuaDetails(_game));
			// Today, DayNumber, DateOf
			global.Add(new CLuaDates(_game));
			// CombatTally, LastCombats
			global.Add(new CLuaCombats(_game));
			// Statistics
			global.Add(new CLuaStatistics(_game, directories.UserFolder));
			// Playthrough
			global.Add(new CLuaPlaythrough(_game, localise));

			// A read and the order that changes what it reads: Conversion, SetConversion; SliderAutomation, SetSliderAutomation;
			// Rules, SetFix; Seed, Reseed.
			global.Add(new CLuaConversions(_game));
			global.Add(new CLuaSliderAutomation(_game));
			global.Add(_fixes);
			global.Add(_reseed);

			// The program itself and not the game: Profile, Logs, Memory, Interface, Sounds.
			global.Add(_profile);
			global.Add(_logs);
			global.Add(_memory);
			global.Add(_interface);
			global.Add(_sounds);

			// What a page shows itself with: ImGui and Window for one that draws, Gui for one that fills a window.
			global.Add(_widgets);
			global.Add(_gui);
		}
		catch (CLuaException e)
		{
			_report("LUA Error: " + e.Message);
			return;
		}

		// The pages themselves: the Lua that keeps them, then every file of the folder run and registered.
		if (!scripts.RunChunk(Encoding.Latin1.GetBytes(Glue), "=" + CLuaGlobal.Name))
		{
			return;
		}
		foreach (CDirectorySettings.LayeredFile file in directories.ListFilesRecursive(Folder, "*.lua"))
		{
			Register(file.RelativePath, file.AbsolutePath);
		}
		_pages.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.Name, b.Name));
	}

	public IReadOnlyList<CModPage> Pages => _pages;

	/// <summary>The lines a page reads through <c>OpenHOI3.Logs</c>: the program's own unless a test gives others.</summary>
	public Content.Logs.CLogLines LogLines
	{
		get => _logs.LogLines;
		set => _logs.LogLines = value;
	}

	/// <summary>
	/// The interface on screen, for a page that inspects it through <c>OpenHOI3.Interface</c>
	/// (<c>docs/mechanics/modwindows.md</c>, section 6.9): given by the screen, which holds the elements; none in a tool,
	/// where every read answers nothing.
	/// </summary>
	public IInterfaceInspector? Inspector
	{
		get => _interface.Inspector;
		set => _interface.Inspector = value;
	}

	/// <summary>
	/// The sound effects and the player's volume of each, for <c>OpenHOI3.Sounds</c> (<c>docs/mechanics/modwindows.md</c>,
	/// section 6.12): given by the screen, which plays them; none in a tool, where there are no sounds.
	/// </summary>
	public ISoundVolumes? SoundVolumes
	{
		get => _sounds.Volumes;
		set => _sounds.Volumes = value;
	}

	/// <summary>
	/// What the program that shows the pages says of itself - frames a second, a frame's time, memory, what is drawn -
	/// each by a key a page words, for <c>OpenHOI3.Profile</c>; given by the screen, which knows the engine this library
	/// does not.
	/// </summary>
	public Func<IReadOnlyList<(string Key, double Value)>>? EngineFigures
	{
		get => _profile.EngineFigures;
		set => _profile.EngineFigures = value;
	}

	/// <summary>
	/// What the program holds, for <c>OpenHOI3.Memory</c>: the process's and the collector's figures unless the screen
	/// gives its own, with the engine's among them.
	/// </summary>
	public Func<Content.Memory.CMemoryFigures> MemoryFigures
	{
		get => _memory.Figures;
		set => _memory.Figures = value;
	}

	/// <summary>
	/// A memory report written now and its file's path, for <c>OpenHOI3.Memory.Report</c>: given by the screen, which
	/// knows the logs folder and the engine; none in a tool, where the call answers nothing.
	/// </summary>
	public Func<string?>? MemoryReport
	{
		get => _memory.Report;
		set => _memory.Report = value;
	}

	/// <summary>
	/// The classes there are most objects of and the largest single objects, for <c>OpenHOI3.Memory.Objects</c>: given
	/// by the screen, whose engine's objects they are; none in a tool, where the call answers nothing.
	/// </summary>
	public Func<Content.Memory.CMemoryTop?>? MemoryTop
	{
		get => _memory.Top;
		set => _memory.Top = value;
	}

	/// <summary>
	/// Whether this machine may give an order that is the host's alone (<see cref="Sim.Commands.IHostOrder"/>): the
	/// host of a game between machines, and anybody in a game on one. The screen says which; a tool's game is its own.
	/// </summary>
	public Func<bool> MayGiveHostOrders
	{
		get => _fixes.MayGiveHostOrders;
		set
		{
			_fixes.MayGiveHostOrders = value;
			_reseed.MayGiveHostOrders = value;
		}
	}

	/// <summary>
	/// A page's file run and its table kept: the file is the body of a function whose answer is registered under the
	/// file's name, so that what it declares local stays its own. A file that fails is reported and is no page.
	/// </summary>
	/// <param name="relative">The file's path below the pages' folder, written with '/'.</param>
	private void Register(string relative, string file)
	{
		// A page's name is its path below the folder without the ending: "country/conversion".
		string name = relative[..^Path.GetExtension(relative).Length];
		// The name stands in the chunk as a Lua string: only what a string holds as it is.
		if (name.Any(c => !(char.IsLetterOrDigit(c) || c is '_' or '-' or '/') || c > 127))
		{
			_report($"{file}: a page's file and its folders may be named with letters, digits, - and _ only; it is not loaded");
			return;
		}
		byte[] body;
		try
		{
			body = _source.Read(file);
		}
		catch (IOException e)
		{
			_report($"{file}: could not be read: {e.Message}");
			return;
		}
		// On the file's own first line, so that a Lua error names the file's line.
		byte[] head = Encoding.Latin1.GetBytes("__ohoi_w_page = (function() ");
		byte[] tail = Encoding.Latin1.GetBytes("\nend)()");
		if (!_scripts.RunChunk(head.Concat(body).Concat(tail).ToArray(), Folder + "/" + relative))
		{
			return;
		}
		if (!_scripts.RunChunk(Encoding.Latin1.GetBytes($@"
function __ohoi_w_register()
	local page = __ohoi_w_page
	__ohoi_w_page = nil
	return __ohoi_window_register('{name}', page)
end"), "=OpenHOI3"))
		{
			return;
		}
		try
		{
			// No game is asked while a page is registered: a page reads one in its Collect.
			if (_scripts.Lua.Call("__ohoi_w_register", 10) is [string title, double order, string group, double groupOrder,
				string window, string host, string opener, string dock, string screen, string shortcut])
			{
				_pages.Add(new CModPage(name, title, (int)order, group, (int)groupOrder, window, host, opener, dock, screen, shortcut));
			}
		}
		catch (CLuaException e)
		{
			_report("LUA Error: " + e.Message);
		}
	}

	/// <summary>
	/// The game the engine's helpers read - <c>OpenHOI3.CountryFlags</c>, <c>OpenHOI3.Playthrough</c> - set while something
	/// else of the same Lua state reads it: the Wiki's articles as they are built (<see cref="CLuaWiki"/>); null after.
	/// </summary>
	public void Bind(CGameState? state) => _game.State = state;

	public void Collect(CGameState state, CModPage page, CCountryTag player)
	{
		_game.State = state;
		try
		{
			// What the mod's Lua posts as the page gathers - a data function of the mod's own setting a country's
			// variable with the original's CSetVariableCommand - joins the page's orders, and the screen posts it as
			// a player's order; it does not go into the game's outbox from here.
			if (_scripts.CallInGame(state, _game.Posted, player, "__ohoi_window_collect", 0, page.Name, player.Value) is not null)
			{
				// Gathered afresh, a page whose drawing failed is tried again.
				_failed.Remove(page.Name);
			}
		}
		finally
		{
			_game.State = null;
		}
	}

	public void Draw(CModPage page, CCountryTag player, IModWindowCanvas canvas)
	{
		if (_failed.TryGetValue(page.Name, out string? why))
		{
			canvas.TextWrapped(why);
			return;
		}
		_widgets.Canvas = canvas;
		try
		{
			string? error = _scripts.CallOutsideGame("__ohoi_window_draw", page.Name, player.Value);
			// Whatever the page left open is ended for it, a failure half way among it; the library forgives neither.
			_widgets.CloseAll();
			if (error is not null)
			{
				_failed[page.Name] = error;
			}
			else if (_widgets.TakeUnmatched() > 0)
			{
				_failed[page.Name] = $"LUA Error: the page {page.Name} ends a table, a tab or a child it did not begin";
				_report(_failed[page.Name]);
			}
		}
		finally
		{
			_widgets.Canvas = null;
		}
	}

	public void Fill(CModPage page, CCountryTag player, INativeWindowCanvas canvas)
	{
		if (_failed.ContainsKey(page.Name))
		{
			return;
		}
		_gui.Canvas = canvas;
		try
		{
			if (_scripts.CallOutsideGame("__ohoi_window_fill", page.Name, player.Value) is { } error)
			{
				_failed[page.Name] = error;
			}
		}
		finally
		{
			_gui.Canvas = null;
		}
	}

	public string? TakeWikiOpen() => _calls.TakeWikiOpen();

	public int TakeMapCentre() => _calls.TakeMapCentre();

	public string? Shown(CModPage page)
	{
		if (_failed.ContainsKey(page.Name))
		{
			return null;
		}
		object?[]? answer = _scripts.CallOutsideGame("__ohoi_window_shown", 1, page.Name);
		if (answer is not [string text])
		{
			_failed[page.Name] = $"LUA Error: the page {page.Name} could not hand its window what to show";
			return null;
		}
		return text;
	}

	public void Act(CGameState state, CModPage page, CCountryTag player, string action, string value)
	{
		// A page that failed does nothing asked of its window, as it hands its window nothing, until it gathers afresh.
		if (_failed.ContainsKey(page.Name))
		{
			return;
		}
		_game.State = state;
		try
		{
			// As a page's Collect: what the mod's Lua posts is the player's order (section 6.1).
			_scripts.CallInGame(state, _game.Posted, player, "__ohoi_window_act", 0, page.Name, player.Value, action, value);
		}
		finally
		{
			_game.State = null;
		}
	}

	public bool TakeRefresh() => _calls.TakeRefresh();

	public IReadOnlyList<Sim.Commands.CCommand> TakePosted()
	{
		if (_game.Posted.Count == 0)
		{
			return Array.Empty<Sim.Commands.CCommand>();
		}
		Sim.Commands.CCommand[] taken = _game.Posted.ToArray();
		_game.Posted.Clear();
		return taken;
	}
}
