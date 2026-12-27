using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// A land unit come off a fleet hung under one of its country's theatres' headquarters - the theatre of where it came
/// ashore, else of an agent whose focus takes that ground in, else of the port nearest it by sea, else of the acting
/// capital - where an AI runs the country's units and its chain is headed by another theatre's. The original's helper
/// both agents' unloading hooks call (<c>CEU3AI_AttachLandedUnit</c> in the fact base). See
/// <c>docs/mechanics/moving.md</c>, section 15.
/// </summary>
public static class CLandedUnits
{
	/// <summary>Nearer by sea than this, and the port's theatre takes the unit.</summary>
	private const long Far = 10_000_000;

	/// <summary>Posts the attach, where the rule finds a theatre the unit is not in already.</summary>
	/// <param name="province">Where the unit came ashore: the province it steps into, or the fleet's.</param>
	public static void HangUnder(CGameState state, CCountry country, CUnit unit, int province)
	{
		if (province <= 0 || province >= state.Provinces.Count)
		{
			return;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		if (network.AreaOf(province) is null || !country.UnitAi.RunsUnits)
		{
			return;
		}
		CUnit top = unit;
		while (top.Parent is not null)
		{
			top = top.Parent;
		}
		// Only a unit whose chain a theatre heads is moved: one standing alone stays as it is.
		if (top.Kind != EUnitKind.Theatre)
		{
			return;
		}
		if (Choose(state, network, country, state.Province(province)) is not { } chosen
			|| !state.Theatres.TryGetValue(chosen, out CTheatre? theatre)
			|| CTheatres.Headquarters(state, theatre) is not { } headquarters
			|| ReferenceEquals(CTheatres.FindFor(state, top), theatre))
		{
			return;
		}
		state.AttachTrace?.Invoke(unit, headquarters, "come ashore");
		state.Outbox.Add(new CAttachUnitCommand(country.Tag, unit.Id, headquarters.Id));
	}

	/// <summary>The number of the theatre the unit goes under, or null where there is none.</summary>
	private static int? Choose(CGameState state, CSupplyNetwork network, CCountry country, CProvince ashore)
	{
		CSupplyArea? area = null;
		if (ashore.Controller == country.Tag)
		{
			// Its own ground: the province's theatre where it is the country's, else the nearest port's.
			if (Own(state, country, ashore.Id) is { } own)
			{
				return own.Id;
			}
			return NearestPort(state, network, country, ashore) ?? Capital(state, country);
		}
		if (CApproaches.MayOperateIn(state, country, ashore.Controller))
		{
			area = network.AreaOf(ashore.Id);
		}
		else if (CMovementRules.IsEnemyIn(state, country.Tag, ashore.Controller, ashore.Id))
		{
			// An enemy's beach: the first land beside it of the country's own with a theatre of its own, or the area of the
			// last beside it the country may operate in.
			foreach (CProvinceEdge edge in ashore.Edges)
			{
				CProvince beside = state.Province(edge.To);
				if (edge.Kind == EProvinceEdgeKind.Impassable || beside.IsSea)
				{
					continue;
				}
				if (beside.Controller == country.Tag)
				{
					if (Own(state, country, beside.Id) is { } own)
					{
						return own.Id;
					}
				}
				else if (CApproaches.MayOperateIn(state, country, beside.Controller))
				{
					area = network.AreaOf(beside.Id);
				}
			}
		}
		if (area is not null)
		{
			// The first agent whose focus takes the area in gives its theatre; one with none sends the look to the ports.
			foreach (CAgent agent in country.UnitAi.Agents)
			{
				if (agent.FocusAreas.Contains(area))
				{
					if (agent.Theatre != 0)
					{
						return agent.Theatre;
					}
					break;
				}
			}
		}
		return NearestPort(state, network, country, ashore) ?? Capital(state, country);
	}

	/// <summary>The province's theatre, where it is the country's own.</summary>
	private static CTheatre? Own(CGameState state, CCountry country, int province)
	{
		return CTheatreProvinces.Of(state, province) is { } theatre && theatre.Country == country.Tag ? theatre : null;
	}

	/// <summary>
	/// The theatre of the country's port nearest the province by sea, of the country's areas in the network's order and
	/// each area's ports in theirs, the first of equals; only a port whose theatre is the country's counts. A port with
	/// no way by sea is at nought, as the original's table has it.
	/// </summary>
	private static int? NearestPort(CGameState state, CSupplyNetwork network, CCountry country, CProvince ashore)
	{
		int? chosen = null;
		long least = Far;
		foreach (CSupplyArea area in Convoys.CSupplyConvoys.AreasOf(network, country))
		{
			foreach (int port in area.Ports)
			{
				if (network.AreaOf(port) is null)
				{
					continue;
				}
				long distance = state.NavalDistances.Between(state.Province(port), ashore);
				if (distance < least && Own(state, country, port) is { } theatre)
				{
					chosen = theatre.Id;
					least = distance;
				}
			}
		}
		return chosen;
	}

	/// <summary>The acting capital's theatre, whoever's it is - the original asks nothing of it.</summary>
	private static int? Capital(CGameState state, CCountry country)
	{
		return country.ActingCapital > 0 && CTheatreProvinces.Of(state, country.ActingCapital) is { } theatre ? theatre.Id : null;
	}
}
