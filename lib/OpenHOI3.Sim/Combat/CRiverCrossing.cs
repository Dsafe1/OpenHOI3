using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Combat;

/// <summary>What attacking across a river costs (<c>docs/mechanics/landcombat.md</c>, section 4), for the battle and for the AI's reckoning of one.</summary>
public static class CRiverCrossing
{
	/// <summary>
	/// The river's own penalty, the unit's figure for rivers and its leader's: in thousandths, and nothing is held against the
	/// unit where it comes to nought or more. The river's own is the define's, or its kind's where the mod gives that one.
	/// </summary>
	public static long Penalty(CGameState state, CUnit unit, CProvinceEdge edge)
	{
		return Base(state, edge).Raw
			+ CUnitTotals.Adjuster(unit, CCombatModifiers.RiverAdjuster, CCombatModifiers.AttackOf)
			+ CCombatModifiers.Trait(state, unit, ETraitEffect.RiverAttack);
	}

	/// <summary>The river's own part of it.</summary>
	public static CFixedPoint Base(CGameState state, CProvinceEdge edge)
	{
		return edge.RiverKind?.CrossingPenalty ?? state.Defines[CManpower.MilitarySection, CCombatModifiers.RiverPenalty];
	}
}
