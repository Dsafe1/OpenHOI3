using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// What a change of diplomacy does to a country's battles, the original's <c>CCombatManager_RecheckCountry</c>: those
/// between countries no longer enemies are ended, decided for nobody, and the country's units in no battle look for one
/// where they stand - so a peace stops the fighting at once, and a declaration starts it. An enhanced game's define
/// keeps some of them going. See <c>docs/mechanics/war.md</c>, section 5.
/// </summary>
public static class CBattleRecheck
{
	/// <summary>
	/// An enhanced game's define, in the section <c>military</c>: how many battles in a hundred are fought on to their
	/// decision when their countries stop being enemies. None where a mod does not give it, as in the original.
	/// </summary>
	public const string GoOnDefine = "OPENHOI_PEACE_BATTLES_GO_ON";

	public static void Run(CGameState state, CCountry country)
	{
		var over = new List<CCombat>();
		foreach (CUnit unit in country.UnitsInOrder())
		{
			foreach (CCombat combat in unit.Combats)
			{
				if (over.Contains(combat))
				{
					continue;
				}
				if (IsLive(state, combat))
				{
					// At war again: another peace asks anew whether it goes on.
					combat.GoesOnInPeace = false;
				}
				else if (!combat.GoesOnInPeace)
				{
					over.Add(combat);
				}
			}
		}
		foreach (CCombat combat in over)
		{
			// The end of one lets its units look for another, which may be this one's end too.
			if (!state.Combats.Contains(combat) || IsLive(state, combat))
			{
				continue;
			}
			if (GoesOn(state, combat))
			{
				combat.GoesOnInPeace = true;
				continue;
			}
			CCombats.Finish(state, combat);
		}
		foreach (CUnit unit in country.UnitsInOrder())
		{
			if (!unit.IsRemoved && !unit.IsRetreating && !unit.IsFighting)
			{
				CCombats.CheckForCombat(state, unit, unit.Location);
			}
		}
	}

	/// <summary>
	/// Whether a battle is still one between enemies, the original's <c>CCombat::IsLive</c>: both sides have a unit, no
	/// country of a side is an enemy of another of its own, and every country of each side is an enemy of at least one of
	/// the other - in a declared war, or by being the rebels. An undeclared war does not count.
	/// </summary>
	public static bool IsLive(CGameState state, CCombat combat)
	{
		CCombatSide attacker = combat.Attacker;
		CCombatSide defender = combat.Defender;
		return attacker.Units.Count > 0 && defender.Units.Count > 0
			&& attacker.Standing.Count > 0 && defender.Standing.Count > 0
			&& !attacker.Standing.Exists(one => IsEnemyOfAny(state, one, attacker))
			&& !defender.Standing.Exists(one => IsEnemyOfAny(state, one, defender))
			&& attacker.Standing.TrueForAll(one => IsEnemyOfAny(state, one, defender))
			&& defender.Standing.TrueForAll(one => IsEnemyOfAny(state, one, attacker));
	}

	private static bool IsEnemyOfAny(CGameState state, CCountryTag country, CCombatSide side)
	{
		return side.Standing.Exists(other => CMovementRules.IsEnemy(state, country, other));
	}

	/// <summary>
	/// Whether an enhanced game lets the battle be fought on: one between two sides wholly at peace with each other, by a
	/// roll of the game's own. One whose sides still have enemies across it ends as the original's does, and those begin
	/// it again between themselves.
	/// </summary>
	private static bool GoesOn(CGameState state, CCombat combat)
	{
		if (!state.Rules.Enhanced || !state.Defines.Has(CManpower.MilitarySection, GoOnDefine)
			|| combat.Attacker.Units.Count == 0 || combat.Defender.Units.Count == 0)
		{
			return false;
		}
		long share = state.Defines[CManpower.MilitarySection, GoOnDefine].Raw / CFixedPoint.Scale;
		if (share <= 0 || combat.Attacker.Standing.Exists(one => combat.Defender.Standing.Exists(
			other => CMovementRules.IsEnemyIn(state, one, other, combat.Province))))
		{
			return false;
		}
		return state.Random.Next(100) < share;
	}
}
