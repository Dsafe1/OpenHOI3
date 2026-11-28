using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// The first thing a battle's hour does, whatever its kind - land, sea, air, the three
/// bombings and a raid's five rounds: the war between each country still standing on the
/// attacking side and each still standing on the defending has its date of last action set
/// to the hour. So a war fought anywhere keeps its <c>action</c> at the present hour, and a
/// war nobody fights keeps the hour it was last declared into. Nothing but the save reads
/// it. See <c>docs/mechanics/landcombat.md</c>, section 3, and
/// <c>reversing/findings/FINDINGS-landbattle.md</c>, section 3.
/// </summary>
public static class CCombatWarStamp
{
	public static void Stamp(CGameState state, CCombat combat)
	{
		foreach (CCountryTag attacker in combat.Attacker.Standing)
		{
			foreach (CCountryTag defender in combat.Defender.Standing)
			{
				CWar? war = CWarSides.Between(state, attacker, defender);
				if (war is not null)
				{
					war.Action = state.TotalHours;
				}
			}
		}
	}
}
