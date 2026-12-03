using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An agent told that a province has changed hands - the original's <c>CAIUnit::OnProvinceControllerChanged</c>. It
/// answers only a province its own country lost, beside its theatre, in an area of three provinces or fewer, and sends
/// its land units in by the plain way until it has twice the enemy's brigades there. A counter-attack into a small area:
/// an island, an enclave, a province risen in revolt. See <c>docs/mechanics/moving.md</c>, section 7.7.
/// </summary>
public static class CProvinceLost
{
	/// <summary>The most provinces the lost one's area may have.</summary>
	private const int SmallArea = 3;

	/// <summary>The least mean strength a unit is sent at, in thousandths: a third.</summary>
	private const long LeastStrength = 330;

	/// <summary>A score at or above this is no candidate.</summary>
	private const double Unreachable = 10_000_000;

	/// <summary>The idle divisions beside a war candidate a unit is weighed against.</summary>
	private const int IdleScale = 10;

	/// <summary>
	/// Every agent of the country that lost the province is told, in its list's order. Only while the country's AI
	/// runs its units, or for an agent whose headquarters the player has handed to it.
	/// </summary>
	public static void ControllerChanged(CGameState state, CProvince province, CCountryTag? old)
	{
		if (state.IsBeingMade || state.Country(old) is not { } country)
		{
			return;
		}
		foreach (CAgent agent in new List<CAgent>(country.UnitAi.Agents))
		{
			if (agent.Unit is { } unit && (country.UnitAi.RunsUnits || unit.Agent is not null))
			{
				Answer(state, country, agent, province);
			}
		}
	}

	/// <summary>
	/// Whether any agent of the old holder would go past the answer's first three tests - the province beside its theatre,
	/// the area around it small, and an enemy's land unit in that area, without which it needs nobody there - which read
	/// the game's state alone: where none would, the answer does nothing, and the change of hands neither makes the supply
	/// network for it nor runs it. One answer asked of each of hundreds of provinces handed over at a surrender made the
	/// network again for each; and a country's land given away by a decision, taken in the order of its numbers, is a
	/// small area of its own at nearly every step, with no enemy in it.
	/// </summary>
	public static bool MayAnswer(CGameState state, CProvince province, CCountryTag? old)
	{
		if (state.IsBeingMade || state.Country(old) is not { } country)
		{
			return false;
		}
		bool beside = false;
		foreach (CAgent agent in country.UnitAi.Agents)
		{
			if (agent.Unit is { } unit && (country.UnitAi.RunsUnits || unit.Agent is not null) && BesideTheatre(state, agent, province))
			{
				beside = true;
				break;
			}
		}
		if (!beside)
		{
			return false;
		}
		List<int> area = CSupplyNetworks.AreaAround(state, province.Id);
		if (area.Count == 0 || area.Count > SmallArea)
		{
			return false;
		}
		// The answer wants twice the enemy's brigades in the area: with no enemy there it wants none and sends none.
		foreach (int id in area)
		{
			foreach (CUnit other in state.Positions.Of(id))
			{
				if (CMovementRules.IsLandUnit(other) && other.SubUnits.Count > 0
					&& CMovementRules.IsEnemyIn(state, country.Tag, other.Owner, id))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// An enhanced game's fix <c>rebels_answered_daily</c>: once a day, every province the country owns that the rebels hold
	/// is answered again by each of its agents, as though it had just been lost - in the provinces' order, the agents' order
	/// within each. The original answers only at the moment of the change, so units that were busy then, or that retook
	/// another province first, are never sent again, and a rising is left to stand for good (docs/mechanics/moving.md,
	/// section 7.7). Again, an empty province wants one brigade, and a unit already bound for enemy land is left on its way.
	/// </summary>
	public static void AnswerRebelHeld(CGameState state, CCountry country)
	{
		foreach (CProvince province in state.Provinces)
		{
			if (province.Owner != country.Tag || province.Controller?.Value != Revolts.CRebelFactions.Rebels)
			{
				continue;
			}
			foreach (CAgent agent in new List<CAgent>(country.UnitAi.Agents))
			{
				if (agent.Unit is not null)
				{
					Answer(state, country, agent, province, again: true);
				}
			}
		}
	}

	/// <summary>
	/// One agent's answer to a province its country lost - or, <paramref name="again"/>, to one the rebels still hold, under
	/// the fix <c>rebels_answered_daily</c>.
	/// </summary>
	public static void Answer(CGameState state, CCountry country, CAgent agent, CProvince province, bool again = false)
	{
		Action<string>? trace = state.AiTrace is { } t && t.Country == country.Tag ? t.Write : null;
		if (!BesideTheatre(state, agent, province))
		{
			return;
		}
		// The area as it stands after the change, worked out alone: the network itself is not made again here, which the
		// recording's replay would not do (docs/replay.md, section 3).
		List<int> area = CSupplyNetworks.AreaAround(state, province.Id);
		trace?.Invoke($"  lost {province.Id} to {province.Controller}: {agent.Unit?.Name} beside it, area of {area.Count}");
		if (area.Count == 0 || area.Count > SmallArea)
		{
			return;
		}
		var inArea = new HashSet<int>(area);
		int enemy = 0;
		foreach (int id in area)
		{
			foreach (CUnit other in state.Positions.Of(id))
			{
				if (CMovementRules.IsLandUnit(other) && CMovementRules.IsEnemyIn(state, country.Tag, other.Owner, id))
				{
					enemy += other.SubUnits.Count;
				}
			}
		}
		var listed = new List<CUnit>();
		int ours = 0;
		foreach (CUnit unit in agent.Land)
		{
			int place = CAgentUnits.DestinationOrPlace(unit);
			if (place > 0 && (inArea.Contains(place) || HasEdgeInto(state, place, inArea)))
			{
				ours += unit.SubUnits.Count;
				listed.Add(unit);
			}
		}
		// Answered again, an empty province still wants a brigade: nobody is ever sent into one at the moment of loss, a rising
		// always standing in it then.
		int need = (again ? Math.Max(2 * enemy, 1) : 2 * enemy) - ours;
		trace?.Invoke($"  lost {province.Id}{(again ? " (again)" : "")}: enemy brigades {enemy}, ours {ours}, need {need}, land units {agent.Land.Count}");
		while (need > 0)
		{
			CUnit? best = null;
			double least = Unreachable;
			foreach (CUnit unit in agent.Land)
			{
				if (listed.Contains(unit) || unit.IsRemoved || unit.Location <= 0
					|| !CUnitMayLeave.Allows(state, country, unit, null, strict: false, notDefending: true)
					|| CTransportReservation.IsReserved(state, unit))
				{
					trace?.Invoke($"    {unit.Name}@{unit.Location}: listed, gone, may not leave or reserved");
					continue;
				}
				// Answered again, one already on its way into enemy land - another rising most often - is left on its way:
				// otherwise two risings answered each day would send the same units back and forth between them.
				if (again && CAgentUnits.Destination(unit) is > 0 and var bound && state.Province(bound).Controller is { } holder
					&& CMovementRules.IsEnemyIn(state, country.Tag, holder, bound))
				{
					trace?.Invoke($"    {unit.Name}@{unit.Location}: on its way into enemy land at {bound}");
					continue;
				}
				CUnitShares.Of(state, unit, out long strength, out _);
				long speed = CMovementSpeed.SlowestBrigade(unit).Raw / CFixedPoint.Scale;
				if (strength < LeastStrength || speed <= 0)
				{
					trace?.Invoke($"    {unit.Name}@{unit.Location}: strength {strength}, speed {speed}");
					continue;
				}
				int idle = CUnitMayLeave.IdleBeside(state, country, unit, listed);
				if (idle < 1)
				{
					trace?.Invoke($"    {unit.Name}@{unit.Location}: idle {idle}");
					continue;
				}
				double score = (double)CMapDistance.Between(state.Province(unit.Location), province, state.MapWidth) / speed;
				if (CArmyRole.Of(unit) == CArmyRole.Headquarters)
				{
					score *= 10;
				}
				score *= System.Math.Max(IdleScale - idle, 1);
				if (unit.IsFighting)
				{
					score *= 2;
				}
				trace?.Invoke($"    {unit.Name}@{unit.Location}: score {score:0.0}, reach {CAiMoves.CanReach(state, country, unit, province.Id, ERouteSafety.Plain)}");
				if (score < least && CAiMoves.CanReach(state, country, unit, province.Id, ERouteSafety.Plain)
					&& CUnitMayLeave.Allows(state, country, unit, null, strict: true, notDefending: true))
				{
					best = unit;
					least = score;
				}
			}
			if (best is null)
			{
				trace?.Invoke($"  lost {province.Id}: nobody sent");
				return;
			}
			trace?.Invoke($"  lost {province.Id}: sends {best.Name}@{best.Location}");
			listed.Add(best);
			need -= best.SubUnits.Count;
			CAiMoves.Move(state, country, best, province.Id, safe: false);
		}
	}

	/// <summary>Some edge of the province, not impassable, to a land province stamped with the agent's theatre.</summary>
	private static bool BesideTheatre(CGameState state, CAgent agent, CProvince province)
	{
		foreach (CProvinceEdge edge in province.Edges)
		{
			CProvince beside = state.Province(edge.To);
			if (edge.Kind != EProvinceEdgeKind.Impassable && !beside.IsSea && beside.TheatreId == agent.Theatre)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether a province has an edge into the area.</summary>
	private static bool HasEdgeInto(CGameState state, int province, HashSet<int> area)
	{
		foreach (CProvinceEdge edge in state.Province(province).Edges)
		{
			if (area.Contains(edge.To))
			{
				return true;
			}
		}
		return false;
	}
}
