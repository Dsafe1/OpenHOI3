using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Missions;
using OpenHOI3.Sim.Movement;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// The single panel's new-unit button: when it may be pressed, when Ctrl and a press may split the unit, and the split -
/// a new unit for every brigade but the last, each taking the old unit's first. See <c>docs/mechanics/unitpanel.md</c>,
/// section 7.1.
/// </summary>
public static class CUnitSplit
{
	/// <summary>
	/// Whether the button may be pressed: not for a land unit of one brigade - two, where it has a leader - nor one in a
	/// battle, run by an AI agent at any level above, carrying anything or aboard anything, or with an attack delay; and
	/// then only for a unit of more than one brigade.
	/// </summary>
	public static bool MayPress(CUnit unit)
	{
		if (unit.Lender is not null)
		{
			return false;
		}
		bool land = CMovementRules.IsLandUnit(unit);
		if (land && unit.SubUnits.Count <= (unit.Leader is null ? 1 : 2))
		{
			return false;
		}
		if (unit.IsFighting || CUnitMerge.HasAgentAbove(new[] { unit }))
		{
			return false;
		}
		// The loan test, the original's here, is asked first, above - every test refusing alike, it comes to the same.
		if (unit.Kind is EUnitKind.Navy or EUnitKind.Air && unit.Passengers.Count > 0)
		{
			return false;
		}
		if (land && (unit.Transport is not null || unit.Plane is not null))
		{
			return false;
		}
		return unit.AttackDelay <= CFixedPoint.Zero && unit.SubUnits.Count > 1;
	}

	/// <summary>
	/// Whether Ctrl and a press split the unit: more than one brigade, in no battle, going nowhere; a fleet or an air unit
	/// at its own base; a land unit holding no headquarters brigade.
	/// </summary>
	public static bool MaySplit(CUnit unit)
	{
		if (unit.SubUnits.Count <= 1 || unit.IsFighting || unit.IsMoving)
		{
			return false;
		}
		if (unit.Kind is EUnitKind.Navy or EUnitKind.Air && !CAirMissions.IsAtOwnBase(unit))
		{
			return false;
		}
		// The original asks the unit's role, which is a headquarters' with a headquarters brigade and never without: asked
		// of the brigades' own keys here, the role being the AI's and an enhanced game's unit files able to change it.
		return !CMovementRules.IsLandUnit(unit) || !unit.SubUnits.Exists(brigade => brigade.Type.OwnNamed == ENamedType.HqBrigade);
	}

	/// <summary>
	/// Whether an enhanced game's own button breaks a land unit up into its brigades with one press: by the rules of the
	/// original's button and of Ctrl's split but two - a unit of two brigades with a leader may be broken up too, and so may
	/// one with a headquarters brigade, a headquarters itself among them (<see cref="BreakUp"/>).
	/// </summary>
	public static bool MayBreakUp(CUnit unit)
	{
		return CMovementRules.IsLandUnit(unit) && unit.SubUnits.Count > 1 && !unit.IsFighting && !unit.IsMoving && unit.Lender is null
			&& unit.Transport is null && unit.Plane is null && unit.AttackDelay <= CFixedPoint.Zero
			&& !CUnitMerge.HasAgentAbove(new[] { unit });
	}

	/// <summary>
	/// An enhanced game's own breaking up: every brigade but one a division of its own in the unit's province. Of a division
	/// the last brigade stays in the old unit, the new ones go under its commander, and all are without a leader, as the
	/// original's split has it. A headquarters stays what it is, with its first brigade, its leader and its command, and the
	/// new divisions go under it or, where it has no room for them, under the one above. Types that may not be built move like any
	/// others, where the original's split stops at the first of them.
	/// </summary>
	public static void BreakUp(CGameState state, CCountry country, CUnit unit)
	{
		bool headquarters = unit.Kind < EUnitKind.Division;
		var units = new System.Collections.Generic.List<CUnit>();
		foreach (CSubUnit brigade in headquarters ? unit.SubUnits.GetRange(1, unit.SubUnits.Count - 1)
			: unit.SubUnits.GetRange(0, unit.SubUnits.Count - 1))
		{
			var created = new CUnit(EUnitKind.Division, country.Tag) { Id = ++state.LastUnitId, Location = unit.Location, Base = unit.Base };
			country.Units.Add(created);
			// Before a commander is asked: a mod may give a division of one brigade a place where a full command has none.
			CSubUnitTransfer.Move(state, country, brigade, created);
			foreach (CUnit? above in headquarters ? new[] { unit, unit.Parent } : new[] { unit.Parent })
			{
				if (above is not null && CDeployment.MayTakeSubordinate(state, above, created))
				{
					CAgentUnits.Attach(state, created, above);
					break;
				}
			}
			CCombats.CheckForCombat(state, created, created.Location);
			units.Add(created);
			COutlinerLayout.Join(country, unit, created);
		}
		if (!headquarters)
		{
			CLeaders.SetLeader(state, unit, null, false, false);
		}
		foreach (CUnit created in units)
		{
			CLeaders.SetLeader(state, created, null, false, false);
		}
		state.ForgetPositions();
	}

	/// <summary>
	/// The split: for every brigade but one, a new unit of the old one's level and owner, in its province and at its base,
	/// put under the old one's commander where he may take it; the old unit's first brigade moved into it by the original's
	/// tests, and a new unit left empty taken out again. A land unit and every land unit made lose their leaders.
	/// </summary>
	public static void Split(CGameState state, CCountry country, CUnit unit)
	{
		int made = unit.SubUnits.Count - 1;
		var units = new System.Collections.Generic.List<CUnit>();
		for (int i = 0; i < made; i++)
		{
			var created = new CUnit(unit.Kind, country.Tag) { Id = ++state.LastUnitId, Location = unit.Location, Base = unit.Base };
			country.Units.Add(created);
			if (unit.Parent is { } parent && CDeployment.MayTakeSubordinate(state, parent, created))
			{
				CAgentUnits.Attach(state, created, parent);
			}
			// Each takes the first brigade the old unit holds, so a first brigade that may not go keeps every one back.
			CSubUnit first = unit.SubUnits[0];
			if (CSubUnitTransfer.MayTake(state, country, created, first, sameProvince: true))
			{
				CSubUnitTransfer.Move(state, country, first, created);
				CCombats.CheckForCombat(state, created, created.Location);
				units.Add(created);
				COutlinerLayout.Join(country, unit, created);
			}
			else
			{
				// Ours: the original leaves it empty for its hourly pass to take away.
				CCombatRetreat.RemoveFromGame(state, created, Units.EUnitRemoval.Disbanded);
			}
		}
		if (CMovementRules.IsLandUnit(unit))
		{
			CLeaders.SetLeader(state, unit, null, false, false);
			foreach (CUnit created in units)
			{
				CLeaders.SetLeader(state, created, null, false, false);
			}
		}
		state.ForgetPositions();
	}
}
