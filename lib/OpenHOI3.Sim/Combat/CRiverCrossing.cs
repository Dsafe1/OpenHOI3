using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// What a river costs who crosses it: the attack, for the battle and for the AI's reckoning of one
/// (<c>docs/mechanics/landcombat.md</c>, section 4), and the speed (<c>docs/mechanics/movement.md</c>, section 2a).
/// </summary>
public static class CRiverCrossing
{
	/// <summary>
	/// The river's own penalty, the unit's figure for rivers and its leader's: in thousandths, and nothing is held against the
	/// unit where it comes to nought or more. The river's own is <see cref="Base"/>.
	/// </summary>
	public static long Penalty(CGameState state, CUnit unit, CProvinceEdge edge)
	{
		return Base(state, edge).Raw
			+ CUnitTotals.Adjuster(unit, CCombatModifiers.RiverAdjuster, CCombatModifiers.AttackOf)
			+ CCombatModifiers.Trait(state, unit, ETraitEffect.RiverAttack);
	}

	/// <summary>The river's own part of it: its kind's where the mod declares kinds, and then every river has one; else the define.</summary>
	public static CFixedPoint Base(CGameState state, CProvinceEdge edge)
	{
		return edge.RiverKind?.CrossingPenalty ?? state.Defines[CManpower.MilitarySection, CCombatModifiers.RiverPenalty];
	}

	/// <summary>The least of its speed a kind of river leaves a unit, in thousandths.</summary>
	private const long SlowestAcross = 100;

	/// <summary>
	/// The share of its speed a unit keeps across a river of a kind, in thousandths, from what its own figure leaves it: the
	/// kind cannot bring it under a tenth - though the unit's own can, as in the original.
	/// </summary>
	public static long Speed(long own, CRiverKind? kind)
	{
		return kind is null || kind.Movement == CFixedPoint.Zero ? own
			: System.Math.Max(own + kind.Movement.Raw, System.Math.Min(own, SlowestAcross));
	}
}
