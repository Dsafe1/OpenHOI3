using System;
using System.Collections.Generic;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// The game's date, <c>OpenHOI3.Today()</c>, and a date as the number of its day and back,
/// <c>OpenHOI3.DayNumber(year, month, day)</c> and <c>OpenHOI3.DateOf(day_number)</c>: years of 365 days, as the game
/// counts (<c>docs/mechanics/combatreports.md</c>, section 4). The last two ask no game.
/// </summary>
public sealed class CLuaDates : ILuaGlobalPart
{
	private readonly CLuaPageGame _game;

	public CLuaDates(CLuaPageGame game)
	{
		_game = game;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "Today", "DayNumber", "DateOf" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["today"] = Today,
		["daynumber"] = DayNumber,
		["dateof"] = DateOf,
	};

	public string Glue =>
		"OpenHOI3.Today = function() local year, month, day, hour, number = today() if year == nil then return nil end " +
		"return { year = year, month = month, day = day, hour = hour, day_number = number } end " +
		"OpenHOI3.DayNumber = function(year, month, day) return daynumber(tonumber(year) or 0, tonumber(month) or 0, tonumber(day) or 0) end " +
		"OpenHOI3.DateOf = function(number) return dateof(tonumber(number) or 0) end";

	/// <summary>The game's date: year, month, day, hour and the number of its day; nothing where no game is asked.</summary>
	private int Today(CLuaCall call)
	{
		if (_game.State is not { } state)
		{
			return 0;
		}
		CDate date = state.Date;
		return call.ReturnMany((double)date.Year, (double)date.Month, (double)date.Day, (double)state.Hour, (double)date.DayNumber);
	}

	/// <summary>The number of a date's day, or nothing for what is no date. It asks no game.</summary>
	private static int DayNumber(CLuaCall call)
	{
		var date = new CDate(call.Integer(1), call.Integer(2), call.Integer(3));
		// A month's own length: the thirty-first of a month of thirty is no date.
		return date.IsValid && date.Year > 0 && CDate.FromDayNumber(date.DayNumber) == date ? call.Return((double)date.DayNumber) : 0;
	}

	/// <summary>A day's date by its number: year, month, day. It asks no game.</summary>
	private static int DateOf(CLuaCall call)
	{
		CDate date = CDate.FromDayNumber(Math.Max(0, call.Integer(1)));
		return call.ReturnMany((double)date.Year, (double)date.Month, (double)date.Day);
	}
}
