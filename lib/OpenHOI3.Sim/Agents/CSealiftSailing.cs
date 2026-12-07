using System.Collections.Generic;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Missions;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The sealift's sailing step: whether a transport carrying troops at the plan's embark port sails them to debark. Of the
/// agent's land units bound for debark and standing in embark's area: all aboard, it sails; one not aboard that the
/// transports have room for, it sails only where it may stand in debark and the nearest such one is more than 50 hours off;
/// none that fits, it sails where it may stand in debark. It sails under a transport order, or an invasion where debark is
/// enemy-held. The original asks it as a unit boards - <c>CAIUnit::OnUnitBoarded</c>, which also clears the unit's held-back and
/// garrison marks - and in the sealift's pass, and the order it gives runs in the boarding's hour; here the AI asks it as it
/// posts the load, counting the units boarding as aboard, so that the order goes out right behind the load and runs in the
/// same drain (ours: a command posted by another command waits a drain here; <c>reversing/findings/FINDINGS-liveread.md</c>,
/// sections 63 and 89). The original's <c>CAIUnit_SailTransportOrWait</c>. See <c>docs/mechanics/moving.md</c>, section 15.
/// </summary>
public static class CSealiftSailing
{
	/// <summary>Further off than this many hours, a unit still to come is not waited for.</summary>
	private const double FarHours = 50.0;

	/// <summary>Called as a land unit has boarded a fleet: where the fleet has an agent above it, the unit's marks are cleared.</summary>
	public static void OnBoarded(CGameState state, CUnit unit)
	{
		if (unit.Transport is not { } fleet || CAgentUnits.NearestAgent(fleet) is null)
		{
			return;
		}
		unit.IsHeldBack = false;
		// An enhanced game's fix garrisons_by_sea: a garrison holding the target it is shipped with keeps its mark aboard, as
		// it does coming ashore - the mark is what tells the sealift it is the split's (docs/mechanics/moving.md, section 7.2).
		if (!CGarrisonsBySea.KeepsItsMark(state, unit))
		{
			unit.IsGarrison = false;
		}
	}

	/// <summary>
	/// Sails the fleet where it should, the units in <paramref name="boarding"/> counted as aboard it already; whether it was
	/// ordered.
	/// </summary>
	public static bool Run(CGameState state, CCountry country, CAgent agent, CUnit fleet,
		System.Collections.Generic.ICollection<CUnit>? boarding = null)
	{
		int aboard = fleet.Passengers.Count + (boarding?.Count ?? 0);
		if (aboard == 0 || agent.Unit is not { } headquarters || headquarters.Plan.Embark <= 0
			|| headquarters.Plan.Debark <= 0)
		{
			return false;
		}
		int embark = headquarters.Plan.Embark;
		int debark = headquarters.Plan.Debark;
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		CSupplyArea? embarkArea = network.AreaOf(embark);
		// The room: this fleet's carrying less what it carries, and the agent's other transports' (ours: their room too).
		long own = CTransport.Capacity(fleet) - CTransport.Load(fleet);
		foreach (CUnit unit in boarding ?? (System.Collections.Generic.ICollection<CUnit>)System.Array.Empty<CUnit>())
		{
			own -= CTransport.Weight(unit);
		}
		long room = own;
		foreach (CUnit other in agent.TransportFleets)
		{
			if (!ReferenceEquals(other, fleet) && !other.IsRemoved)
			{
				room += CTransport.Capacity(other) - CTransport.Load(other);
			}
		}
		bool waiting = false;
		bool fits = false;
		bool headquartersWaiting = false;
		float least = float.MaxValue;
		foreach (CUnit unit in agent.Land)
		{
			if (unit.IsRemoved || unit.SealiftTarget != debark || unit.Transport is not null || boarding?.Contains(unit) == true
				|| !ReferenceEquals(network.AreaOf(CAgentUnits.DestinationOrPlace(unit)), embarkArea))
			{
				continue;
			}
			waiting = true;
			// One still to come with units under it keeps the transport from being sent on past debark (below).
			if (unit.Children.Count > 0)
			{
				headquartersWaiting = true;
			}
			long weight = CTransport.Weight(unit);
			if (weight > room)
			{
				continue;
			}
			fits = true;
			if (weight <= own)
			{
				least = System.Math.Min(least, Hours(state, unit, embark));
			}
		}
		bool mayStand = CMovementRules.MayStandIn(state, country, fleet, state.Province(debark));
		bool sail = !waiting || (fits ? mayStand && least > FarHours : mayStand);
		// The AI debugger's journal (docs/aidebug.md, section 5): the decision with what it weighed.
		Journal.CAiJournal? journal = Journal.CAiJournal.Of(state, country);
		void Note(Journal.EJournalSail outcome, int to = 0, List<int>? escorts = null)
		{
			journal?.Write(new Journal.CJournalSail(state.TotalHours, headquarters.Id, fleet.Id, aboard, debark, waiting, fits, least,
				mayStand, outcome, to, escorts ?? new List<int>()));
		}
		if (!sail)
		{
			Note(Journal.EJournalSail.Waiting);
			return false;
		}
		int target = debark;
		EUnitOrder order;
		if (mayStand)
		{
			// A port it may put in at: a transport there - or, debark's area touching hostile land and already holding more of
			// the agent's units than its provinces stack, with no headquarters still to come, an invasion of the nearest
			// coastal province of an enemy's area beside it, which the agent takes among its invasion targets.
			order = EUnitOrder.Transport;
			if (network.AreaOf(debark) is { } area && CAreaHostility.TouchesHostileArea(state, area) && !headquartersWaiting
				&& UnitsIn(state, country, agent, network, area) > area.Provinces.Count * CPositionCap.Stack(state)
				&& CInvasionNeighbours.Nearest(state, country, state.Province(debark)) is { } beside)
			{
				agent.InvasionTargets.Add(beside);
				target = beside;
				order = EUnitOrder.Invasion;
			}
		}
		else
		{
			// An enemy's coast: nothing at the plan's naval stance 0, and nothing while escorts are being gathered.
			if (headquarters.Plan.NavalStance == 0)
			{
				Note(Journal.EJournalSail.NavalStance);
				return false;
			}
			List<int>? escorts = journal is null ? null : new List<int>();
			if (GatherEscorts(state, country, agent, fleet, escorts))
			{
				Note(Journal.EJournalSail.GatheringEscorts, 0, escorts);
				return false;
			}
			order = EUnitOrder.Invasion;
			// The original adds debark to the invasion targets only where it is among them already, as a second entry
			// (CAIUnit_SailTransportOrWait); where it is not, nothing (enhanced.md).
			if (agent.InvasionTargets.Contains(debark))
			{
				agent.InvasionTargets.Add(debark);
			}
		}
		if (state.AiTrace is { } trace && trace.Country == country.Tag)
		{
			trace.Write($"    sail {fleet.Name}#{fleet.Id} from {fleet.Location} to {target} ({order}), {aboard} aboard");
		}
		Note(order == EUnitOrder.Transport ? Journal.EJournalSail.Transport
			: target == debark ? Journal.EJournalSail.InvasionDebark : Journal.EJournalSail.InvasionBeside, target);
		state.Outbox.Add(new CSetUnitOrderCommand(country.Tag, fleet.Id, order, target, ai: true));
		return true;
	}

	/// <summary>
	/// Escorts for a transport bound for an enemy's coast: where the enemy's fleets near the theatre's ports are stronger than
	/// twice it, those already joining it are counted, and then, while they are still weaker than the enemy, the nearest fit
	/// warship of the agent's - its order none, a plain move, a convoy escort or a patrol; at half strength and organisation
	/// or better; no transport or submarine in it - is sent to join it, by its distance by sea over its carriers' air groups
	/// and one, and over its carriers, battlecruisers and battleships and one. Whether one was sent, which keeps the transport
	/// in port this pass. The original's sailing step, in <c>CAIUnit_SailTransportOrWait</c>.
	/// </summary>
	/// <param name="sentTo">Where the AI debugger keeps a journal: the escorts sent, filled here; null otherwise.</param>
	private static bool GatherEscorts(CGameState state, CCountry country, CAgent agent, CUnit fleet, List<int>? sentTo)
	{
		long near = agent.EnemyNavalPowerNear;
		long power = CUnitPower.Of(fleet);
		if (near <= 0 || near <= power * 2)
		{
			return false;
		}
		foreach (CUnit other in agent.Fleets)
		{
			if (other.Order == EUnitOrder.JoinFleet && ReferenceEquals(CJoinOrders.SeenPartner(other), fleet))
			{
				power += CUnitPower.Of(other);
			}
		}
		if (power >= near)
		{
			return false;
		}
		var sent = new List<CUnit>();
		while (true)
		{
			CUnit? best = null;
			float least = Far;
			foreach (CUnit other in agent.Fleets)
			{
				if (ReferenceEquals(other, fleet) || other.IsRemoved || sent.Contains(other)
					|| (other.Order is not (EUnitOrder.None or EUnitOrder.Move or EUnitOrder.ConvoyEscort or EUnitOrder.Patrol)))
				{
					continue;
				}
				CUnitShares.OfSingle(state, other, out float strength, out float organisation);
				if (strength < Fit || organisation < Fit || Count(other, TransportShip) > 0 || Count(other, Submarine) > 0)
				{
					continue;
				}
				// The original's NavalDistanceTo in thousandths, over 1000: the table's own figure.
				float distance = state.NavalDistances.Between(state.Province(other.Location), state.Province(fleet.Location));
				int carried = 0;
				foreach (CSubUnit ship in other.SubUnits)
				{
					if (ship.Stats[CShipCensus.CarrierSize].Raw > 0)
					{
						carried += ship.Carried.Count;
					}
				}
				if (carried > 0)
				{
					distance /= carried + 1;
				}
				distance = (float)(distance / ((double)(Count(other, Carrier) + Count(other, Battlecruiser) + Count(other, Battleship)) + 1.0));
				if (distance < least)
				{
					least = distance;
					best = other;
				}
			}
			if (best is null)
			{
				return sent.Count > 0;
			}
			state.Outbox.Add(new CJoinUnitCommand(country.Tag, best.Id, fleet.Id));
			best.AiBound = fleet.Location;
			power += CUnitPower.Of(best);
			sent.Add(best);
			sentTo?.Add(best.Id);
			if (near <= power)
			{
				return true;
			}
		}
	}

	private const float Far = 1_000_000f;

	/// <summary>Half strength and half organisation: what an escort sent must have at least.</summary>
	private const float Fit = 0.5f;

	private const ENamedType TransportShip = ENamedType.TransportShip;
	private const ENamedType Submarine = ENamedType.Submarine;
	private const ENamedType Carrier = ENamedType.Carrier;
	private const ENamedType Battlecruiser = ENamedType.Battlecruiser;
	private const ENamedType Battleship = ENamedType.Battleship;

	/// <summary>How many of a unit's brigades are of a named type.</summary>
	private static int Count(CUnit unit, ENamedType named)
	{
		int count = 0;
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			if (brigade.Type.Named == named)
			{
				count++;
			}
		}
		return count;
	}

	/// <summary>
	/// The original's <c>CountDivisionsInArea</c> over land units of every level: the agent's land units - and, for a
	/// country the AI does not run, its land units with no agent over them - whose destination or place is in the area, or
	/// in another country's area of its group the country may operate in.
	/// </summary>
	private static int UnitsIn(CGameState state, CCountry country, CAgent agent, CSupplyNetwork network, CSupplyArea area)
	{
		var units = new List<CUnit>(agent.Land);
		if (!country.UnitAi.RunsUnits)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				if (CTheatres.IsLand(unit) && !unit.IsRemoved && CAgentUnits.NearestAgent(unit) is null && !units.Contains(unit))
				{
					units.Add(unit);
				}
			}
		}
		int count = 0;
		foreach (CUnit unit in units)
		{
			if (unit.IsRemoved || CAgentUnits.DestinationOrPlace(unit) is not (> 0 and var anchor) || network.AreaOf(anchor) is not { } theirs)
			{
				continue;
			}
			if (ReferenceEquals(theirs, area)
				|| (theirs.RegionGroup is { } group && ReferenceEquals(group, area.RegionGroup) && theirs.Controller != country.Tag
					&& state.Country(theirs.Controller) is { } holder && CSupplyRelations.CanOperateIn(state, country, holder)))
			{
				count++;
			}
		}
		return count;
	}

	/// <summary>
	/// The hours a unit needs to reach embark: the map's distance over its own top speed - and, where it is redeploying, that
	/// speed and the strategic redeployment's base speed scaled by the working share of the road where it stands, the
	/// province's infrastructure by its local and global terms held between a hundredth and whole (read on the listing
	/// 2026-11-28, CAIUnit_SailTransportOrWait). In single precision as the original's.
	/// </summary>
	private static float Hours(CGameState state, CUnit unit, int embark)
	{
		float distance = CMapDistance.Between(state.Province(unit.Location), state.Province(embark), state.MapWidth);
		float speed = (float)(CMovementSpeed.SlowestBrigade(unit).Raw / 1000.0);
		if (unit.Order == EUnitOrder.StrategicRedeployment)
		{
			float redeploy = (float)(state.Defines[Economy.CManpower.MilitarySection, CMovementSpeed.StratRedeployBaseSpeed].Raw / 1000.0);
			CModifier here = state.Province(unit.Location).Modifier;
			long road = (here[Infrastructure].Raw * (CFixedPoint.Scale + here[LocalInfrastructure].Raw + here[GlobalInfrastructure].Raw))
				/ CFixedPoint.Scale;
			road = System.Math.Clamp(road, LeastRoad, CFixedPoint.Scale);
			speed = (float)(road / 1000.0) * redeploy + speed;
		}
		return speed > 0 ? distance / speed : float.MaxValue;
	}

	private const string Infrastructure = "infrastructure";
	private const string LocalInfrastructure = "local_infrastructure";
	private const string GlobalInfrastructure = "global_infrastructure";

	/// <summary>The road is never counted as less than a hundredth: the original's floor of 10.5, cut.</summary>
	private const long LeastRoad = 10;
}
