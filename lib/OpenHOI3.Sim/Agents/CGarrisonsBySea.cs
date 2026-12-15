using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An enhanced game's fix <c>garrisons_by_sea</c>: a block of land short of garrisons takes them from another by sea, and a
/// division on its way counts as the garrison of the block it is shipped to (<c>docs/mechanics/moving.md</c>, section 7.2).
/// The block it is shipped to is told by its sealift target, which the save keeps, and that it is the split's by its
/// garrison mark, kept for it from the day it is sent to the day it is counted ashore - nothing else is remembered of
/// which were shipped, so a division out of its agent's hands for a day loses nothing.
/// </summary>
public static class CGarrisonsBySea
{
	/// <summary>
	/// The block of land - region group - a division is shipped to: its sealift target's, where it does not stand in that
	/// block - on other ground, or at sea aboard; none where it has no target or the target is on its own ground.
	/// </summary>
	public static CSupplyGroup? SeaGroup(Func<int, CSupplyArea?> areaOf, CUnit unit)
	{
		if (unit.SealiftTarget <= 0 || areaOf(unit.SealiftTarget)?.RegionGroup is not { } target)
		{
			return null;
		}
		return ReferenceEquals(areaOf(unit.Location)?.RegionGroup, target) ? null : target;
	}

	/// <summary>
	/// One the split ships as a garrison, still on its way - a marked garrison bound by sea for a block it does not stand
	/// in: not released as surplus nor let go at sea by the sealift, nor sent anywhere on its own ground by the garrison
	/// fill, and its mark not taken for standing where the country holds no land.
	/// </summary>
	public static bool IsShipped(CGameState state, Func<int, CSupplyArea?> areaOf, CUnit unit)
	{
		return state.Rules.Chooses(Rules.EChoice.GarrisonsBySea) && unit.IsGarrison && SeaGroup(areaOf, unit) is not null;
	}

	/// <summary>
	/// Whether a unit going aboard or coming ashore keeps its garrison mark, where the original clears every unit's at both:
	/// a marked garrison still holding the target it is shipped with. One let go of its target on the way is as any unit.
	/// </summary>
	public static bool KeepsItsMark(CGameState state, CUnit unit)
	{
		return state.Rules.Chooses(Rules.EChoice.GarrisonsBySea) && unit.IsGarrison && unit.SealiftTarget > 0;
	}

	/// <summary>
	/// A division the sealift fills no area with: one the split has marked a garrison, which is its block's. The split counts
	/// garrisons by its targets and the sealift divisions by each area's need, so one shipped to a block the split found
	/// short was otherwise taken back, the hour it landed, for an area the sealift found short. One stranded outside the
	/// theatre is brought in all the same.
	/// </summary>
	public static bool IsKeptFromTheSealift(CGameState state, CUnit unit)
	{
		return state.Rules.Chooses(Rules.EChoice.GarrisonsBySea) && unit.IsGarrison && !unit.IsStranded;
	}

	/// <summary>
	/// Whether a theatre's garrisons beyond its garrison targets - which the split counts for the block of the theatre's
	/// largest area - are brought to that block by sea: only home, where the theatre holds the province the country is
	/// governed from and the block is that province's. Anywhere else they are left where they stand, as the original
	/// leaves them: the largest block of a theatre overseas is not where its spare divisions belong - the Pacific
	/// theatre's is Alaska, and Hawaii's spare divisions sailed there in December 1941 - while Britain's home theatre
	/// brings Northern Ireland's home. A block short by its own targets takes by sea all the same.
	/// </summary>
	public static bool BringsTheRestBySea(CCountry country, CTheatre theatre, Func<int, CSupplyArea?> areaOf, CSupplyGroup largest)
	{
		int capital = country.ActingCapital;
		return capital > 0 && theatre.AllProvinces.Contains(capital) && ReferenceEquals(areaOf(capital)?.RegionGroup, largest);
	}

	/// <summary>
	/// The marked garrisons under the agent's headquarters that this count leaves out and that are their block's all the
	/// same, by the block - the one each stands in or, where it is bound by sea for another, that one:
	/// one the invasion planner holds, which takes a division for a day or three; one it has let go that the agent's
	/// lists, sorted once a day, do not hold yet; and one waiting for a transport with no target in another block. The
	/// original's split does not see them, so the block counts one short and marks another from its own ground; the fix
	/// does not ship one in for a garrison that has not gone, to drop it again the day the first is counted back. Not
	/// one aboard a transport, which is leaving, and not one of the agent's own listed and bound by sea, which is counted
	/// among those coming (<see cref="Coming"/>).
	/// </summary>
	public static Dictionary<CSupplyGroup, int> Away(CAgent agent, Func<int, CSupplyArea?> areaOf, HashSet<CUnit> committed)
	{
		var away = new Dictionary<CSupplyGroup, int>();
		if (agent.Unit is not { } headquarters)
		{
			return away;
		}
		var listed = new HashSet<CUnit>(agent.Land);
		var waiting = new Stack<CUnit>();
		waiting.Push(headquarters);
		while (waiting.Count > 0)
		{
			CUnit unit = waiting.Pop();
			foreach (CUnit below in unit.Children)
			{
				// What is under an agent of its own is that agent's.
				if (below.Agent is null)
				{
					waiting.Push(below);
				}
			}
			if (unit.Kind != EUnitKind.Division || unit.IsRemoved || !unit.IsGarrison || unit.Transport is not null
				|| committed.Contains(unit))
			{
				continue;
			}
			CSupplyGroup? bound = SeaGroup(areaOf, unit);
			if (bound is not null && listed.Contains(unit))
			{
				continue;
			}
			if ((bound ?? areaOf(unit.Location)?.RegionGroup) is { } block)
			{
				away[block] = away.GetValueOrDefault(block) + 1;
			}
		}
		return away;
	}

	/// <summary>
	/// The agent's divisions on their way by sea that the split does not count among its committed - aboard, or waiting
	/// for a transport - by the block each is bound for, in the order of the agent's land units. By their targets alone.
	/// </summary>
	public static Dictionary<CSupplyGroup, List<CUnit>> Coming(CAgent agent, Func<int, CSupplyArea?> areaOf, HashSet<CUnit> committed)
	{
		var coming = new Dictionary<CSupplyGroup, List<CUnit>>();
		foreach (CUnit unit in agent.Land)
		{
			if (unit.Kind != EUnitKind.Division || unit.IsRemoved || committed.Contains(unit)
				|| SeaGroup(areaOf, unit) is not { } target)
			{
				continue;
			}
			if (!coming.TryGetValue(target, out List<CUnit>? list))
			{
				coming[target] = list = new List<CUnit>();
			}
			list.Add(unit);
		}
		return coming;
	}
}
