using System;
using System.Collections.Generic;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// What a page asks of the screen that shows it, none of it of the game, so a page may ask as it draws:
/// <c>OpenHOI3.Localise(key)</c>, the key's text or the key where no table has it; <c>OpenHOI3.Refresh()</c>, to gather
/// again at once, what it shows hanging on a choice just made; and <c>OpenHOI3.Wiki.Open(address)</c>, the Wiki shown at
/// a page of its own, <c>wiki://leader/272</c>; and <c>OpenHOI3.Map.CentreOn(province)</c>, the map's camera over a
/// province. <c>docs/mechanics/modwindows.md</c>, sections 6, 6.2, 6.8 and 6.10.
/// </summary>
public sealed class CLuaPageCalls : ILuaGlobalPart
{
	private readonly Func<string, string> _localise;

	/// <summary>Whether a page asked, as it drew, to gather again at once.</summary>
	private bool _refresh;

	private string? _wikiOpen;

	/// <summary>The province a page asked the map centred on, 0 for none.</summary>
	private int _mapCentre;

	/// <param name="localise">The localisation played.</param>
	public CLuaPageCalls(Func<string, string> localise)
	{
		_localise = localise;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "Localise", "Map", "Refresh", "Wiki" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["localise"] = call => call.Return(_localise(call.String(1))),
		["refresh"] = call => { _refresh = true; return 0; },
		["wikiopen"] = call => { _wikiOpen = call.String(1); return 0; },
		["mapcentre"] = call => { _mapCentre = Math.Max(call.Integer(1), 0); return 0; },
	};

	public string Glue => @"
OpenHOI3.Localise = function(key)
	return localise(tostring(key))
end
OpenHOI3.Refresh = function()
	refresh()
end
OpenHOI3.Wiki = {
	Open = function(address) wikiopen(tostring(address)) end
}
OpenHOI3.Map = {
	CentreOn = function(province) mapcentre(tonumber(province) or 0) end
}";

	/// <summary>Whether a page asked to gather again, taken and forgotten.</summary>
	public bool TakeRefresh()
	{
		bool asked = _refresh;
		_refresh = false;
		return asked;
	}

	/// <summary>The address a page asked the Wiki opened at, taken and forgotten; null for none.</summary>
	public string? TakeWikiOpen()
	{
		string? address = _wikiOpen;
		_wikiOpen = null;
		return address;
	}

	/// <summary>The province a page asked the map centred on, taken and forgotten; 0 for none.</summary>
	public int TakeMapCentre()
	{
		int province = _mapCentre;
		_mapCentre = 0;
		return province;
	}
}
