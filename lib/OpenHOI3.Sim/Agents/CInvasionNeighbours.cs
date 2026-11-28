using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The nearest coastal province worth landing on in an enemy's area beside a province's own: over the areas beside it,
/// those held - by their first province's controller - by a country the country is at war with, the rebels or a war
/// nobody declared covering that province, each of their provinces with a sea beside it scored by its distance by sea to
/// the province, and 34 for each enemy land unit standing on it; the least under a million, the first of equals. The
/// original's <c>CEU3AI::PickNearestInvadableNeighbourProvince</c>
/// (<c>reversing/findings/FINDINGS-invasion.md</c>, section 13). See <c>docs/mechanics/moving.md</c>, section 15.
/// </summary>
public static class CInvasionNeighbours
{
	/// <summary>What each enemy land unit on a province adds to its score.</summary>
	private const double PerEnemy = 34.0;

	private const float None = 1_000_000f;

	public static int? Nearest(CGameState state, CCountry country, CProvince from)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		if (network.AreaOf(from.Id) is not { } own)
		{
			return null;
		}
		float best = None;
		int? chosen = null;
		foreach (CSupplyArea area in own.Neighbours)
		{
			if (area.Provinces.Count == 0 || state.Province(area.Provinces[0]).Controller is not { } holder || holder == country.Tag
				|| !CMovementRules.IsEnemyIn(state, country.Tag, holder, area.Provinces[0]))
			{
				continue;
			}
			foreach (int id in area.Provinces)
			{
				CProvince province = state.Province(id);
				if (province.PortSea < 1)
				{
					continue;
				}
				int enemies = 0;
				foreach (CUnit unit in state.UnitsIn(id))
				{
					if (CMovementRules.IsLandUnit(unit) && !unit.IsRemoved && CMovementRules.IsEnemyIn(state, unit.Owner, country.Tag, id))
					{
						enemies++;
					}
				}
				// The original's NavalDistanceTo in thousandths, over 1000: the table's own figure.
				float score = (float)(state.NavalDistances.Between(province, from) + PerEnemy * enemies);
				if (score < best)
				{
					best = score;
					chosen = id;
				}
			}
		}
		return chosen;
	}
}
