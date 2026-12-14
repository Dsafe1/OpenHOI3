using System.Collections.Generic;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// Air units, transport planes and paratroopers moved between a country's theatres once a day: every unit holding a
/// transport plane or a paratrooper brigade to the theatre of the capital; otherwise to the first agent the move gains more
/// than 1, over the five listed types the unit holds, by the plans' group differences and what this pass has moved already;
/// or a tactical bomber to a theatre facing a war candidate from one that is not - in an enhanced game, under the fix
/// <c>bombers_settle</c>, not where the gain would give it back the next day. The original's
/// <c>CEU3AI_DistributeAirToTheatres</c> (reversing/findings/FINDINGS-agents.md, F.4). See
/// <c>docs/mechanics/agents.md</c>, section 10.3.
/// </summary>
public static class CAirDistribution
{
	private static readonly ENamedType[] Pulled = { ENamedType.TransportPlane, ENamedType.ParatrooperBrigade };

	/// <summary>
	/// What the war-candidate move asks a unit to hold. Nothing else it holds bars it: an interceptor, a multi-role fighter or
	/// a CAS wing beside the bomber goes with it (FINDINGS-liveread.md, section 136).
	/// </summary>
	private static readonly ENamedType[] Tactical = { ENamedType.TacticalBomber };

	/// <summary>The types the gain is summed over; each counted by its group's entry of the plan's difference.</summary>
	private static readonly ENamedType[] Listed =
	{
		ENamedType.TacticalBomber, ENamedType.StrategicBomber, ENamedType.NavalBomber, ENamedType.TransportPlane,
		ENamedType.ParatrooperBrigade,
	};

	/// <summary>A current agent's difference where the unit has none.</summary>
	private const int NoAgent = -1000;

	public static void Run(CGameState state, CCountry country)
	{
		int capitalTheatre = country.Capital > 0 && country.Capital < state.Provinces.Count
			? state.Province(country.Capital).TheatreId : 0;
		var moved = new HashSet<CUnit>();
		bool settle = state.Rules.Has(Rules.EFix.BombersSettle);
		// The groups each listed type's want may stand under: that of every type that counts as it - one, the type's own,
		// where no unit file says otherwise; several where an enhanced game's want is written on another type that
		// counts as it (units.md, section 10.2).
		var groups = new List<int>[Listed.Length];
		for (int i = 0; i < Listed.Length; i++)
		{
			groups[i] = new List<int>();
		}
		foreach (CSubUnitType type in state.SubUnitTypes.Values)
		{
			int i = type.Named is { } named ? System.Array.IndexOf(Listed, named) : -1;
			if (i < 0)
			{
				continue;
			}
			int group = CPlanWants.GroupOf(state, type).DatabaseIndex;
			if (!groups[i].Contains(group))
			{
				groups[i].Add(group);
			}
		}
		// Each agent's group difference for each listed type as the pass finds it, and what the pass has moved to it (+)
		// or from it (-) since.
		var differences = new Dictionary<CAgent, int[]>();
		var tallies = new Dictionary<CAgent, int[]>();
		foreach (CAgent agent in country.UnitAi.Agents)
		{
			if (agent.Unit is { } unit)
			{
				int[] byGroup = CPlanWants.GroupDifference(state, unit);
				var byListed = new int[Listed.Length];
				for (int i = 0; i < Listed.Length; i++)
				{
					foreach (int group in groups[i])
					{
						byListed[i] += byGroup[group];
					}
				}
				differences[agent] = byListed;
				tallies[agent] = new int[Listed.Length];
			}
		}
		foreach (CAgent agent in country.UnitAi.Agents)
		{
			if (agent.Unit is not { } headquarters)
			{
				continue;
			}
			foreach (CUnit unit in country.UnitsInOrder())
			{
				if (unit.IsRemoved || moved.Contains(unit) || ReferenceEquals(unit, headquarters) || unit.Kind == EUnitKind.Theatre
					|| ReferenceEquals(CAgentUnits.NearestAgent(unit), agent) || unit.CarriedBy is not null)
				{
					continue;
				}
				bool goes = agent.Theatre == capitalTheatre && Holds(unit, Pulled);
				bool tallied = false;
				int[] counts = CountListed(unit);
				CAgent? current = CAgentUnits.NearestAgent(unit);
				if (!goes)
				{
					long gain = 0;
					for (int i = 0; i < Listed.Length; i++)
					{
						if (counts[i] == 0 || groups[i].Count == 0)
						{
							continue;
						}
						int mine = differences[agent][i] - tallies[agent][i] - counts[i];
						int theirs = current is not null && differences.TryGetValue(current, out int[]? diff)
							? diff[i] + counts[i] - tallies[current][i]
							: NoAgent + counts[i];
						gain += mine - theirs;
					}
					goes = gain > 1;
					if (!goes && unit.Kind == EUnitKind.Air && Holds(unit, Tactical)
						&& agent.FrontierWarCandidate && current is { FrontierWarCandidate: false }
						&& !(settle && GivenBack(differences, tallies, groups, counts, agent, current)))
					{
						goes = true;
					}
					tallied = goes;
				}
				if (!goes)
				{
					continue;
				}
				// The pass's tally, kept for every listed type on a move by the gain or the war candidate, not by the capital's pull.
				if (tallied)
				{
					for (int i = 0; i < Listed.Length; i++)
					{
						if (counts[i] == 0 || groups[i].Count == 0)
						{
							continue;
						}
						tallies[agent][i] += counts[i];
						if (current is not null && tallies.TryGetValue(current, out int[]? from))
						{
							from[i] -= counts[i];
						}
					}
				}
				moved.Add(unit);
				state.Outbox.Add(new CAttachUnitCommand(country.Tag, unit.Id, headquarters.Id));
			}
		}
	}

	/// <summary>
	/// An enhanced game's fix <c>bombers_settle</c>: whether the next pass's gain would take the unit straight back from
	/// the war candidate's agent to its current one. Moved, the unit's count leaves the one's want and joins the other's,
	/// so that gain is the current agent's want less what this pass has moved to it, less the candidate's the same way,
	/// summed over the listed types the unit holds - given back where it is more than 1.
	/// </summary>
	private static bool GivenBack(Dictionary<CAgent, int[]> differences, Dictionary<CAgent, int[]> tallies, List<int>[] groups,
		int[] counts, CAgent candidate, CAgent current)
	{
		if (!differences.TryGetValue(current, out int[]? theirs) || !differences.TryGetValue(candidate, out int[]? mine))
		{
			return false;
		}
		long back = 0;
		for (int i = 0; i < Listed.Length; i++)
		{
			if (counts[i] == 0 || groups[i].Count == 0)
			{
				continue;
			}
			back += (theirs[i] - tallies[current][i]) - (mine[i] - tallies[candidate][i]);
		}
		return back > 1;
	}

	/// <summary>How many brigades or wings of each listed type the unit holds itself.</summary>
	private static int[] CountListed(CUnit unit)
	{
		var counts = new int[Listed.Length];
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			int i = brigade.Type.Named is { } named ? System.Array.IndexOf(Listed, named) : -1;
			if (i >= 0)
			{
				counts[i]++;
			}
		}
		return counts;
	}

	private static bool Holds(CUnit unit, ENamedType[] types)
	{
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			if (brigade.Type.Named is { } named && System.Array.IndexOf(types, named) >= 0)
			{
				return true;
			}
		}
		return false;
	}
}
