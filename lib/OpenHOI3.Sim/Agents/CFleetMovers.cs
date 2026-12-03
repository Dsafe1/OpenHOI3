using System.Collections.Generic;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// Fleets put under the theatres that want them - nothing sails: each submarine fleet to the agent hunting the most
/// convoys it has not the submarines for, each surface fleet to the agent facing the largest share of the enemy's ships
/// for the share of the country's ships it holds; and transports gathered at a theatre's sealift port until they can
/// carry its troops. The original's <c>CEU3AI_DistributeFleetsToTheatres</c> and
/// <c>CEU3AI_GatherTransportsForTheatres</c>. See <c>docs/mechanics/agents.md</c>, section 10.4.
/// </summary>
public static class CFleetMovers
{
	private const long Whole = 1000;

	private const long Nobody = -10_000 * Whole;

	/// <summary>The surface score a fleet's best starts from.</summary>
	private const float NobodyScore = -10_000f;

	public static void Distribute(CGameState state, CCountry country)
	{
		var agents = new List<CAgent>();
		foreach (CAgent agent in country.UnitAi.Agents)
		{
			if (agent.Unit is not null)
			{
				agents.Add(agent);
			}
		}
		if (agents.Count == 0)
		{
			return;
		}
		var fleets = new List<CUnit>();
		foreach (CUnit unit in country.UnitsInOrder())
		{
			if (unit.Kind == EUnitKind.Navy && !unit.IsRemoved && unit.Agent is null)
			{
				fleets.Add(unit);
			}
		}
		var subs = new Dictionary<CAgent, long>();
		var holding = new Dictionary<CAgent, long>();
		long total = 0;
		foreach (CUnit fleet in fleets)
		{
			CShipCensus census = CShipCensus.Of(fleet);
			long surface = census.Carriers + census.Capitals + census.Screens;
			total += surface;
			if (Topmost(fleet) is { } at)
			{
				subs[at] = subs.GetValueOrDefault(at) + census.Submarines;
				holding[at] = holding.GetValueOrDefault(at) + surface;
			}
		}
		var wants = new Dictionary<CAgent, long>();
		long sum = 0;
		foreach (CAgent agent in agents)
		{
			if (CAgents.TheatreOf(state, country, agent) is { Ports.Count: > 0 })
			{
				long ships = 0;
				foreach (CUnit enemy in agent.EnemyFleets)
				{
					ships += enemy.SubUnits.Count;
				}
				wants[agent] = ships;
				sum += ships;
			}
		}
		foreach (CUnit fleet in fleets)
		{
			CShipCensus census = CShipCensus.Of(fleet);
			CAgent? current = Topmost(fleet);
			CAgent? best = null;
			if (census.Submarines > 0)
			{
				long currentTerm = current is null || current.SubmarineWant <= 0
					? Nobody
					: (current.SubmarineWant - subs.GetValueOrDefault(current) + fleet.SubUnits.Count) * Whole;
				long most = 0;
				foreach (CAgent agent in agents)
				{
					if (agent.SubmarineWant <= 0)
					{
						continue;
					}
					long score = (agent.SubmarineWant - subs.GetValueOrDefault(agent)) * Whole - currentTerm;
					if (score > most)
					{
						most = score;
						best = agent;
					}
				}
				if (best is not null && !ReferenceEquals(best, current))
				{
					if (current is not null)
					{
						subs[current] = subs.GetValueOrDefault(current) - census.Submarines;
					}
					subs[best] = subs.GetValueOrDefault(best) + census.Submarines;
				}
			}
			else if (sum > 0 && total > 0)
			{
				// Every agent with a unit is asked, one with no ports wanting nought; its share is what it holds with the fleet's
				// ships added - or taken away where the fleet is already its - over the country's ships, in single precision as the
				// original works it (FINDINGS-liveread.md, section 138).
				long n = fleet.SubUnits.Count;
				float most = NobodyScore;
				foreach (CAgent agent in agents)
				{
					long held = holding.GetValueOrDefault(agent) + (ReferenceEquals(agent, current) ? -n : n);
					float share = (float)((double)(float)held / (double)(float)total);
					float wanted = (float)((double)(float)wants.GetValueOrDefault(agent) / (double)(float)sum);
					float score = (float)((double)wanted - (double)share);
					if ((double)score > (double)most)
					{
						most = score;
						best = agent;
					}
				}
				if (best is not null && !ReferenceEquals(best, current))
				{
					if (current is not null)
					{
						holding[current] = holding.GetValueOrDefault(current) - n;
					}
					holding[best] = holding.GetValueOrDefault(best) + n;
				}
			}
			if (best is not null && !ReferenceEquals(best, current) && best.Unit is { } headquarters)
			{
				Move(state, country, fleet, best, current, headquarters);
			}
		}
	}

	/// <summary>
	/// Transport fleets taken by each agent with troops for the sea until its transports can carry them: of the country's
	/// fleets with no agent of their own, no order, a whole unit of capability and another agent above them, the best by
	/// 10 - min(distance by sea to the agent's port / 400, 10) + capability, in single precision, the first of equals. A
	/// fleet whose agent lists troops for the sea itself is taken only by an agent whose troops bound for an enemy's
	/// debark weigh a whole unit or more, and more than it can carry. The original's
	/// <c>CEU3AI_GatherTransportsForTheatres</c>, read whole on the listing.
	/// </summary>
	public static void Gather(CGameState state, CCountry country)
	{
		System.Action<string>? trace = state.AiTrace is { } t && t.Country == country.Tag ? t.Write : null;
		foreach (CAgent agent in country.UnitAi.Agents)
		{
			trace?.Invoke($"  transports for {agent.Unit?.Name}: port {agent.SealiftPort}, weight {agent.SealiftWeight}, fleets {agent.TransportFleets.Count}");
			if (agent.Unit is not { } headquarters || agent.SealiftPort <= 0 || agent.SealiftWeight <= 0)
			{
				continue;
			}
			float bound = WeightToEnemyDebark(state, country, agent, headquarters);
			// What this agent has taken, made again for each agent: a fleet another took this pass is still its old agent's
			// until the command runs, so a later agent may take it too and its attach, coming last, holds - Britain's 3rd
			// Transport Ship Squadron taken by Far East Command and then East Africa Command (FINDINGS-liveread.md, section 73).
			var taken = new HashSet<CUnit>();
			long have = 0;
			foreach (CUnit fleet in agent.TransportFleets)
			{
				have += CTransport.Capacity(fleet);
			}
			CProvince port = state.Province(agent.SealiftPort);
			while (agent.SealiftWeight > have)
			{
				CUnit? best = null;
				CAgent? bestFrom = null;
				float bestScore = 0f;
				foreach (CUnit fleet in country.UnitsInOrder())
				{
					if (fleet.Kind != EUnitKind.Navy || fleet.IsRemoved || fleet.Agent is not null || IsBusy(fleet))
					{
						continue;
					}
					long capability = CTransport.Capacity(fleet);
					CAgent? from = Topmost(fleet);
					if (capability < 1 || ReferenceEquals(from, agent) || taken.Contains(fleet))
					{
						continue;
					}
					// A fleet of an agent with its own troops for the sea goes only where the taker's bound for an enemy's
					// coast weigh a whole unit and more than it carries.
					if (from is { SealiftWeight: > 0 } && (bound < 1f || (double)(float)have >= bound))
					{
						trace?.Invoke($"    {fleet.Name}: its agent {from.Unit?.Name} ships troops itself (weight {from.SealiftWeight}); ours bound for an enemy {bound}");
						continue;
					}
					// Nought where there is no way, as where it lies in the port: the original's, kept (enhanced.md).
					long distance = state.NavalDistances.Between(state.Province(fleet.Location), port);
					float far = (float)(distance / 400.0);
					if (far > MostFar)
					{
						far = MostFar;
					}
					float score = (float)((double)(float)(10.0 - far) + (float)capability);
					if (score > bestScore)
					{
						bestScore = score;
						best = fleet;
						bestFrom = from;
					}
				}
				if (best is null)
				{
					trace?.Invoke($"    no transport fleet to take; have {have}");
					break;
				}
				trace?.Invoke($"    takes {best.Name} ({CTransport.Capacity(best)}) from {bestFrom?.Unit?.Name}");
				if (best.Parent is not null)
				{
					state.Outbox.Add(new CDetachUnitCommand(country.Tag, best.Id));
				}
				taken.Add(best);
				have += CTransport.Capacity(best);
				Move(state, country, best, agent, bestFrom, headquarters);
			}
		}
	}

	/// <summary>The most ten of the distance's term.</summary>
	private const float MostFar = 10f;

	/// <summary>
	/// The weight of the agent's land units bound by sea for its plan's debark, where an enemy holds it: each unit's
	/// transport weight, uncut, summed in single precision; nought otherwise. The original's
	/// <c>CAIUnit_SealiftWeightToEnemyDebark</c>.
	/// </summary>
	private static float WeightToEnemyDebark(CGameState state, CCountry country, CAgent agent, CUnit headquarters)
	{
		int debark = headquarters.Plan.Debark;
		if (debark <= 0 || state.Province(debark).Controller is not { } holder
			|| !CMovementRules.IsEnemyIn(state, country.Tag, holder, debark))
		{
			return 0f;
		}
		float weight = 0f;
		foreach (CUnit unit in agent.Land)
		{
			if (unit.SealiftTarget == debark)
			{
				weight = (float)((double)weight + (float)(CUnitTotals.Sum(unit, CSubUnitType.TransportWeight).Raw / 1000.0));
			}
		}
		return weight;
	}

	/// <summary>Any order but none: the original asks each order's own test, true for all but the null order.</summary>
	private static bool IsBusy(CUnit fleet) => fleet.Order is not (EUnitOrder.None or EUnitOrder.Move);

	private static void Move(CGameState state, CCountry country, CUnit fleet, CAgent to, CAgent? from, CUnit headquarters)
	{
		state.Outbox.Add(new CAttachUnitCommand(country.Tag, fleet.Id, headquarters.Id));
		to.ReplanSubordinates = true;
		if (from is not null)
		{
			from.ReplanSubordinates = true;
		}
	}

	private static CAgent? Topmost(CUnit unit)
	{
		CAgent? found = null;
		for (CUnit? at = unit.Parent; at is not null; at = at.Parent)
		{
			if (at.Agent is { } agent)
			{
				found = agent;
			}
		}
		return found;
	}
}
