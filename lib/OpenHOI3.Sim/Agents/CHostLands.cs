using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The lands of faction members at peace that a country lines up in for a mod's prepared front with <c>from_allies</c>
/// (<see cref="CUnitAi.HostLands"/>): opened to its agents before the hour's passes and closed after them, so that nothing
/// outside the passes - a battle, a save, a replay - finds them open. Ours. See <c>docs/mechanics/moving.md</c>, section 11.8.
/// </summary>
public static class CHostLands
{
	/// <summary>Whether the country's agents may use the holder's land this hour, though the two fight no war together.</summary>
	public static bool IsHost(CCountry country, CCountryTag? holder)
	{
		return country.UnitAi.HostLands.Count > 0 && holder is { } tag && country.UnitAi.HostLands.Contains(tag);
	}

	/// <summary>
	/// The hosts' land joined to the country's in the blocks the AI plans by (<see cref="CSupplyArea.RegionGroup"/>), as it is
	/// for two that fight side by side: a block apart is one to be reached by sea. The areas changed and the block each was in,
	/// for <see cref="Close"/>; null for none.
	/// </summary>
	public static Dictionary<CSupplyArea, CSupplyGroup?>? Open(CGameState state)
	{
		Dictionary<CSupplyArea, CSupplyGroup?>? before = null;
		foreach (CCountry country in state.Countries)
		{
			if (country.UnitAi.HostLands.Count > 0)
			{
				Join(CSupplyNetworks.Refresh(state), country, before ??= new Dictionary<CSupplyArea, CSupplyGroup?>());
			}
		}
		return before;
	}

	/// <summary>Every area back in its own block, and no land open to anybody.</summary>
	public static void Close(CGameState state, Dictionary<CSupplyArea, CSupplyGroup?>? before)
	{
		if (before is not null)
		{
			foreach ((CSupplyArea area, CSupplyGroup? group) in before)
			{
				area.RegionGroup = group;
			}
		}
		foreach (CCountry country in state.Countries)
		{
			country.UnitAi.HostLands.Clear();
		}
	}

	/// <summary>From the country's own areas over those of its hosts that touch: the block met joined to the one come from.</summary>
	private static void Join(CSupplyNetwork network, CCountry country, Dictionary<CSupplyArea, CSupplyGroup?> before)
	{
		var seen = new HashSet<CSupplyArea>();
		var waiting = new Queue<CSupplyArea>();
		foreach (CSupplyArea area in network.Areas)
		{
			if (area.Controller == country.Tag && seen.Add(area))
			{
				waiting.Enqueue(area);
			}
		}
		while (waiting.Count > 0)
		{
			CSupplyArea area = waiting.Dequeue();
			foreach (CSupplyArea beside in area.Neighbours)
			{
				bool host = IsHost(country, beside.Controller);
				if (!host && (beside.Controller != country.Tag || !IsHost(country, area.Controller)))
				{
					continue;
				}
				if (area.RegionGroup is { } into && beside.RegionGroup is { } from && !ReferenceEquals(into, from))
				{
					Merge(into, from, before);
				}
				if (host && seen.Add(beside))
				{
					waiting.Enqueue(beside);
				}
			}
		}
	}

	private static void Merge(CSupplyGroup into, CSupplyGroup from, Dictionary<CSupplyArea, CSupplyGroup?> before)
	{
		// A block of its own, the network's left as they are.
		var joined = new CSupplyGroup { Order = into.Order };
		joined.Areas.AddRange(into.Areas);
		joined.Areas.AddRange(from.Areas);
		foreach (CSupplyArea area in joined.Areas)
		{
			before.TryAdd(area, area.RegionGroup);
			area.RegionGroup = joined;
		}
	}
}
