using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Which of the original's arrows a selected unit's way is drawn with. See
/// <c>docs/mechanics/movement.md</c>, section 7.
/// </summary>
public static class CMapArrows
{
	/// <summary>
	/// The name of the arrow type for a unit with somewhere to go: the retreat's for a
	/// unit falling back, the landing's for a land unit going ashore from the sea on
	/// anybody's ground (<c>transport.md</c>, section 12), the attack's where an enemy of
	/// its country holds the next province of its way - whether or not anybody stands
	/// there - the redeployment's under a strategic redeployment, and the march's otherwise.
	/// </summary>
	public static string TypeOf(CGameState state, CUnit unit)
	{
		if (unit.IsRetreating)
		{
			return CArrowTypes.Retreat;
		}
		if (Sim.Transport.CLanding.IsLanding(state, unit))
		{
			return CArrowTypes.Invasion;
		}
		if (unit.Path.Count > 0 && unit.Path[0] > 0 && unit.Path[0] < state.Provinces.Count
			&& state.Province(unit.Path[0]).Controller is { } holder
			&& CMovementRules.IsEnemy(state, unit.Owner, holder))
		{
			return CArrowTypes.Attack;
		}
		if (unit.Order == EUnitOrder.StrategicRedeployment)
		{
			return CArrowTypes.Strategic;
		}
		return CArrowTypes.Move;
	}

	/// <summary>
	/// Ours, for the arrow that flows between the hours (<c>docs/mechanics/mapunits.md</c>, section 14): how much of the way
	/// to the next province the unit has walked, 0 to 1.
	/// </summary>
	public static float WalkedOfLeg(CGameState state, CUnit unit)
	{
		long distance = unit.IsMoving ? CMovement.Distance(state, unit).Raw : 0;
		return distance > 0 ? System.Math.Clamp(unit.MovementProgress.Raw / (float)distance, 0f, 1f) : 0f;
	}

	/// <summary>
	/// Ours, for the same: how much more of it the unit walks in the next hour as things stand - its speed, or nothing where
	/// the hour would not add it (<c>docs/mechanics/movement.md</c>, section 6). Past the next province it goes on over the legs after
	/// it, each counted in its own length, where nothing is known to keep the unit out. A guess for what is drawn alone, put right by the hour itself.
	/// </summary>
	public static float NextHourOfLeg(CGameState state, CUnit unit)
	{
		if (!unit.IsMoving || unit.SubUnits.Count == 0 || unit.Path[0] == unit.Location || unit.Order == EUnitOrder.SupportAttack)
		{
			return 0f;
		}
		// Not begun: an attack's delay, an hour given to start at.
		if (unit.MovementProgress == CFixedPoint.Zero && unit.AttackDelay > CFixedPoint.Zero && unit.Order != EUnitOrder.StrategicRedeployment)
		{
			return 0f;
		}
		if (unit.NotBeforeHour is { } notBefore && state.TotalHours + 1 < notBefore)
		{
			return 0f;
		}
		if (unit.Kind == EUnitKind.Air && unit.Bombing is not null && !unit.IsRetreating)
		{
			return 0f;
		}
		if (Sim.Transport.CLanding.IsLandingOnEnemy(state, unit) && !CUnitTotals.CanFight(unit))
		{
			return 0f;
		}
		Sim.Provinces.CProvince next = state.Province(unit.Path[0]);
		if (CMovementRules.IsLandUnit(unit) && unit.SuppliesReceived == CFixedPoint.Zero && CMovementRules.IsEnemy(state, next.Controller, unit.Owner)
			&& !CCombats.HasCombatIn(unit, next.Id))
		{
			return 0f;
		}
		long distance = CMovement.Distance(state, unit).Raw;
		if (distance <= 0)
		{
			return 0f;
		}
		long left = System.Math.Max(0, distance - unit.MovementProgress.Raw);
		long speed = System.Math.Max(0, CMovementSpeed.Speed(state, state.Country(unit.Owner), unit).Raw);
		if (speed <= left)
		{
			return speed / (float)distance;
		}
		// It is there within the hour: what is left over goes on, leg by leg, as the march itself counts it.
		float legs = left / (float)distance;
		if (unit.IsFighting || unit.AttackDelay > CFixedPoint.Zero || unit.ArriveNotBeforeHour is not null)
		{
			return legs;
		}
		long over = speed - left;
		for (int index = 1; index < unit.Path.Count && over > 0 && !CMovementRules.IsEnemy(state, next.Controller, unit.Owner); index++)
		{
			Sim.Provinces.CProvince after = state.Province(unit.Path[index]);
			long leg = CMovement.LegDistance(state, unit, next, after).Raw;
			if (leg <= 0)
			{
				break;
			}
			legs += System.Math.Min(1f, over / (float)leg);
			over -= leg;
			next = after;
		}
		return legs;
	}
}
