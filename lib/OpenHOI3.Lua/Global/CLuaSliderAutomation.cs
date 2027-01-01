using System.Collections.Generic;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// A player's slider automation as a page reads it, <c>OpenHOI3.SliderAutomation(tag)</c>, and the order that sets it,
/// <c>OpenHOI3.SetSliderAutomation(tag, level)</c> - what the production screen's two arrows do, for a mod that has controls of its
/// own in their place (<c>docs/mechanics/frontend.md</c>, section 4.4; <c>docs/mechanics/modwindows.md</c>, sections 6 and 6.1).
/// </summary>
public sealed class CLuaSliderAutomation : ILuaGlobalPart
{
	private readonly CLuaPageGame _game;

	public CLuaSliderAutomation(CLuaPageGame game)
	{
		_game = game;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "SetSliderAutomation", "SliderAutomation" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["automation"] = Automation,
		["setautomation"] = SetAutomation,
	};

	public string Glue => @"
OpenHOI3.SliderAutomation = function(tag)
	local level, delegated = automation(tostring(tag))
	if level == nil then return nil end
	return { level = level, delegated = delegated }
end
OpenHOI3.SetSliderAutomation = function(tag, level)
	return setautomation(tostring(tag), tonumber(level) or -1)
end";

	/// <summary>The level, 0 to 3, and whether the AI runs the country's whole production; nothing where no game is asked or nobody plays the country.</summary>
	private int Automation(CLuaCall call)
	{
		if (_game.State is not { } state || _game.Country(call) is not { } country || !state.Played.Contains(country.Tag))
		{
			return 0;
		}
		CPlayerAutomation automation = state.AutomationOf(country.Tag);
		return call.ReturnMany(automation.Sliders, automation.Has(EAutomation.Production));
	}

	/// <summary>An order to set the level, kept for the screen to post. It asks no game. Answers whether there is such a level.</summary>
	private int SetAutomation(CLuaCall call)
	{
		string tag = call.String(1);
		double level = call.Number(2);
		if (tag.Length != 3 || level is not (>= 0 and < CPlayerAutomation.SliderLevels) || level != (int)level)
		{
			return call.Return(false);
		}
		_game.Posted.Add(new CSetSliderAutomationCommand(new CCountryTag(tag.ToUpperInvariant()), (int)level));
		return call.Return(true);
	}
}
