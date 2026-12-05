using System;
using System.Collections.Generic;
using System.Text;
using OpenHOI3.Lua.Native;
using OpenHOI3.Sim;

namespace OpenHOI3.Lua.Global;

/// <summary>
/// An enhanced game's record of finished battles as a page reads it: a country's counted over days, by kind,
/// <c>OpenHOI3.CombatTally(tag, from_day, to_day)</c>, and its last ones, <c>OpenHOI3.LastCombats(tag, count)</c>
/// (<c>docs/mechanics/combatreports.md</c>, section 4).
/// </summary>
public sealed class CLuaCombats : ILuaGlobalPart
{
	/// <summary>The kinds of battle as a page names them, in the order of <see cref="Sim.Combat.ECombatKind"/>.</summary>
	private static readonly string[] CombatKinds = { "land", "naval", "air", "ground_bombing", "land_bombing", "naval_bombing" };

	private readonly CLuaPageGame _game;

	public CLuaCombats(CLuaPageGame game)
	{
		_game = game;
	}

	public IReadOnlyList<string> Members { get; } = new[] { "CombatTally", "LastCombats" };

	public IReadOnlyDictionary<string, CLuaFunction> Natives => new Dictionary<string, CLuaFunction>
	{
		["tally"] = CombatTally,
		["lastcombats"] = LastCombats,
	};

	public string Glue => CLuaGlobal.Lines +
		"OpenHOI3.CombatTally = function(tag, from_day, to_day) local joined, recorded = tally(tostring(tag), tonumber(from_day) or 0, tonumber(to_day) or 0) " +
		"local result = { recorded = recorded or 0 } " +
		"for _, line in ipairs(lines(joined)) do local p = {} for part in string.gmatch(line .. '\\t', '(.-)\\t') do p[#p + 1] = part end " +
		"result[p[1]] = { combats = tonumber(p[2]), won = tonumber(p[3]), lost = tonumber(p[4]), as_attacker = tonumber(p[5]), " +
		"as_defender = tonumber(p[6]), kills = tonumber(p[7]), losses = tonumber(p[8]) } end " +
		"return result end " +
		"OpenHOI3.LastCombats = function(tag, count) local list = {} " +
		"for _, line in ipairs(lines(lastcombats(tostring(tag), tonumber(count) or 16))) do local p = {} " +
		"for part in string.gmatch(line .. '\\t', '(.-)\\t') do p[#p + 1] = part end " +
		"list[#list + 1] = { ended = p[1], kind = p[2], result = p[3], role = p[4], against = p[5], enemy_losses = tonumber(p[6]), " +
		"enemy_men = tonumber(p[7]), own_losses = tonumber(p[8]), own_men = tonumber(p[9]), province = tonumber(p[10]) } end " +
		"return list end";

	/// <summary>
	/// A country's finished battles from one day to another, both whole, counted for each kind - a line a kind: its
	/// name, how many, won, lost, as attacker, as defender, what the others lost and what it lost, in thousandths - and
	/// beside them how many battles the record holds in all.
	/// </summary>
	private int CombatTally(CLuaCall call)
	{
		if (_game.State is not { } state || _game.Country(call) is not { } country)
		{
			return call.ReturnMany("", 0.0);
		}
		long from = (long)call.Integer(2) * CGameState.HoursPerDay;
		long to = (long)call.Integer(3) * CGameState.HoursPerDay + CGameState.HoursPerDay - 1;
		var text = new StringBuilder();
		for (int kind = 0; kind < CombatKinds.Length; kind++)
		{
			Sim.Combat.CCombatTally tally = state.CombatReports.Tally(country.Tag, from, to, (Sim.Combat.ECombatKind)kind);
			text.Append(CombatKinds[kind]).Append('\t').Append(tally.Combats).Append('\t').Append(tally.Won).Append('\t').Append(tally.Lost)
				.Append('\t').Append(tally.AsAttacker).Append('\t').Append(tally.AsDefender).Append('\t').Append(tally.Kills)
				.Append('\t').Append(tally.Losses).Append('\n');
		}
		return call.ReturnMany(text.ToString(), (double)state.CombatReports.Entries.Count);
	}

	/// <summary>
	/// A country's last battles, the newest first, a line each: when it ended as <c>year.month.day hour:00</c>, its
	/// kind, <c>won</c>, <c>lost</c> or nothing, <c>attacker</c> or <c>defender</c>, the other side's tag, the other
	/// side's losses and men, its own losses and men, and the province.
	/// </summary>
	private int LastCombats(CLuaCall call)
	{
		if (_game.State is not { } state || _game.Country(call) is not { } country)
		{
			return call.Return("");
		}
		var text = new StringBuilder();
		foreach (Sim.Combat.CCombatReport report in state.CombatReports.Last(country.Tag, Math.Clamp(call.Integer(2), 1, 1000)))
		{
			bool attacked = report.Attacker == country.Tag;
			CDate date = CDate.FromDayNumber((int)(report.Hour / CGameState.HoursPerDay));
			text.Append(date.Year).Append('.').Append(date.Month).Append('.').Append(date.Day).Append(' ')
				.Append(report.Hour % CGameState.HoursPerDay).Append(":00").Append('\t')
				.Append(CombatKinds[(int)report.Kind]).Append('\t')
				.Append(report.Winner == Sim.Combat.ECombatWinner.Nobody ? "" : report.WonBy(country.Tag) ? "won" : "lost").Append('\t')
				.Append(attacked ? "attacker" : "defender").Append('\t')
				.Append((attacked ? report.Defender : report.Attacker)?.Value ?? "---").Append('\t')
				.Append(attacked ? report.DefenderLosses : report.AttackerLosses).Append('\t')
				.Append(attacked ? report.DefenderMen : report.AttackerMen).Append('\t')
				.Append(attacked ? report.AttackerLosses : report.DefenderLosses).Append('\t')
				.Append(attacked ? report.AttackerMen : report.DefenderMen).Append('\t')
				.Append(report.Province).Append('\n');
		}
		return call.Return(text.ToString());
	}
}
