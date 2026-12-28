using System.Collections.Generic;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The choice <c>front_sectors</c>: the garrison targets a corps' division has to hold, those its garrison brigades leave
/// over, with how many each wants. They are shared out with the line, so a corps on guard has its sector where it stands
/// guard. Ours; see <c>docs/mechanics/sectors.md</c>, section 2.
/// </summary>
public static class CGarrisonPosts
{
	/// <summary>The posts as the split just left the targets and the garrisons; a target named twice wants both its shares.</summary>
	public static void Note(CAgent agent, IReadOnlyList<int> targets, IReadOnlyList<CUnit> garrisons)
	{
		agent.GarrisonPosts.Clear();
		if (targets.Count == 0)
		{
			return;
		}
		// As the garrisons are shared out (moving.md, section 7.4), a threat aside: that passes, and a sector lasts.
		int each = garrisons.Count / targets.Count, extra = garrisons.Count % targets.Count;
		for (int index = 0; index < targets.Count; index++)
		{
			int wanted = each + (index < extra ? 1 : 0);
			agent.GarrisonPosts[targets[index]] = agent.GarrisonPosts.GetValueOrDefault(targets[index]) + wanted;
		}
		foreach (CUnit unit in garrisons)
		{
			int place = CAgentUnits.DestinationOrPlace(unit);
			if (CArmyRole.Of(unit) == CArmyRole.Garrison && agent.GarrisonPosts.TryGetValue(place, out int left))
			{
				agent.GarrisonPosts[place] = left - 1;
			}
		}
		foreach (int province in new List<int>(agent.GarrisonPosts.Keys))
		{
			if (agent.GarrisonPosts[province] <= 0)
			{
				agent.GarrisonPosts.Remove(province);
			}
		}
	}
}
