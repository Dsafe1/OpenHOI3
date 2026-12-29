using System;
using System.Collections.Generic;
using OpenHOI3.Content.Windows;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// <c>OpenHOI3.Sounds</c>: the sound effects by name, for a page that lets the player set how loud each is and hear it
/// (<c>docs/mechanics/modwindows.md</c>, section 6.12). The program's own and not the game's, so a page asks as it draws.
/// </summary>
public sealed class CLuaSounds : ILuaGlobalPart
{
	/// <summary>What answers: given by the screen, which plays the sounds; none in a tool, where there is no sound.</summary>
	public ISoundVolumes? Volumes { get; set; }

	public IReadOnlyList<string> Members { get; } = new[] { "Sounds" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["snd_names"] = Names,
		["snd_volume"] = Volume,
		["snd_set"] = SetVolume,
		["snd_do"] = Do,
	};

	public string Glue => @"
OpenHOI3.Sounds = {
	List = function()
		local list = {}
		for name in string.gmatch(snd_names(), '[^\n]+') do list[#list + 1] = name end
		return list
	end,
	Volume = function(name) return snd_volume(tostring(name)) end,
	SetVolume = function(name, percent) snd_set(tostring(name), tonumber(percent) or 100) end,
	Play = function(name) return snd_do('play', tostring(name)) end,
	Stop = function(name) snd_do('stop', tostring(name)) end,
	Playing = function(name) return snd_do('playing', tostring(name)) end
}";

	private int Names(CLuaCall call) => call.Return(string.Join('\n', Volumes?.Names ?? Array.Empty<string>()));

	private int Volume(CLuaCall call) => call.Return((double)(Volumes?.Volume(call.String(1)) ?? 100));

	private int SetVolume(CLuaCall call)
	{
		Volumes?.SetVolume(call.String(1), call.Integer(2));
		return 0;
	}

	private int Do(CLuaCall call)
	{
		string name = call.String(2);
		switch (call.String(1))
		{
			case "play":
				return call.Return(Volumes?.Try(name) == true);
			case "stop":
				Volumes?.Stop(name);
				return call.Return(false);
			default:
				return call.Return(Volumes?.IsPlaying(name) == true);
		}
	}
}
