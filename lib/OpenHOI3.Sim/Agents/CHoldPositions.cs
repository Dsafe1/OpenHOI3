using System.Collections.Generic;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The hold positions of a plan at the Withdraw stance, made in place of nothing - the scored positions are made beside
/// them - over the area of operations in its order: a province that is its own depot, not yet a position, is one weighted
/// 100; any other names a position weighted 50 - itself, or the friendly neighbour it may fall back on: its one friendly
/// neighbour outside the area where that one's forts (and ten for a crossing or a river kept) outweigh its own forts and
/// the enemy's crossings, or the first friendly neighbour inside the area where none is outside. Each province is a
/// position once. The original's <c>CAIUnit::RebuildOpsAreaProvinceRecords</c>. See <c>docs/mechanics/moving.md</c>,
/// section 3.1.
/// </summary>
public static class CHoldPositions
{
	private const long Whole = 1000;

	private const long DepotWeight = 100 * Whole;

	private const long Weight = 50 * Whole;

	public static void Rebuild(CGameState state, CCountry country, CAgent agent)
	{
		agent.HoldPositions.Clear();
		var made = new HashSet<int>();
		var area = new HashSet<int>(agent.Area);
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		foreach (int id in agent.Area)
		{
			if (network.DepotOf(id) == id && made.Add(id))
			{
				agent.HoldPositions.Add(new CPosition(id, DepotWeight));
				continue;
			}
			// A depot already a position goes on as any other province.
			int position = Position(state, country, area, state.Province(id));
			if (made.Add(position))
			{
				agent.HoldPositions.Add(new CPosition(position, Weight));
			}
		}
	}

	private static int Position(CGameState state, CCountry country, HashSet<int> area, CProvince province)
	{
		int crossings = 0;
		int friendly = 0;
		int inArea = 0;
		CProvince? kept = null;
		// Set wherever a neighbour is kept across a crossing or a river, and never cleared - even by one kept later across
		// plain ground.
		bool crossed = false;
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable)
			{
				continue;
			}
			CProvince beside = state.Province(edge.To);
			if (beside.IsSea)
			{
				continue;
			}
			bool crossing = edge.Kind is EProvinceEdgeKind.Crossing or EProvinceEdgeKind.River;
			if (beside.Controller is { } holder && CCountryLists.IsEnemy(state, country, holder) && crossing)
			{
				crossings++;
			}
			if (!CApproaches.IsFriendly(state, country, beside.Controller))
			{
				continue;
			}
			friendly++;
			if (area.Contains(beside.Id))
			{
				// The first inside the area, and only while nothing is kept.
				inArea++;
				if (kept is null)
				{
					kept = beside;
					crossed |= crossing;
				}
			}
			else
			{
				// The last outside the area.
				kept = beside;
				crossed |= crossing;
			}
		}
		int outside = friendly - inArea;
		if (outside > 1 || kept is null)
		{
			return province.Id;
		}
		if (outside != 1)
		{
			return kept.Id;
		}
		long behind = 10 * Fort(kept) + (crossed ? 10 : 0);
		return behind > 10 * (Fort(province) + crossings) ? kept.Id : province.Id;
	}

	private static long Fort(CProvince province) => province.Modifier[CCombatModifiers.FortLevel].Raw / Whole;
}
