using System.Collections.Generic;
using OpenHOI3.Sim.Ai;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An agent's area of operations: the provinces of the fronts it takes that face hostile land in a real area, or, with
/// none, the whole of the fronts that threaten enough; and what is worked out from it - the enemy's provinces it faces,
/// and whether the frontier is at war. The original's <c>CAIUnit::SetArea</c>, the first and fourth of its replan calls.
/// See <c>docs/mechanics/agents.md</c>, section 8.
/// </summary>
public static class CAgentArea
{
	/// <summary>The least infrastructure a province of an area, or the enemy's beside it, has, in thousandths.</summary>
	private const long LeastInfrastructure = 200;

	/// <summary>The threat from the enemy, and the enemy's effective neutrality, that leave a cold theatre's fronts open.</summary>
	private const long OpenThreat = 40000;

	private const long OpenNeutrality = 20000;

	/// <summary>Threat and antagonism together above which a front is taken whole, where nothing else was.</summary>
	private const int WholeFront = 100;

	/// <summary>The provinces kept nearest a priority province an enemy holds beside a recorded area.</summary>
	private const int NearestKept = 3;

	/// <summary>How near a priority province in a recorded area a province of the area is kept.</summary>
	private const long KeptWithin = 100;

	/// <summary>The first least distance of the nearest search, beyond any.</summary>
	private const long FarAway = 10_000_000;

	public static void Set(CGameState state, CCountry country, CAgent agent)
	{
		agent.AreaDirty = false;
		if (agent.Unit is not { } unit || unit.Kind != Units.EUnitKind.Theatre
			|| CAgents.TheatreOf(state, country, agent) is not { } theatre)
		{
			return;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		CFocusAreas.Rebuild(state, country, agent, theatre);
		agent.Area.Clear();
		var recorded = new List<CSupplyArea>();
		List<CFront> candidates = Candidates(state, country, agent, theatre, recorded);
		// A player's automated headquarters: the fronts facing its objectives' areas, whoever holds them, and those alone.
		HashSet<CSupplyArea> objectiveAreas = ObjectiveAreas(state, network, country, unit);
		HashSet<CFront> facing = FacingObjectives(state, network, country, candidates, objectiveAreas);
		foreach (CFront front in candidates)
		{
			bool faces = facing.Contains(front);
			if (front.Enemy is not { } enemy || !(faces || IsTaken(state, country, theatre, front, enemy, mayOpen: facing.Count == 0)))
			{
				continue;
			}
			// An ally's province, for a mod's prepared front that counts the allies' borders (moving.md, section 11.8).
			bool forAlly = CPreparedFronts.TakesFromAlly(state, country, theatre, front);
			// Of a host's fronts those prepared and no other: its land is open for them alone.
			if (!forAlly && front.Provinces.Count > 0 && CHostLands.IsHost(country, state.Province(front.Provinces[0]).Controller))
			{
				continue;
			}
			foreach (int id in front.Provinces)
			{
				if (!agent.Area.Contains(id) && MayHold(state, network, country, state.Province(id), faces ? objectiveAreas : null,
					forAlly && CPreparedFronts.IsHeldForAlly(state, country, id)))
				{
					agent.Area.Add(id);
				}
			}
		}
		if (recorded.Count > 0)
		{
			PruneByPriority(state, network, country, agent, recorded);
		}
		if (agent.Area.Count == 0)
		{
			foreach (CFront front in theatre.Fronts)
			{
				if (front.Enemy is not { } enemy || Value(state, country, enemy) <= WholeFront)
				{
					continue;
				}
				foreach (int id in front.Provinces)
				{
					CProvince province = state.Province(id);
					if (!agent.Area.Contains(id) && CSupplyFigures.MostInfrastructure(state, province) >= LeastInfrastructure
						&& network.AreaOf(id) is not null)
					{
						agent.Area.Add(id);
					}
				}
			}
		}
		state.Outbox.Add(new CSetPlanAreaCommand(country.Tag, unit.Id, agent.Area));
		AfterArea(state, country, agent, unit);
		CCommandProvince.Choose(state, country, agent, force: false);
		agent.FullPassPending = true;
		agent.HoldProvincesMade = false;
		agent.AirBasesMade = false;
	}

	/// <summary>
	/// The theatre's own fronts, then those of its subject's theatres in its focus areas; and the focus areas opened by one
	/// of the country's priority provinces, in their order, recorded for the prune.
	/// </summary>
	private static List<CFront> Candidates(CGameState state, CCountry country, CAgent agent, CTheatre theatre, List<CSupplyArea> recorded)
	{
		var fronts = new List<CFront>(theatre.Fronts);
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		foreach (CSupplyArea area in agent.FocusAreas)
		{
			if (!CFrontSearch.Allows(state, country, area, anyUnplayed: false, out bool ownFocus))
			{
				continue;
			}
			if (ownFocus)
			{
				recorded.Add(area);
			}
			if (state.Country(area.Controller) is not { } other)
			{
				continue;
			}
			foreach (CTheatre theirs in other.Strategy.Theatres)
			{
				foreach (CFront front in theirs.Fronts)
				{
					if (front.Provinces.Count == 0 || front.Enemy == country.Tag || fronts.Contains(front)
						|| !ReferenceEquals(network.AreaOf(front.Provinces[0]), area))
					{
						continue;
					}
					if (country.Overlord is not null && front.Enemy is { } enemy && !CCountryLists.IsEnemy(state, country, enemy))
					{
						continue;
					}
					fronts.Add(front);
				}
			}
		}
		return fronts;
	}

	/// <summary>
	/// The area cut to the country's priority provinces in the recorded areas: for each priority province in order, beside a
	/// recorded area and held by an enemy - at war, the rebels either way, or an undeclared war covering it - the three
	/// provinces of the area nearest it are kept; otherwise, in a recorded area, every province of the area within 100 of it.
	/// Then every province of the area in a recorded area and not kept goes. The original's <c>CAIUnit::SetArea</c>,
	/// between the fronts and the second chance (FINDINGS-agents.md, section E.2a).
	/// </summary>
	public static void PruneByPriority(CGameState state, CSupplyNetwork network, CCountry country, CAgent agent,
		List<CSupplyArea> recorded)
	{
		var kept = new HashSet<int>();
		foreach (int id in country.UnitAi.PriorityProvinces)
		{
			CProvince priority = state.Province(id);
			CSupplyArea? at = network.AreaOf(id);
			bool inside = false;
			bool enemy = false;
			foreach (CSupplyArea area in recorded)
			{
				if (at is null)
				{
					break;
				}
				if (ReferenceEquals(area, at))
				{
					// Set and the walk goes on: a later area beside it against an enemy still wins.
					inside = true;
					continue;
				}
				if (area.Neighbours.Contains(at) && HeldByEnemy(state, country, priority))
				{
					enemy = true;
					break;
				}
			}
			if (enemy)
			{
				var nearest = new List<int>();
				while (nearest.Count < NearestKept)
				{
					int best = 0;
					long least = FarAway;
					foreach (int candidate in agent.Area)
					{
						long distance = CMapDistance.Between(state.Province(candidate), priority, state.MapWidth);
						if (distance < least && !nearest.Contains(candidate))
						{
							best = candidate;
							least = distance;
						}
					}
					if (best == 0)
					{
						break;
					}
					nearest.Add(best);
					kept.Add(best);
				}
			}
			else if (inside)
			{
				foreach (int candidate in agent.Area)
				{
					if (CMapDistance.Between(priority, state.Province(candidate), state.MapWidth) <= KeptWithin)
					{
						kept.Add(candidate);
					}
				}
			}
		}
		agent.Area.RemoveAll(id => network.AreaOf(id) is { } area && recorded.Contains(area) && !kept.Contains(id)
			&& !CPreparedFronts.IsHeldForAlly(state, country, id));
	}

	/// <summary>Another country's, at war with the country, the rebels either way, or covered by an undeclared war.</summary>
	private static bool HeldByEnemy(CGameState state, CCountry country, CProvince province)
	{
		if (province.Controller is not { } holder || holder == country.Tag)
		{
			return false;
		}
		return CCountryLists.IsEnemy(state, country, holder) || Wars.CUndeclaredWars.Covers(state, country.Tag, holder, province.Id);
	}

	/// <summary>Hot, a war candidate, or - with the fronts open - a front-worthy enemy.</summary>
	private static bool IsTaken(CGameState state, CCountry country, CTheatre theatre, CFront front, Countries.CCountryTag enemy, bool mayOpen)
	{
		if (front.IsHot || CFrontWorthy.IsWarCandidate(state, country, enemy))
		{
			return true;
		}
		if (!mayOpen)
		{
			return false;
		}
		// A front a mod has the country prepare is lined up, the theatre at war elsewhere or not (moving.md, section 11.8).
		if (CPreparedFronts.IsPrepared(state, country, front))
		{
			return true;
		}
		bool open = !theatre.IsHot || CWarTargets.IsPreparingWarWith(state, country, enemy);
		if (!open && state.Country(enemy) is { } other
			&& CGameState.Status(country, other).Threat.Raw >= OpenThreat
			&& other.EffectiveNeutrality.Raw <= OpenNeutrality)
		{
			open = true;
		}
		return open && CFrontWorthy.Is(state, country, enemy);
	}

	/// <summary>
	/// Infrastructure enough, in a real area, the country's own, a front province or its subject's, and beside hostile land
	/// that is itself in a real area. With <paramref name="forAlly"/>, an ally's province too.
	/// </summary>
	private static bool MayHold(CGameState state, CSupplyNetwork network, CCountry country, CProvince province, HashSet<CSupplyArea>? only, bool forAlly)
	{
		if (CSupplyFigures.MostInfrastructure(state, province) < LeastInfrastructure || network.AreaOf(province.Id) is null)
		{
			return false;
		}
		bool ours = forAlly || province.Controller == country.Tag || CTheatreFigures.IsFrontProvince(state, province, false)
			|| (state.Country(province.Controller) is { } holder && holder.Overlord == country.Tag);
		if (!ours)
		{
			return false;
		}
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable)
			{
				continue;
			}
			CProvince beside = state.Province(edge.To);
			if (!beside.IsSea && IsHostile(state, country, beside.Controller) && network.AreaOf(beside.Id) is { } area
				&& (only is null || only.Contains(area)))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The areas of a player's plan's objectives on land the country does not own; none for a country the AI runs.</summary>
	private static HashSet<CSupplyArea> ObjectiveAreas(CGameState state, CSupplyNetwork network, CCountry country, Units.CUnit unit)
	{
		var areas = new HashSet<CSupplyArea>();
		if (country.UnitAi.RunsUnits)
		{
			return areas;
		}
		foreach (Units.CObjective objective in unit.Plan.Objectives)
		{
			if (state.Province(objective.Province).Owner != country.Tag && network.AreaOf(objective.Province) is { } area)
			{
				areas.Add(area);
			}
		}
		return areas;
	}

	/// <summary>The fronts with a province beside hostile land in one of those areas.</summary>
	private static HashSet<CFront> FacingObjectives(CGameState state, CSupplyNetwork network, CCountry country, List<CFront> fronts, HashSet<CSupplyArea> areas)
	{
		var facing = new HashSet<CFront>();
		if (areas.Count == 0)
		{
			return facing;
		}
		foreach (CFront front in fronts)
		{
			foreach (int id in front.Provinces)
			{
				foreach (CProvinceEdge edge in state.Province(id).Edges)
				{
					CProvince beside = state.Province(edge.To);
					if (edge.Kind != EProvinceEdgeKind.Impassable && !beside.IsSea && IsHostile(state, country, beside.Controller)
						&& network.AreaOf(beside.Id) is { } area && areas.Contains(area))
					{
						facing.Add(front);
					}
				}
			}
		}
		return facing;
	}

	/// <summary>Nobody's, the rebels', or not of the country's side and either not fighting beside it or its enemy.</summary>
	public static bool IsHostile(CGameState state, CCountry country, Countries.CCountryTag? tag)
	{
		if (tag is not { } holder || holder.Value == Revolts.CRebelFactions.Rebels)
		{
			return true;
		}
		if (state.Country(holder) is not { } other)
		{
			return true;
		}
		if (CSupplyRelations.IsSameSide(country, other) || CHostLands.IsHost(country, holder))
		{
			return false;
		}
		return !CCountryLists.FightingTogether(state, country.Tag, holder) || CCountryLists.IsEnemy(state, country, holder);
	}

	/// <summary>
	/// The enemy's threat towards the country in its strategy, and the country's antagonism of it where the AI runs its
	/// units - or, with the fix <c>hostile_threat</c>, the country's own fear of an enemy that antagonises it.
	/// </summary>
	private static int Value(CGameState state, CCountry country, Countries.CCountryTag enemy)
	{
		return CHostileThreat.Of(state, country, enemy, withAntagonism: country.UnitAi.RunsUnits);
	}

	/// <summary>
	/// The original's first replan call: the provinces beside the area, of a front-worthy enemy, with infrastructure
	/// enough - which the enemy's power is counted over.
	/// </summary>
	/// <summary>
	/// What follows a new area, the plan builder's too: its front provinces, the enemy it faces, its approaches and its
	/// positions' scores.
	/// </summary>
	internal static void AfterArea(CGameState state, CCountry country, CAgent agent, Units.CUnit unit)
	{
		RebuildFrontProvinces(state, country, agent);
		Classify(state, country, agent);
		CApproaches.Rebuild(state, country, agent);
		if (unit.Plan.Stance == Units.CUnitPlan.Withdraw)
		{
			CHoldPositions.Rebuild(state, country, agent);
		}
		CAreaScores.Score(state, country, agent, unit.Plan.Stance);
	}

	internal static void RebuildFrontProvinces(CGameState state, CCountry country, CAgent agent)
	{
		agent.FrontProvinces.Clear();
		foreach (int id in agent.Area)
		{
			foreach (CProvinceEdge edge in state.Province(id).Edges)
			{
				if (edge.Kind == EProvinceEdgeKind.Impassable)
				{
					continue;
				}
				CProvince beside = state.Province(edge.To);
				if (beside.IsSea || beside.Controller is not { } holder || !CFrontWorthy.Is(state, country, holder)
					|| Supply.CSupplyFigures.EffectiveInfrastructure(beside) < LeastInfrastructure
					|| agent.FrontProvinces.Contains(beside.Id))
				{
					continue;
				}
				agent.FrontProvinces.Add(beside.Id);
			}
		}
	}

	/// <summary>
	/// The original's <c>ClassifyOpsAreaFrontier</c>: the frontier is at war where a province of the area is beside land
	/// whose controller is the country's enemy - at war with it, the rebels, or in a war nobody declared that covers the
	/// province - which is also a war candidate's - and a war candidate's where it is beside a war candidate's land.
	/// <b>The rebels' land counts</b>: it is what lets a country at peace attack a rising at all
	/// (<see cref="CLandAttack"/> does nothing for a frontier not at war). At first it asked a declared war alone,
	/// and a country at peace stood round the rebels' land and never went in.
	/// </summary>
	private static void Classify(CGameState state, CCountry country, CAgent agent)
	{
		agent.FrontierAtWar = false;
		agent.FrontierWarCandidate = false;
		foreach (int id in agent.Area)
		{
			foreach (CProvinceEdge edge in state.Province(id).Edges)
			{
				if (edge.Kind == EProvinceEdgeKind.Impassable)
				{
					continue;
				}
				CProvince beside = state.Province(edge.To);
				if (beside.IsSea || beside.Controller is not { } holder)
				{
					continue;
				}
				if (holder != country.Tag && (CCountryLists.IsEnemy(state, country, holder)
					|| Wars.CUndeclaredWars.Covers(state, country.Tag, holder, beside.Id)))
				{
					agent.FrontierAtWar = true;
					agent.FrontierWarCandidate = true;
				}
				else if (CFrontWorthy.IsWarCandidate(state, country, holder))
				{
					agent.FrontierWarCandidate = true;
				}
			}
		}
	}
}
