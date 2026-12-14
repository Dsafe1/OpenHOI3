using System;
using System.Collections.Generic;
using OpenHOI3.Lua.Native;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// An enhanced game's rules as a page reads them, <c>OpenHOI3.Rules()</c>, and the orders that switch one fix,
/// <c>OpenHOI3.SetFix(name, on)</c>, and one of a mod's choices, <c>OpenHOI3.SetChoice(name, on)</c>
/// (<c>docs/mechanics/modwindows.md</c>, section 6.6). Beside <see cref="CLuaRules"/>, which tells every script what
/// is on; this is the page that shows and changes it.
/// </summary>
public sealed class CLuaFixSwitches : ILuaGlobalPart
{
	private readonly CLuaPageGame _game;

	/// <summary>The rules the folders give a new game, which a fix that acts as the files are read went by.</summary>
	private readonly Sim.Rules.CRules _foldersRules;

	public CLuaFixSwitches(CLuaPageGame game, Sim.Rules.CRules foldersRules)
	{
		_game = game;
		_foldersRules = foldersRules;
	}

	/// <summary>
	/// Whether this machine may give an order that is the host's alone (<see cref="Sim.Commands.IHostOrder"/>): the
	/// host of a game between machines, and anybody in a game on one. The screen says which; a tool's game is its own.
	/// </summary>
	public Func<bool> MayGiveHostOrders { get; set; } = () => true;

	public IReadOnlyList<string> Members { get; } = new[] { "Rules", "SetFix", "SetChoice" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["rules"] = Rules,
		["setfix"] = SetFix,
		["setchoice"] = SetChoice,
	};

	public string Glue =>
		"OpenHOI3.Rules = function() local enhanced, may_change, joined, chosen = rules() " +
		"if enhanced == nil then return nil end " +
		"local fixes = {} " +
		"for line in string.gmatch(joined or '', '[^\\n]+') do " +
		"local name, on, at_load = string.match(line, '^(.*)\\t(.*)\\t(.*)$') " +
		"fixes[#fixes + 1] = { name = name, on = on == '1', at_load = at_load == '1' } end " +
		"local choices = {} " +
		"for line in string.gmatch(chosen or '', '[^\\n]+') do " +
		"local name, on = string.match(line, '^(.*)\\t(.*)$') " +
		"choices[#choices + 1] = { name = name, on = on == '1' } end " +
		"return { enhanced = enhanced, may_change = may_change, fixes = fixes, choices = choices } end " +
		"OpenHOI3.SetFix = function(name, on) return setfix(tostring(name), on and true or false) end " +
		"OpenHOI3.SetChoice = function(name, on) return setchoice(tostring(name), on and true or false) end";

	/// <summary>
	/// The game's rules, for a page: whether it is an enhanced game, whether this machine may switch a fix, and every
	/// fix by its name, a line each - the name, whether it is on, and whether it acts only as the files are read and so
	/// cannot be switched in a running game - in the names' order. Nothing with no game to ask.
	///
	/// A fix that acts as the files are read is on by the folders' rules, which decided it, whatever the game's own
	/// line says: a save made without it still plays with it where the folders have it.
	///
	/// And every one of a mod's choices, a line each - the name and whether it is on - in the names' order. Each can be
	/// switched in a running game.
	/// </summary>
	private int Rules(CLuaCall call)
	{
		if (_game.State is not { } state)
		{
			return 0;
		}
		var lines = new List<string>();
		foreach (Sim.Rules.EFix fix in Sim.Rules.CFixes.All)
		{
			bool atLoad = Sim.Rules.CFixes.IsReadWithTheFiles(fix);
			bool on = state.Rules.Enhanced && (atLoad ? _foldersRules.Has(fix) : state.Rules.Has(fix));
			lines.Add(Sim.Rules.CFixes.Name(fix) + "\t" + (on ? "1" : "0") + "\t" + (atLoad ? "1" : "0"));
		}
		var choices = new List<string>();
		foreach (Sim.Rules.EChoice choice in Sim.Rules.CChoices.All)
		{
			choices.Add(Sim.Rules.CChoices.Name(choice) + "\t" + (state.Rules.Chooses(choice) ? "1" : "0"));
		}
		return call.ReturnMany(state.Rules.Enhanced, state.Rules.Enhanced && MayGiveHostOrders(), string.Join("\n", lines),
			string.Join("\n", choices));
	}

	/// <summary>
	/// An order to switch one of a mod's choices on or off, kept for the screen to post, as <see cref="SetFix"/> keeps a
	/// fix's. Answers whether the order was taken: not for a name that is no choice, and not on a machine that is not
	/// the host's.
	/// </summary>
	private int SetChoice(CLuaCall call)
	{
		string name = call.String(1);
		if (Sim.Rules.CChoices.Named(name) is null || !MayGiveHostOrders())
		{
			return call.Return(false);
		}
		_game.Posted.Add(new Sim.Commands.CSetChoiceCommand(name, call.Boolean(2)));
		return call.Return(true);
	}

	/// <summary>
	/// An order to switch one fix on or off, kept for the screen to post. It asks no game, so a page may give it as it
	/// draws; the command itself refuses what may not be switched. Answers whether the order was taken: not for a name
	/// that is no fix, and not on a machine that is not the host's.
	/// </summary>
	private int SetFix(CLuaCall call)
	{
		string name = call.String(1);
		if (Sim.Rules.CFixes.Named(name) is null || !MayGiveHostOrders())
		{
			return call.Return(false);
		}
		_game.Posted.Add(new Sim.Commands.CSetFixCommand(name, call.Boolean(2)));
		return call.Return(true);
	}
}
