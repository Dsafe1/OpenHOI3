using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// <c>OpenHOI3.Statistics</c>: an enhanced game's statistics record as a page reads it - whether it is kept, its
/// series and countries, one series of one country as numbers a day, and the whole of it written out as files
/// (<c>docs/mechanics/statisticsrecord.md</c>, section 7).
/// </summary>
public sealed class CLuaStatistics : ILuaGlobalPart
{
	private readonly CLuaPageGame _game;

	/// <summary>The player's folder, under which the record is written out.</summary>
	private readonly string _userFolder;

	public CLuaStatistics(CLuaPageGame game, string userFolder)
	{
		_game = game;
		_userFolder = userFolder;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "Statistics" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["st_on"] = call => call.Return(_game.State is { } game && game.Statistics.IsCollecting(game)),
		["st_names"] = call => call.Return(_game.State is { } game
			? string.Join("\n", game.Statistics.Series(game).Names) : ""),
		["st_countries"] = call => call.Return(_game.State is { } game
			? string.Join("\n", game.Statistics.Countries.Keys.Select(tag => tag.Value).OrderBy(tag => tag, StringComparer.Ordinal)) : ""),
		["st_series"] = Series,
		["st_export"] = Export,
	};

	public string Glue => CLuaGlobal.Lines +
		"OpenHOI3.Statistics = { " +
		"Collecting = function() return st_on() end, " +
		"Names = function() return lines(st_names()) end, " +
		"Countries = function() return lines(st_countries()) end, " +
		"Series = function(tag, name) local first, joined = st_series(tostring(tag), tostring(name)) " +
		"if first == nil then return nil end local values = {} " +
		"for value in string.gmatch(joined, '%S+') do values[#values + 1] = tonumber(value) end " +
		"return { first_day = first, values = values } end, " +
		"Export = function() return st_export() end }";

	/// <summary>
	/// One series of one country: the number of its first day and its values, a number a day in the series' own units,
	/// joined by spaces - a game's worth is more than a call hands back one by one. Nothing where it is not kept.
	/// </summary>
	private int Series(CLuaCall call)
	{
		if (_game.State is not { } state || state.Statistics.Read(state, new CCountryTag(call.String(1).ToUpperInvariant()), call.String(2)) is not { } kept)
		{
			return 0;
		}
		var text = new StringBuilder(kept.Values.Length * 6);
		foreach (long value in kept.Values)
		{
			text.Append(Content.Statistics.CStatisticsExport.Value(value)).Append(' ');
		}
		return call.ReturnMany((double)kept.FirstDayNumber, text.ToString());
	}

	/// <summary>
	/// The record written out as files under the player's folder, in the layout the mod's plotting tool reads: answers
	/// the folder and how many files, or nothing and why.
	/// </summary>
	private int Export(CLuaCall call)
	{
		if (_game.State is not { } state || state.Statistics.Countries.Count == 0)
		{
			return call.ReturnMany(null, "nothing is kept");
		}
		string folder = Content.Statistics.CStatisticsExport.FolderFor(_userFolder, state);
		try
		{
			return call.ReturnMany(folder, (double)Content.Statistics.CStatisticsExport.Write(state, folder));
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			return call.ReturnMany(null, e.Message);
		}
	}
}
