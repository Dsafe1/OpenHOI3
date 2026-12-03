using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// Tells an enhanced game's playthrough record (<c>docs/mechanics/playthrough.md</c>, section 2) who hit whom in a battle in
/// the air, a bombing or a battle at sea, and what settling then really took off each target, so that the record can
/// share it out to those who fired - as <see cref="CBattleDamages"/> does for a land battle. Changes nothing, and in a
/// faithful game does nothing.
/// </summary>
public static class CDamageTrace
{
	/// <summary>A shot that landed: what it put on its target's notes (<see cref="CSubUnit.PendingStrengthDamage"/>).</summary>
	public static void Shot(CGameState state, CCombat battle, CUnit attacker, CSubUnit target, long strength, long organisation)
	{
		if (state.Rules.Enhanced)
		{
			state.Playthrough.Shot(state, battle, attacker, target, strength, organisation);
		}
	}

	/// <summary>
	/// A brigade, ship or wing settled in <paramref name="battle"/>: its notes as they stood before, its strength and
	/// organisation before, and the number of brigades of its unit - read from it as it is now, settled.
	/// </summary>
	public static void Settled(CGameState state, CCombat battle, CSubUnit target, long pendingStrength, long pendingOrganisation,
		long strengthBefore, long organisationBefore, int brigades)
	{
		if (state.Rules.Enhanced)
		{
			state.Playthrough.Taken(state, battle, target, pendingStrength, pendingOrganisation,
				strengthBefore - target.Strength.Raw, organisationBefore - target.Organisation.Raw, brigades);
		}
	}

	/// <summary>A land battle's shot that landed on a unit: what it asked of it, before <see cref="CCombatDamage.Take"/> spreads it.</summary>
	public static void ShotAtUnit(CGameState state, CCombat battle, CUnit attacker, CUnit target, long strength, long organisation)
	{
		if (state.Rules.Enhanced)
		{
			state.Playthrough.ShotAtUnit(state, battle, attacker, target, strength, organisation);
		}
	}

	/// <summary>A unit settled in a land battle: its brigades' notes and strength and organisation, each summed, as they stood before.</summary>
	public static void SettledUnit(CGameState state, CCombat battle, CUnit unit, long pendingStrength, long pendingOrganisation,
		long strengthBefore, long organisationBefore, long strengthAfter, long organisationAfter)
	{
		if (state.Rules.Enhanced)
		{
			state.Playthrough.TakenUnit(state, battle, unit, pendingStrength, pendingOrganisation,
				strengthBefore - strengthAfter, organisationBefore - organisationAfter);
		}
	}
}
