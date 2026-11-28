using System.Collections.Generic;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// A plan's objectives: on a hot theatre, every province of the areas beyond its fronts that a front-worthy enemy holds,
/// at twenty a victory point with the strategy's wish to take it and a hundred for what a friend asked; and the provinces
/// friends at war have asked the country to take. The original's <c>GenerateUnitObjectives</c> and
/// <c>RebuildPriorityProvinces</c>. See <c>docs/mechanics/agents.md</c>, section 7.4.
/// </summary>
public static class CPlanObjectives
{
	private const int PerPoint = 20;

	private const int Asked = 100;

	/// <summary>
	/// At war only: the provinces asked of the country by those it hears - every other member of its faction that is itself
	/// at war, in the faction's order, then every country not hostile to it, in the countries' order - each asker's in the
	/// order asked and a province twice where two asked it. The original's <c>CEU3AI::RebuildPriorityProvinces</c>
	/// (FINDINGS-aifields.md, the record's account of it).
	/// </summary>
	public static void RebuildPriorityProvinces(CGameState state, CCountry country)
	{
		List<int> provinces = country.UnitAi.PriorityProvinces;
		provinces.Clear();
		if (!state.IsAtWar(country.Tag))
		{
			return;
		}
		var askers = new List<CCountryTag>();
		foreach (CCountry member in CCountryLists.FactionMembers(state, country.Faction))
		{
			if (member.Tag != country.Tag && state.IsAtWar(member.Tag))
			{
				askers.Add(member.Tag);
			}
		}
		foreach (CCountryTag other in NonHostile(state, country))
		{
			if (!askers.Contains(other))
			{
				askers.Add(other);
			}
		}
		foreach (CCountryTag asker in askers)
		{
			foreach ((int province, CCountryTag asked) in state.AlliedObjectives.Asking(asker))
			{
				if (asked == country.Tag)
				{
					provinces.Add(province);
				}
			}
		}
	}

	/// <summary>
	/// The countries not hostile to the country, as the original's day makes them: every other owning provinces, fighting
	/// beside it and not at war with it, neither the rebels, in the countries' order. Ours: made when asked, where the
	/// original's list is the day's (<c>CCountry::RebuildNeighbours</c>'s <c>non_hostile_countries</c>, which also holds
	/// the country itself, passed over here as there).
	/// </summary>
	private static List<CCountryTag> NonHostile(CGameState state, CCountry country)
	{
		var countries = new List<CCountryTag>();
		if (country.Tag.Value == Revolts.CRebelFactions.Rebels)
		{
			return countries;
		}
		CCountryFacts facts = CCountryFacts.Of(state);
		foreach (CCountry other in state.Countries)
		{
			if (other.Tag == country.Tag || other.Tag.Value == Revolts.CRebelFactions.Rebels || facts.OwnedCount(other.Tag) <= 0
				|| !CCountryLists.FightingTogether(state, country.Tag, other.Tag) || CCountryLists.AtWar(state, country.Tag, other.Tag))
			{
				continue;
			}
			countries.Add(other.Tag);
		}
		return countries;
	}

	public static void Generate(CGameState state, CCountry country, CAgent agent)
	{
		if (agent.Unit is not { } unit || CAgents.TheatreOf(state, country, agent) is not { } theatre)
		{
			return;
		}
		var objectives = new List<CObjective>();
		if (theatre.IsHot)
		{
			foreach (CSupplyArea area in AreasBeyond(state, country, theatre))
			{
				foreach (int id in area.Provinces)
				{
					int priority = state.Province(id).Points * PerPoint + country.Strategy.ConquerProvinces.WeightOf(id)
						+ (country.UnitAi.PriorityProvinces.Contains(id) ? Asked : 0);
					if (priority >= 1)
					{
						objectives.Add(new CObjective(id, priority));
					}
				}
			}
		}
		if (!Same(unit.Plan.Objectives, objectives))
		{
			state.Outbox.Add(new CSetPlanObjectivesCommand(country.Tag, unit.Id, objectives));
		}
	}

	/// <summary>The areas beyond a front, hot or facing a front-worthy enemy, whose first province a front-worthy enemy holds.</summary>
	private static List<CSupplyArea> AreasBeyond(CGameState state, CCountry country, CTheatre theatre)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		var areas = new List<CSupplyArea>();
		foreach (CFront front in theatre.Fronts)
		{
			if (!front.IsHot && (front.Enemy is not { } enemy || !CFrontWorthy.Is(state, country, enemy)))
			{
				continue;
			}
			foreach (int id in front.Provinces)
			{
				foreach (CProvinceEdge edge in state.Province(id).Edges)
				{
					if (edge.Kind == EProvinceEdgeKind.Impassable || network.AreaOf(edge.To) is not { } area
						|| areas.Contains(area) || area.Provinces.Count == 0)
					{
						continue;
					}
					if (state.Province(area.Provinces[0]).Controller is { } holder && CFrontWorthy.Is(state, country, holder))
					{
						areas.Add(area);
					}
				}
			}
		}
		return areas;
	}

	private static bool Same(List<CObjective> had, List<CObjective> now)
	{
		if (had.Count != now.Count)
		{
			return false;
		}
		for (int index = 0; index < had.Count; index++)
		{
			if (had[index].Province != now[index].Province || had[index].Priority != now[index].Priority)
			{
				return false;
			}
		}
		return true;
	}
}
