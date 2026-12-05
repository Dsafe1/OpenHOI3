using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// What a page reads of a country that the original's Lua classes do not give: <c>OpenHOI3.CountryFlags(tag)</c> and
/// <c>OpenHOI3.GlobalFlags()</c>, <c>OpenHOI3.CountryVariables(tag)</c>, <c>OpenHOI3.CountryModifiers(tag)</c>,
/// <c>OpenHOI3.OffmapIc(tag)</c> and <c>OpenHOI3.Trickleback(tag)</c>. Each asks the game, so a page asks in its
/// <c>Collect</c>. <c>docs/mechanics/modwindows.md</c>, section 6.
/// </summary>
public sealed class CLuaCountryReads : ILuaGlobalPart
{
	private readonly CLuaPageGame _game;

	public CLuaCountryReads(CLuaPageGame game)
	{
		_game = game;
	}

	public IReadOnlyList<string> Members { get; } = new[]
	{
		"CountryFlags", "GlobalFlags", "CountryVariables", "CountryModifiers", "OffmapIc", "Trickleback",
	};

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["countryflags"] = CountryFlags,
		["globalflags"] = GlobalFlags,
		["countryvariables"] = CountryVariables,
		["countrymodifiers"] = CountryModifiers,
		["offmapic"] = call => _game.Country(call) is { } country ? call.Return((double)country.OffmapIc) : 0,
		["trickleback"] = call => _game.Country(call) is { } country
			? call.Return(CLuaPageGame.Number(Sim.Combat.CCombatDamage.TricklebackOf(country))) : 0,
	};

	public string Glue => CLuaGlobal.Lines +
		"OpenHOI3.CountryFlags = function(tag) return lines(countryflags(tostring(tag))) end " +
		"OpenHOI3.GlobalFlags = function() return lines(globalflags()) end " +
		// A country's variables and the modifiers it was given for a time, a row a line, the row's parts by tabs.
		"OpenHOI3.CountryVariables = function(tag) local list = {} " +
		"for _, line in ipairs(lines(countryvariables(tostring(tag)))) do " +
		"local name, value = string.match(line, '^(.*)\\t(.*)$') list[#list + 1] = { name = name, value = tonumber(value) or 0 } end " +
		"return list end " +
		"OpenHOI3.CountryModifiers = function(tag) local list = {} " +
		"for _, line in ipairs(lines(countrymodifiers(tostring(tag)))) do " +
		"local name, expires, never = string.match(line, '^(.*)\\t(.*)\\t(.*)$') " +
		"list[#list + 1] = { name = name, expires = expires, never = never == '1' } end " +
		"return list end " +
		// Two figures of a country the original's Lua cannot reach: its off-map IC, in whole IC, and the share of its
		// casualties that returns to its manpower, its modifier's and its technologies' together. Nil for no country.
		"OpenHOI3.OffmapIc = function(tag) return (offmapic(tostring(tag))) end " +
		"OpenHOI3.Trickleback = function(tag) return (trickleback(tostring(tag))) end";

	/// <summary>The flags a country holds, sorted by name and joined by line breaks; empty for a tag that is no country's.</summary>
	private int CountryFlags(CLuaCall call)
	{
		CCountry? country = _game.Country(call);
		return call.Return(country is null ? "" : CLuaPageGame.Joined(country.Flags.All.Where(flag => flag.Value).Select(flag => flag.Key)));
	}

	private int GlobalFlags(CLuaCall call)
	{
		return call.Return(_game.State is not { } state ? "" : CLuaPageGame.Joined(state.Flags.All.Where(flag => flag.Value).Select(flag => flag.Key)));
	}

	/// <summary>
	/// A country's variables, a line each - the name, a tab, the value - sorted by name; empty for a tag that is no
	/// country's. A variable at nought is among them: what a page leaves out is the page's.
	/// </summary>
	private int CountryVariables(CLuaCall call)
	{
		CCountry? country = _game.Country(call);
		return call.Return(country is null ? "" : CLuaPageGame.Joined(country.Variables.Select(variable =>
			variable.Key + "\t" + CLuaPageGame.Number(variable.Value).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture))));
	}

	/// <summary>
	/// The modifiers a country was given for a time, a line each in the order they were given - the name, a tab, the
	/// hour it ends at as <c>year.month.day hour:00</c>, a tab, and 1 where it never ends, which the original keeps as
	/// a date in year one.
	/// </summary>
	private int CountryModifiers(CLuaCall call)
	{
		CCountry? country = _game.Country(call);
		if (country is null)
		{
			return call.Return("");
		}
		return call.Return(string.Join("\n", country.EventModifiers.Select(given =>
		{
			CDate date = CDate.FromDayNumber((int)(given.UntilHour / CGameState.HoursPerDay));
			long hour = given.UntilHour % CGameState.HoursPerDay;
			return $"{given.Modifier.Name}\t{date.Year}.{date.Month}.{date.Day} {hour}:00\t{(date.Year <= 1 ? 1 : 0)}";
		})));
	}
}
