using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Missions;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// What an enhanced game's <c>damage_units</c> does: everything standing in a province loses a share of its full strength
/// and of its full organisation, whoever it belongs to, settled as a nuclear bomb's damage is - so a land unit worn too
/// thin shatters, a ship with next to nothing left sinks, and officers and men are lost and come back by the rules of any
/// loss. An air unit is hit only on the ground, at its own base. <c>docs/mechanics/effects.md</c>, section 10.3.
/// </summary>
public static class CScriptedDamage
{
	/// <summary>What a brigade's or a wing's notes are over what it loses (<see cref="CSubUnit.PendingStrengthDamage"/>).</summary>
	private const long Noted = 100;

	/// <param name="strength">The share of full strength lost, in thousandths.</param>
	/// <param name="organisation">The share of full organisation lost, in thousandths.</param>
	public static void Hit(CGameState state, int province, long strength, long organisation)
	{
		if (strength <= 0 && organisation <= 0)
		{
			return;
		}
		foreach (CUnit unit in new List<CUnit>(state.Positions.Of(province)))
		{
			// One hit before it may have taken this one out of the game: a transport sunk with what it carries.
			if (unit.IsRemoved || unit.Location != province || state.Country(unit.FiguresOwner) is not { } owner
				|| (unit.Kind == EUnitKind.Air && !CAirMissions.IsAtOwnBase(unit)))
			{
				continue;
			}
			long noted = unit.Kind == EUnitKind.Navy ? 1 : Noted;
			foreach (CSubUnit part in unit.SubUnits)
			{
				part.PendingStrengthDamage += CUnits.MaxStrength(state, owner, part).Raw * strength / CFixedPoint.Scale * noted;
				part.PendingOrganisationDamage += part.Stats[CSubUnitType.DefaultOrganisation].Raw * organisation / CFixedPoint.Scale * noted;
			}
			if (unit.Kind == EUnitKind.Navy)
			{
				CNavalLosses.SettleOutOfBattle(state, unit, ELossCause.Script);
				continue;
			}
			if (unit.Kind == EUnitKind.Air)
			{
				Transport.CTransport.LayCarriedDamage(state, unit);
			}
			CCombatDamage.SettleUnit(state, unit, ELossCause.Script);
		}
		state.ForgetPositions();
	}
}
