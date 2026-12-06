using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An enhanced game's fix <c>garrisons_by_sea</c>: a block of land short of garrisons takes them from another by sea, and a
/// division on its way counts as the garrison of the block it is shipped to (<c>docs/mechanics/moving.md</c>, section 7.2).
/// The block it is shipped to is told by its sealift target, which the save keeps.
/// </summary>
public static class CGarrisonsBySea
{
	/// <summary>
	/// The block of land - region group - a division is shipped to: its sealift target's, where that is another block than
	/// the one it stands in; none where it has no target, the target is on its own ground, or it stands at sea.
	/// </summary>
	public static CSupplyGroup? SeaGroup(Func<int, CSupplyArea?> areaOf, CUnit unit)
	{
		if (unit.SealiftTarget <= 0 || areaOf(unit.SealiftTarget)?.RegionGroup is not { } target
			|| areaOf(unit.Location)?.RegionGroup is not { } here)
		{
			return null;
		}
		return ReferenceEquals(here, target) ? null : target;
	}

	/// <summary>
	/// One the split shipped as a garrison, still on its way: not released as surplus nor let go at sea by the sealift, nor
	/// sent anywhere on its own ground by the garrison fill.
	/// </summary>
	public static bool IsShipped(CGameState state, CAgent agent, CUnit unit)
	{
		return state.Rules.Has(Rules.EFix.GarrisonsBySea) && agent.GarrisonsShipped.Contains(unit.Id) && unit.SealiftTarget > 0;
	}

	/// <summary>
	/// The agent's shipped garrisons pruned - those no longer its land units, removed, without a target, or ashore in their
	/// target's block let go - and those left that the split does not count among its committed, by the block they are
	/// bound for: aboard, or waiting for a transport.
	/// </summary>
	public static Dictionary<CSupplyGroup, int> Coming(CAgent agent, Func<int, CSupplyArea?> areaOf, HashSet<CUnit> committed)
	{
		var land = new Dictionary<int, CUnit>();
		foreach (CUnit unit in agent.Land)
		{
			land[unit.Id] = unit;
		}
		agent.GarrisonsShipped.RemoveWhere(id => !land.TryGetValue(id, out CUnit? unit) || unit.IsRemoved || unit.SealiftTarget <= 0
			|| areaOf(unit.SealiftTarget)?.RegionGroup is not { } target
			|| ReferenceEquals(areaOf(unit.Location)?.RegionGroup, target));
		var coming = new Dictionary<CSupplyGroup, int>();
		foreach (int id in agent.GarrisonsShipped)
		{
			CUnit unit = land[id];
			if (!committed.Contains(unit) && areaOf(unit.SealiftTarget)?.RegionGroup is { } target)
			{
				coming[target] = coming.GetValueOrDefault(target) + 1;
			}
		}
		return coming;
	}
}
