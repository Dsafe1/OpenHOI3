using OpenHOI3.Sim.Combat;
using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The aircraft a plan wants, one count a unit type - the null type first, then the unit files' types in the order the
/// folder lists them: interceptors and tactical bombers for every forty brigades the theatre has and calls for, transport
/// planes for its airborne units, strategic bombers for its strategic targets, naval bombers by the fleets it faces, and
/// multi-role fighters for half of the tactical, naval and transport wants. The AI's arm of the original's force planner, <c>CAIUnit_ComputePlanForces</c>.
/// See <c>docs/mechanics/agents.md</c>, section 9.
/// </summary>
public static class CAircraftWants
{
	private const ENamedType HeavyCruiser = ENamedType.HeavyCruiser;
	private const long HeavyCruiserWeight = 70;
	private const long CapitalWeight = 150;
	private const long AnyShip = 20;

	/// <summary>Brigades for each interceptor and tactical bomber wanted.</summary>
	private const int PerAircraft = 40;

	/// <summary>Brigades each division the theatre calls for counts as.</summary>
	private const int PerDivision = 3;

	/// <summary>
	/// The unit types in the original's order: the unit files as the folder lists them, which on NTFS is by their names
	/// folded to capitals - taken here as the types' keys so ordered (inferred). Made once a game, the types never
	/// changing in one, each key folded once and not at every comparison.
	/// </summary>
	public static IReadOnlyList<CSubUnitType> Order(CGameState state)
	{
		if (state.PlanTypeOrder is { } made)
		{
			return made;
		}
		var folded = new List<(string Key, CSubUnitType Type)>(state.SubUnitTypes.Count);
		foreach (CSubUnitType type in state.SubUnitTypes.Values)
		{
			folded.Add((type.Key.ToUpperInvariant(), type));
		}
		folded.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
		var types = new List<CSubUnitType>(folded.Count);
		foreach ((_, CSubUnitType type) in folded)
		{
			types.Add(type);
		}
		state.PlanTypeOrder = types;
		return types;
	}

	/// <summary>The place in the plan's counts of the type that stands for a named type, or -1 where none does.</summary>
	public static int IndexOf(CGameState state, ENamedType named)
	{
		return CNamedTypes.Find(state, named) is { } type ? IndexOf(state, type) : -1;
	}

	/// <summary>A type's place in the plan's counts: one past its place in the order.</summary>
	public static int IndexOf(CGameState state, CSubUnitType type)
	{
		IReadOnlyList<CSubUnitType> types = Order(state);
		for (int index = 0; index < types.Count; index++)
		{
			if (ReferenceEquals(types[index], type))
			{
				return index + 1;
			}
		}
		return -1;
	}

	/// <summary>The plan's counts padded with noughts to one a type, as setting its area does.</summary>
	public static void Pad(CGameState state, CUnitPlan plan)
	{
		int size = state.SubUnitTypes.Count + 1;
		while (plan.Min.Count < size)
		{
			plan.Min.Add(0);
		}
	}

	public static void Update(CGameState state, CCountry country, CAgent agent)
	{
		if (agent.Unit is not { } unit)
		{
			return;
		}
		var min = new int[state.SubUnitTypes.Count + 1];
		int brigades = 0;
		foreach (CUnit land in agent.Land)
		{
			brigades += land.SubUnits.Count;
		}
		// The demand: three brigades a division the theatre calls for, and the divisions its invasions were short - a count of
		// units added to one of brigades, as the original adds them (FINDINGS-forceneeds.md, section 4).
		int want = (int)((brigades + agent.DivisionNeed * PerDivision + agent.InvasionBrigadeNeed) / PerAircraft);
		// Each want is written on the first type of its chain the country may use, and not at all where it may use none.
		CSubUnitType? transportPlane = Usable(state, country, EAiWant.TransportPlane);
		int planes = TransportPlanes(agent, transportPlane);
		if (planes != 0)
		{
			min[IndexOf(state, transportPlane!)] = planes;
		}
		// The tactical bombers' count, or the CAS that stands in for them: multi-role asks for half of either.
		int tactical = 0;
		if (Usable(state, country, EAiWant.Interceptor) is { } interceptor)
		{
			min[IndexOf(state, interceptor)] = want;
		}
		if (Usable(state, country, EAiWant.TacticalBomber) is { } bomber)
		{
			min[IndexOf(state, bomber)] = want;
			tactical = want;
		}
		if (Usable(state, country, EAiWant.StrategicBomber) is { } strategic)
		{
			min[IndexOf(state, strategic)] = StrategicBombers(state, agent);
		}
		long naval = NavalScore(agent);
		agent.EnemySightings.Clear();
		foreach (CUnit fleet in agent.EnemyFleets)
		{
			agent.EnemySightings.Add(fleet.Location);
		}
		if (Usable(state, country, EAiWant.NavalBomber) is { } navalBomber)
		{
			min[IndexOf(state, navalBomber)] = (int)System.Math.Round(naval / 1000m, System.MidpointRounding.ToEven);
		}
		if (Usable(state, country, EAiWant.MultiRole) is { } multiRole)
		{
			// Half the tactical bombers, half the naval score and half the transport planes, rounded to even once.
			min[IndexOf(state, multiRole)] = (int)System.Math.Round(tactical / 2m + naval / 2000m + planes / 2m,
				System.MidpointRounding.ToEven);
		}
		if (!Same(unit.Plan.Min, min))
		{
			state.Outbox.Add(new CSetPlanForcesCommand(country.Tag, unit.Id, min));
		}
	}

	/// <summary>
	/// The transport planes the agent's airborne land units want: each unit's transport weight, whole and cut, summed in
	/// single precision over a plane's capacity and rounded to even - nought with no airborne unit or no transport plane
	/// the country may build (FINDINGS-forceneeds.md, section 4). With a capacity of nought the original's division would
	/// give the integer indefinite; ours gives nought.
	/// </summary>
	private static int TransportPlanes(CAgent agent, CSubUnitType? plane)
	{
		if (agent.Airborne.Count == 0 || plane is null)
		{
			return 0;
		}
		float tonnage = 0f;
		foreach (CUnit army in agent.Airborne)
		{
			tonnage = (float)((double)tonnage + (float)(CUnitTotals.Sum(army, CSubUnitType.TransportWeight).Raw / 1000));
		}
		float capacity = (float)(plane.Stats[CTransport.TransportCapability].Raw / 1000.0);
		if (capacity <= 0f)
		{
			return 0;
		}
		return (int)System.Math.Round((float)(tonnage / (double)capacity), System.MidpointRounding.ToEven);
	}

	/// <summary>
	/// The strategic bombers the agent's strategic targets want: each province's local IC and crude oil made, in single
	/// precision, summed and a three-hundredth taken, halved where the agent has an operations area of its own, rounded to
	/// even where above nought (FINDINGS-forceneeds.md, section 4).
	/// </summary>
	private static int StrategicBombers(CGameState state, CAgent agent)
	{
		float sum = 0f;
		foreach (int id in agent.StrategicTargets)
		{
			CProvince target = state.Province(id);
			float ic = (float)(target.Modifier[CIndustrialCapacity.ProvinceLocalIc].Raw / 1000.0);
			float oil = (float)(target.CurrentProducing[EGoods.CrudeOil].Raw / 1000.0);
			sum = (float)((double)sum + (float)((double)ic + oil));
		}
		sum = (float)(sum / 300.0);
		if (agent.Area.Count > 0)
		{
			sum = (float)(sum * 0.5);
		}
		return sum > 0f ? (int)System.Math.Round(sum, System.MidpointRounding.ToEven) : 0;
	}

	/// <summary>
	/// The enemy's fleets handed to the agent less its side's, in thousandths: a heavy cruiser 70, a capital ship 150 and any
	/// ship but a submarine 20 of theirs; the same off for its own side's but for a transport.
	/// </summary>
	private static long NavalScore(CAgent agent)
	{
		long score = 0;
		foreach (CUnit fleet in agent.EnemyFleets)
		{
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				score += Weight(ship, CShipCensus.IsSubmarine(ship));
			}
		}
		foreach (CUnit fleet in agent.FriendlyFleets)
		{
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				score -= Weight(ship, CShipCensus.IsTransport(ship));
			}
		}
		return score;
	}

	/// <summary>
	/// One ship's weight, one of three and never more: a heavy cruiser 70, else a capital ship 150, else any ship but the
	/// one left out 20 - a heavy cruiser, itself a capital ship in the unit files, counted once (both sighting loops of
	/// CAIUnit_ComputePlanForces; reversing/findings/FINDINGS-liveread.md, section 78).
	/// </summary>
	private static long Weight(CSubUnit ship, bool leftOut)
	{
		if (ship.Type.Named == HeavyCruiser)
		{
			return HeavyCruiserWeight;
		}
		if (CShipCensus.IsCapital(ship))
		{
			return CapitalWeight;
		}
		return leftOut ? 0 : AnyShip;
	}

	/// <summary>The first type of a want's chain the country has the use of, or null.</summary>
	public static CSubUnitType? Usable(CGameState state, CCountry country, EAiWant want)
	{
		return CAiWants.FirstThat(state, want, type => CUnitAvailability.MayUse(state, country, type));
	}

	/// <summary>The type a want is written on whether or not the country has the use of one: the first it has, else the chain's last.</summary>
	public static CSubUnitType? Picked(CGameState state, CCountry country, EAiWant want)
	{
		return CAiWants.FirstOrLast(state, want, type => CUnitAvailability.MayUse(state, country, type));
	}

	private static bool Same(List<int> had, int[] now)
	{
		for (int index = 0; index < now.Length; index++)
		{
			if ((index < had.Count ? had[index] : 0) != now[index])
			{
				return false;
			}
		}
		return true;
	}
}
