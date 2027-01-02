using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// Ours: what the marker of a friend's battle says pointed at, in the mod's words - whose battle it is and where, the countries of
/// the units whose counters the player is shown and no other, and how it goes where he can tell. See
/// <c>docs/mechanics/combatview.md</c>, section 8.
/// </summary>
public static class CAlliedBattleTooltip
{
	/// <summary>The words, with <c>$NAME$</c> the battle's name, <c>$PROV$</c> its province, <c>$ATTACKER$</c> and <c>$DEFENDER$</c> the sides' countries.</summary>
	public const string Key = "OPENHOI_ALLIED_BATTLE_TIP";

	/// <summary>The line after them where the player can tell how it goes, with <c>$SHARE$</c> the attacker's share in hundredths.</summary>
	public const string ShareKey = "OPENHOI_ALLIED_BATTLE_TIP_SHARE";

	/// <summary>And where he cannot.</summary>
	public const string UnknownKey = "OPENHOI_ALLIED_BATTLE_TIP_UNKNOWN";

	/// <summary>The tooltip, or null where the mod has no words for it.</summary>
	public static CTooltip? For(Func<string, string> localise, CGameState state, CAlliedBattle battle, CCountryTag player)
	{
		if (localise(Key) == Key)
		{
			return null;
		}
		string text = CTextTemplate.Fill(localise(Key),
			("NAME", CCombatViewText.Name(localise, state, battle.Combat)),
			("PROV", state.Province(battle.Combat.Province).Name),
			("ATTACKER", Countries(state, battle.Combat.Attacker, player)),
			("DEFENDER", Countries(state, battle.Combat.Defender, player)));
		string last = battle.Share is null ? UnknownKey : ShareKey;
		if (localise(last) != last)
		{
			text += "\n" + CTextTemplate.Fill(localise(last), ("SHARE", battle.Share?.ToString(CultureInfo.InvariantCulture) ?? ""));
		}
		return new CTooltip { Text = text };
	}

	private static string Countries(CGameState state, CCombatSide side, CCountryTag player)
	{
		var names = new List<string>();
		foreach (CUnit unit in side.Units)
		{
			string name = state.Country(unit.Owner)?.Name ?? unit.Owner.Value;
			if (CBattleSight.IsShown(state, unit, player, own: false) && !names.Contains(name))
			{
				names.Add(name);
			}
		}
		return string.Join(", ", names);
	}
}
