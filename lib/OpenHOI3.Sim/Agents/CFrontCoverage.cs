using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// How much of an agent's exposed front its units hold: of its positions - the hold positions at the Withdraw stance, the
/// scored ones otherwise - those beside an enemy's land in an area of more than five provinces, the share where a land
/// unit of its own side with no subordinates stands, over the fewer of those positions and its committed divisions. The
/// original's <c>CAIUnit_GetFrontCoverage</c>. See <c>docs/mechanics/agents.md</c>, section 8.4.
/// </summary>
public static class CFrontCoverage
{
	private const long Whole = 1000;

	private const int LargeArea = 5;

	public static void Update(CGameState state, CCountry country, CAgent agent)
	{
		agent.Coverage = Of(state, country, agent);
	}

	/// <summary>
	/// The share in thousandths: 0 with no unit or no positions, 1 with none
	/// exposed - committed divisions or not - and 0 with something exposed and no division committed.
	/// </summary>
	private static long Of(CGameState state, CCountry country, CAgent agent)
	{
		if (agent.Unit is null)
		{
			return 0;
		}
		List<CPosition> positions = agent.LinePositions;
		if (positions.Count == 0)
		{
			return 0;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		int exposed = 0;
		int covered = 0;
		foreach (CPosition position in positions)
		{
			if (!IsExposed(state, network, country, state.Province(position.Province)))
			{
				continue;
			}
			exposed++;
			foreach (CUnit unit in state.Positions.Of(position.Province))
			{
				if (CTheatres.IsLand(unit) && CApproaches.IsFriendly(state, country, unit.Owner) && unit.Children.Count == 0)
				{
					covered++;
					break;
				}
			}
		}
		if (exposed == 0)
		{
			return Whole;
		}
		int divisions = agent.Committed.Count;
		if (divisions < 1)
		{
			return 0;
		}
		return covered * Whole / System.Math.Min(exposed, divisions);
	}

	private static bool IsExposed(CGameState state, CSupplyNetwork network, CCountry country, CProvince province)
	{
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable)
			{
				continue;
			}
			CProvince beside = state.Province(edge.To);
			if (beside.IsSea || beside.Controller is not { } holder || !CCountryLists.IsEnemy(state, country, holder))
			{
				continue;
			}
			if (network.AreaOf(edge.To) is { } area && area.Provinces.Count > LargeArea)
			{
				return true;
			}
		}
		return false;
	}
}
