using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The forces a plan of the played country's wants, for the theatres it has handed to the AI: the land brigades its need
/// and the invasions short call for, split by the ground into mountain troops, armour and mechanised, garrisons and
/// infantry; paratroops, marines and the transport planes to carry them; strategic and tactical bombers, interceptors and
/// multi-role fighters; submarines, transport ships and a surface fleet answering the enemy's fleets sighted, with the
/// escorts its convoys call for - and the plan's two powers. The original's <c>CAIUnit_ComputePlanForcesAndPower</c>, the arm the full pass takes for a
/// country a person plays (reversing/findings/FINDINGS-forceneeds.md, section 3). See <c>docs/mechanics/agents.md</c>,
/// section 9.1.
/// </summary>
public static class CPlayedForceWants
{
	private const double Whole = 1000.0;

	public static void Update(CGameState state, CCountry country, CAgent agent)
	{
		if (agent.Unit is not { } unit || CAgents.TheatreOf(state, country, agent) is not { } theatre)
		{
			return;
		}
		// The census: the operations area's and the front provinces' ground, else the theatre's fronts'.
		int mountains = 0;
		int plains = 0;
		int total = agent.Area.Count + agent.FrontProvinces.Count;
		foreach (int id in agent.Area)
		{
			Classify(state, id, ref mountains, ref plains);
		}
		foreach (int id in agent.FrontProvinces)
		{
			Classify(state, id, ref mountains, ref plains);
		}
		if (total < 1)
		{
			foreach (CFront front in theatre.Fronts)
			{
				total += front.Provinces.Count;
				foreach (int id in front.Provinces)
				{
					Classify(state, id, ref mountains, ref plains);
				}
			}
			if (total < 1)
			{
				return;
			}
		}
		var want = new int[state.SubUnitTypes.Count + 1];
		Ai.CAiStrategy strategy = country.Strategy;
		double naval = strategy.NavalShare.Raw / Whole;
		double shortage = naval < 0.2 ? 1.0 + (0.2 - naval) * 2.5 : 1.0;
		long need = CPlanPowers.Need(state, country, agent, out long theirPower);
		int demand = agent.InvasionBrigadeNeed + Even(need * shortage * 3.0);
		long ourPower = 0;
		int brigades = 0;
		foreach (CUnit army in agent.Land)
		{
			ourPower += CUnitPower.Of(army);
			brigades += army.SubUnits.Count;
		}

		// The land brigades.
		int mountain = Even(demand * ((double)mountains / total) * 0.5);
		int armour = Even(demand * ((double)plains / total) * (strategy.ArmorBias.Raw / Whole));
		int garrison = Math.Min(Even(theatre.Areas.Count * shortage * 3.0), demand);
		if (CDailyLedger.Income(country, EGoods.Fuel) - CDailyLedger.Expense(country, EGoods.Fuel) < 0 && state.IsAtWar(country.Tag))
		{
			armour /= 2;
		}
		int rest = Math.Max(demand - mountain - garrison - armour - armour, 0);
		ENamedType capital = First(state, country, Battleship, HeavyCruiser, LightCruiser);
		ENamedType cruiser = First(state, country, HeavyCruiser, LightCruiser);
		ENamedType mechanised = First(state, country, Mechanized, Motorized, Infantry);
		ENamedType tanks = Available(state, country, Armor) ? Armor : Available(state, country, LightArmor) ? LightArmor : mechanised;
		Add(state, want, First(state, country, Bergsjaeger, Infantry), mountain);
		Add(state, want, tanks, armour);
		Add(state, want, mechanised, armour);
		Add(state, want, First(state, country, Garrison, Infantry), garrison);
		Add(state, want, Infantry, rest);

		// Paratroops and marines, for the theatre of the acting capital of a country of 50 IC or more.
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		bool capitalTheatre = CTheatreProvinces.Of(state, country.ActingCapital) is { } home && home.Id == theatre.Id;
		if (country.BaseIc >= 50 && capitalTheatre)
		{
			bool para = Available(state, country, Paratrooper) && Available(state, country, TransportPlane);
			bool marines = Available(state, country, Marine);
			int w = 0;
			CSupplyArea? capitalArea = network.AreaOf(country.ActingCapital);
			foreach (CObjective objective in unit.Plan.Objectives)
			{
				if (!IsEnemyObjective(state, country, objective, out CProvince? province) || network.AreaOf(province!.Id) is not { } area
					|| (capitalArea is not null && area.Neighbours.Contains(capitalArea)))
				{
					continue;
				}
				w++;
				if (area.Provinces.Count > 5)
				{
					w++;
				}
				if (area.Provinces.Count > 10)
				{
					w++;
				}
			}
			w = Math.Max(w, country.BaseIc / 40);
			if (para)
			{
				Add(state, want, Paratrooper, w - w / 2);
			}
			if (marines)
			{
				Set(state, want, Marine, w / 2 >= theatre.Areas.Count - 1 ? w / 2 : theatre.Areas.Count);
			}
		}

		// Transport planes for the airborne it has and wants.
		int planes = 0;
		if (Available(state, country, TransportPlane))
		{
			long tonnage = 0;
			foreach (CUnit army in agent.Land)
			{
				if (!army.SubUnits.Exists(brigade => brigade.Type.Named == Paratrooper))
				{
					continue;
				}
				foreach (CSubUnit brigade in army.SubUnits)
				{
					tonnage += brigade.Stats[CSubUnitType.TransportWeight].Raw / 1000;
				}
			}
			long wanted = TypeFigure(state, Paratrooper, CSubUnitType.TransportWeight) * Get(state, want, Paratrooper);
			tonnage = Math.Max(tonnage, wanted);
			long capacity = TypeFigure(state, TransportPlane, CTransport.TransportCapability);
			if (tonnage > 0 && capacity > 0)
			{
				planes = (int)((tonnage + capacity - 1) / capacity);
				Add(state, want, TransportPlane, planes);
			}
		}

		// Strategic bombers: a three-hundredth of the target provinces' industry and oil, halved with an area of its own.
		double industry = 0;
		foreach (int id in agent.StrategicTargets)
		{
			CProvince target = state.Province(id);
			industry += target.Modifier[CIndustrialCapacity.ProvinceLocalIc].Raw / Whole + target.CurrentProducing[EGoods.CrudeOil].Raw / Whole;
		}
		industry /= 300.0;
		if (agent.Area.Count > 0)
		{
			industry *= 0.5;
		}
		if (industry > 0 && Available(state, country, StrategicBomber))
		{
			Add(state, want, StrategicBomber, Even(industry));
		}

		// Tactical bombers, or CAS, by the brigades it has and wants.
		ENamedType tactical = Available(state, country, TacticalBomber) ? TacticalBomber : Cas;
		int perForty = (demand + brigades) / 40;
		int tacticalWant = 0;
		if (Available(state, country, tactical))
		{
			Add(state, want, tactical, perForty);
			tacticalWant = perForty;
		}

		// Submarines and transport ships.
		ENamedType submarine = Available(state, country, NuclearSubmarine) ? NuclearSubmarine : Submarine;
		if (Available(state, country, submarine))
		{
			Add(state, want, submarine, agent.SubmarineWant);
		}
		long enemies = 0;
		var visited = new List<CSupplyArea>();
		foreach (CObjective objective in unit.Plan.Objectives)
		{
			if (!IsEnemyObjective(state, country, objective, out CProvince? province) || network.AreaOf(province!.Id) is not { } area
				|| visited.Contains(area))
			{
				continue;
			}
			visited.Add(area);
			if (objective.Invasion)
			{
				enemies += 1;
			}
			else if (!agent.FrontProvinces.Exists(id => ReferenceEquals(network.AreaOf(id), area)))
			{
				enemies += CAreaEnemies.Count(state, country, area);
			}
		}
		long lift = Math.Max(4 * enemies * TypeFigure(state, Infantry, CSubUnitType.TransportWeight), agent.SealiftWeight);
		long shipCapacity = TypeFigure(state, TransportShip, CTransport.TransportCapability);
		long ships = shipCapacity > 0 ? (lift + shipCapacity - 1) / shipCapacity : 0;
		int portAreas = theatre.Areas.FindAll(area => area.Ports.Count > 0).Count;
		Add(state, want, TransportShip, agent.InvasionTransportNeed + (int)Math.Max(ships, portAreas - 1));

		// The surface fleet answering the fleets sighted: the enemy's added, its side's taken off.
		double score = 0;
		bool destroyers = Available(state, country, Destroyer);
		foreach (CUnit fleet in agent.EnemyFleets)
		{
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				score += Sighted(state, want, ship, cruiser, capital, submarine, destroyers, +1);
			}
		}
		agent.EnemySightings.Clear();
		foreach (CUnit fleet in agent.EnemyFleets)
		{
			agent.EnemySightings.Add(fleet.Location);
		}
		foreach (CUnit fleet in agent.FriendlyFleets)
		{
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				score += Sighted(state, want, ship, cruiser, capital, submarine, destroyers, -1);
			}
		}
		Set(state, want, Destroyer, Get(state, want, Destroyer) / 2);
		int floor = Get(state, want, TransportShip) / 3 + Get(state, want, capital);
		if (Get(state, want, Destroyer) < floor)
		{
			Set(state, want, Destroyer, floor);
		}
		if (Available(state, country, NavalBomber))
		{
			Set(state, want, NavalBomber, Even(score));
		}

		// The escorts its convoys call for, as floors, in the capital's theatre.
		if (capitalTheatre)
		{
			int transports = 0;
			foreach (CConvoy convoy in country.Convoys)
			{
				transports += CConvoyRules.DesiredTransports(state, convoy);
			}
			AtLeast(state, want, Destroyer, transports / 20);
			AtLeast(state, want, LightCruiser, transports / 35);
			AtLeast(state, want, cruiser, transports / 50);
			AtLeast(state, want, capital, transports / 100);
			AtLeast(state, want, Carrier, transports / 200);
		}

		// Multi-role fighters and interceptors.
		if (Available(state, country, MultiRole))
		{
			Add(state, want, MultiRole, Even(0.5 * tacticalWant + 0.5 * score + 0.5 * planes));
		}
		if (Available(state, country, Interceptor))
		{
			Add(state, want, Interceptor, perForty);
		}

		if (!Same(unit.Plan.Min, want))
		{
			state.Outbox.Add(new CSetPlanForcesCommand(country.Tag, unit.Id, want));
		}
		// The powers always: its land units' own, no fort counted, and the enemy's the need faced.
		state.Outbox.Add(new CSetPlanCommand(country.Tag, unit.Id, CSetPlanCommand.Unchanged, CSetPlanCommand.UnchangedAirOrNaval,
			CSetPlanCommand.UnchangedAirOrNaval, ourPower, theirPower));
	}

	/// <summary>A province counted by its terrain's name: <c>mountain</c>, else <c>plains</c> (FINDINGS-forceneeds.md, section 2).</summary>
	private static void Classify(CGameState state, int id, ref int mountains, ref int plains)
	{
		string? name = state.Province(id).Terrain?.Name;
		if (name == "mountain")
		{
			mountains++;
		}
		else if (name == "plains")
		{
			plains++;
		}
	}

	/// <summary>An objective held by a country at war with this one, the rebels, or one in a war nobody declared covering it.</summary>
	private static bool IsEnemyObjective(CGameState state, CCountry country, CObjective objective, out CProvince? province)
	{
		province = null;
		if (objective.Province <= 0 || objective.Province >= state.Provinces.Count)
		{
			return false;
		}
		province = state.Province(objective.Province);
		return province.Controller is { } holder && holder != country.Tag
			&& CMovementRules.IsEnemyIn(state, country.Tag, holder, province.Id);
	}

	/// <summary>
	/// One sighted ship: a heavy cruiser wants a cruiser and weighs 0.07, a capital ship a capital ship and 0.15; any other
	/// but a transport wants a destroyer, and any but a submarine of the kind built weighs 0.02 - counted up for the enemy's,
	/// down for its side's.
	/// </summary>
	private static double Sighted(CGameState state, int[] want, CSubUnit ship, ENamedType cruiser, ENamedType capital,
		ENamedType submarine, bool destroyers, int sign)
	{
		if (ship.Type.Named == HeavyCruiser)
		{
			Add(state, want, cruiser, sign);
			return sign * 0.07;
		}
		if (CShipCensus.IsCapital(ship))
		{
			Add(state, want, capital, sign);
			return sign * 0.15;
		}
		if (ship.Type.Named != TransportShip && destroyers)
		{
			Add(state, want, Destroyer, sign);
		}
		return ship.Type.Named == submarine ? 0 : sign * 0.02;
	}

	private static int Even(double value) => (int)Math.Round(value, MidpointRounding.ToEven);

	private static bool Available(CGameState state, CCountry country, ENamedType named)
	{
		return CNamedTypes.Find(state, named) is { } type && CUnitAvailability.MayUse(state, country, type);
	}

	/// <summary>The first of the types the country may use, else the last named.</summary>
	private static ENamedType First(CGameState state, CCountry country, params ENamedType[] types)
	{
		foreach (ENamedType named in types)
		{
			if (Available(state, country, named))
			{
				return named;
			}
		}
		return types[^1];
	}

	/// <summary>A type's figure from its file, whole.</summary>
	private static long TypeFigure(CGameState state, ENamedType named, string stat)
	{
		return CNamedTypes.Find(state, named) is { } type ? type.Stats[stat].Raw / 1000 : 0;
	}

	private static int Get(CGameState state, int[] want, ENamedType named)
	{
		int index = CAircraftWants.IndexOf(state, named);
		return index > 0 ? want[index] : 0;
	}

	private static void Add(CGameState state, int[] want, ENamedType named, int count)
	{
		int index = CAircraftWants.IndexOf(state, named);
		if (index > 0)
		{
			want[index] += count;
		}
	}

	private static void Set(CGameState state, int[] want, ENamedType named, int count)
	{
		int index = CAircraftWants.IndexOf(state, named);
		if (index > 0)
		{
			want[index] = count;
		}
	}

	private static void AtLeast(CGameState state, int[] want, ENamedType named, int count)
	{
		if (Get(state, want, named) < count)
		{
			Set(state, want, named, count);
		}
	}

	private static bool Same(List<int> had, int[] now)
	{
		if (had.Count != now.Length)
		{
			return false;
		}
		for (int index = 0; index < now.Length; index++)
		{
			if (had[index] != now[index])
			{
				return false;
			}
		}
		return true;
	}

	private const ENamedType Infantry = ENamedType.InfantryBrigade;
	private const ENamedType Bergsjaeger = ENamedType.BergsjaegerBrigade;
	private const ENamedType Garrison = ENamedType.GarrisonBrigade;
	private const ENamedType Armor = ENamedType.ArmorBrigade;
	private const ENamedType LightArmor = ENamedType.LightArmorBrigade;
	private const ENamedType Mechanized = ENamedType.MechanizedBrigade;
	private const ENamedType Motorized = ENamedType.MotorizedBrigade;
	private const ENamedType Paratrooper = ENamedType.ParatrooperBrigade;
	private const ENamedType Marine = ENamedType.MarineBrigade;
	private const ENamedType TransportPlane = ENamedType.TransportPlane;
	private const ENamedType StrategicBomber = ENamedType.StrategicBomber;
	private const ENamedType TacticalBomber = ENamedType.TacticalBomber;
	private const ENamedType Cas = ENamedType.Cas;
	private const ENamedType Interceptor = ENamedType.Interceptor;
	private const ENamedType MultiRole = ENamedType.MultiRole;
	private const ENamedType NavalBomber = ENamedType.NavalBomber;
	private const ENamedType Submarine = ENamedType.Submarine;
	private const ENamedType NuclearSubmarine = ENamedType.NuclearSubmarine;
	private const ENamedType TransportShip = ENamedType.TransportShip;
	private const ENamedType Destroyer = ENamedType.Destroyer;
	private const ENamedType LightCruiser = ENamedType.LightCruiser;
	private const ENamedType HeavyCruiser = ENamedType.HeavyCruiser;
	private const ENamedType Battleship = ENamedType.Battleship;
	private const ENamedType Carrier = ENamedType.Carrier;
}
