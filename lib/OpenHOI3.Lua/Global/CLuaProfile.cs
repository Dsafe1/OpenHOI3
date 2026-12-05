using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// <c>OpenHOI3.Profile</c>: the engine's own timing as a page reads it - <c>Read()</c>, which starts it, <c>Reset()</c>
/// and <c>Stop()</c> (<c>docs/mechanics/modwindows.md</c>, section 6.5).
/// </summary>
public sealed class CLuaProfile : ILuaGlobalPart
{
	private readonly CLuaPageGame _game;

	public CLuaProfile(CLuaPageGame game)
	{
		_game = game;
	}

	/// <summary>
	/// What the program that shows the pages says of itself - frames a second, a frame's time, memory, what is drawn -
	/// each by a key a page words; given by the screen, which knows the engine this library does not.
	/// </summary>
	public Func<IReadOnlyList<(string Key, double Value)>>? EngineFigures { get; set; }

	public IReadOnlyList<string> Members { get; } = new[] { "Profile" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["profile"] = Profile,
		["profilereset"] = call => { _game.State?.Profile?.Clear(); return 0; },
		["profilestop"] = call =>
		{
			if (_game.State is { } game)
			{
				game.Profile = null;
			}
			return 0;
		},
	};

	// Asking starts the timing, and it is read where the game is.
	public string Glue => CLuaGlobal.Lines +
		"OpenHOI3.Profile = { " +
		"Read = function() " +
		"local seconds, hours, hour_ms, hour_most, days, day_ms, day_most, last, steps, figures, decisions = profile() " +
		"if seconds == nil then return nil end " +
		"local result = { seconds = seconds, hours = hours, hour_ms = hour_ms, hour_most = hour_most, " +
		"days = days, day_ms = day_ms, day_most = day_most, last = {}, steps = {}, engine = {}, decisions = {} } " +
		"for _, line in ipairs(lines(decisions)) do " +
		"local name, orders, taken, ms, ask_ms, most_ms = string.match(line, '^(.*)\\t(.*)\\t(.*)\\t(.*)\\t(.*)\\t(.*)$') " +
		"result.decisions[#result.decisions + 1] = { name = name, orders = tonumber(orders), taken = tonumber(taken), " +
		"ms = tonumber(ms), ask_ms = tonumber(ask_ms), most_ms = tonumber(most_ms) } end " +
		"for value in string.gmatch(last, '%S+') do result.last[#result.last + 1] = tonumber(value) end " +
		"for _, line in ipairs(lines(steps)) do " +
		"local name, ms, calls, part, parent = string.match(line, '^(.*)\\t(.*)\\t(.*)\\t(.*)\\t(.*)$') " +
		"result.steps[#result.steps + 1] = { name = name, ms = tonumber(ms), calls = tonumber(calls), part = part == '1', parent = parent } end " +
		"for _, line in ipairs(lines(figures)) do local key, value = string.match(line, '^(.*)\\t(.*)$') " +
		"result.engine[key] = tonumber(value) end " +
		"return result end, " +
		"Reset = function() profilereset() end, " +
		"Stop = function() profilestop() end }";

	/// <summary>
	/// The engine's own timing as a page reads it (<c>docs/mechanics/modwindows.md</c>, section 6.5): **asking starts
	/// it** - the game keeps a profile from the first asking on, which costs two readings of a clock a step - and
	/// answers the seconds since it began; the hours that turned no day, their milliseconds together and the longest;
	/// the same of the hours that turned a day; the last hours' milliseconds, the oldest first; every step, the longest
	/// first, a line each of name, milliseconds, runs, whether it is a part of another and of which; the program's own
	/// figures, a line each of key and value; and the decisions whose orders were drained, the longest in all first, a
	/// line each of name, orders, how many of them were taken, milliseconds, the milliseconds of asking whether it may
	/// be taken, and the longest order's. Nothing for no game. A profile is no part of a game: it is not saved, not in
	/// the hash, and a game plays the same with one.
	/// </summary>
	private int Profile(CLuaCall call)
	{
		if (_game.State is not { } state)
		{
			return 0;
		}
		CTickProfile profile = state.Profile ??= new CTickProfile();
		double perMs = System.Diagnostics.Stopwatch.Frequency / 1000.0;
		string Ms(long ticks) => (ticks / perMs).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
		CTickProfileHours hours = profile.Hours();
		var steps = new StringBuilder();
		foreach ((string name, long ticks, int calls, string parent) in profile.Snapshot())
		{
			steps.Append(CTickProfile.PartName(name)).Append('\t').Append(Ms(ticks)).Append('\t').Append(calls).Append('\t')
				.Append(CTickProfile.IsPart(name) ? '1' : '0').Append('\t').Append(parent).Append('\n');
		}
		var figures = new StringBuilder();
		void Figure(string key, double value) => figures.Append(key).Append('\t')
			.Append(value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
		foreach ((string key, double value) in EngineFigures?.Invoke() ?? Array.Empty<(string, double)>())
		{
			Figure(key, value);
		}
		// The program's own heap, which this library can read for itself.
		Figure("managed_mb", GC.GetTotalMemory(false) / 1048576.0);
		Figure("collections", GC.CollectionCount(0));
		Figure("collections_full", GC.CollectionCount(2));
		Figure("threads", Environment.ProcessorCount);
		var decisions = new StringBuilder();
		foreach (CDecisionTiming decision in profile.Decisions())
		{
			decisions.Append(decision.Name).Append('\t').Append(decision.Orders).Append('\t').Append(decision.Taken).Append('\t')
				.Append(Ms(decision.Ticks)).Append('\t').Append(Ms(decision.AskTicks)).Append('\t').Append(Ms(decision.Most)).Append('\n');
		}
		return call.ReturnMany(
			(System.Diagnostics.Stopwatch.GetTimestamp() - profile.Started) / (double)System.Diagnostics.Stopwatch.Frequency,
			(double)hours.Plain, hours.PlainTicks / perMs, hours.PlainMost / perMs,
			(double)hours.Turning, hours.TurningTicks / perMs, hours.TurningMost / perMs,
			string.Join(" ", hours.Last.Select(Ms)), steps.ToString(), figures.ToString(), decisions.ToString());
	}
}
