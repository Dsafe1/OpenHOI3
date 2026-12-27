using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Missions;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The first and third stages of an invasion's hour, against <c>docs/mechanics/moving.md</c>, section 16, on three
/// pieces of land and the seas between them:
///
///     1 Kiel ==port== 10 Bight ---- 11 Sound ==port== 3 Insel --- 4 Hinterland ==port== 12 Gulf
///       |                  \________________________________________________________/  |
///     2 Berlin                                                              13 Reef ==port== 5 Hel --- 6 Strand
///
/// Germany holds Kiel and Berlin, and the island of Insel and Hinterland; Poland holds Hel and Strand, another island.
/// Kiel, Insel and Hel have a naval base, and Hinterland one where a test asks. The two are at war.
/// </summary>
public class InvasionTickTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private const int Kiel = 1;
	private const int Berlin = 2;
	private const int Insel = 3;
	private const int Hinterland = 4;
	private const int Hel = 5;
	private const int Strand = 6;
	private const int Bight = 10;
	private const int Sound = 11;
	private const int Gulf = 12;
	private const int Reef = 13;

	private static readonly CBuilding NavalBase = new(0, "naval_base", 10, CBombingOrders.NavalBaseLevel, CFixedPoint.One);

	private static readonly CSubUnitType Infantry = Type("infantry_brigade", EUnitBranch.Land, (CSubUnitType.TransportWeight, "5"));
	private static readonly CSubUnitType Transport = Type("transport_ship", EUnitBranch.Naval, (CTransport.TransportCapability, "10"));

	private static CSubUnitType Type(string key, EUnitBranch branch, params (string Name, string Value)[] stats)
	{
		var type = new CSubUnitType(key, branch);
		type.Stats.Values.Set(CMovementSpeed.MaximumSpeed, CFixedPoint.FromInt(branch == EUnitBranch.Land ? 4 : 20));
		type.Stats.Values.Set(CUnitOrders.Range, CFixedPoint.FromInt(1000));
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(branch == EUnitBranch.Land ? 3 : 100));
		type.Stats.Values.Set(CSubUnitType.DefaultOrganisation, CFixedPoint.FromInt(30));
		foreach ((string name, string value) in stats)
		{
			type.Stats.Values.Set(name, CFixedPoint.Parse(value));
		}
		return type;
	}

	private static CProvinceEdge Edge(int to) => new(to, EProvinceEdgeKind.Plain, 0, CFixedPoint.FromInt(10));

	private static CProvince Land(int id, string name, CCountryTag owner, int x, int y, int portSea, params int[] beside)
	{
		var province = new CProvince(id, name, isSea: false)
		{
			Owner = owner, Controller = owner, CentreX = x, CentreY = y, SeaIndex = -1, PortSea = portSea,
			Edges = beside.Select(Edge).ToArray(),
		};
		if (portSea > 0)
		{
			province.SetBuildingLevel(NavalBase, CFixedPoint.FromInt(2));
		}
		return province;
	}

	private static CProvince Sea(int id, string name, int index, int x, int y, params int[] beside)
	{
		return new CProvince(id, name, isSea: true) { CentreX = x, CentreY = y, SeaIndex = index, Edges = beside.Select(Edge).ToArray() };
	}

	/// <param name="secondPort">Hinterland a port too, on the Gulf - further from Kiel by sea than Insel's.</param>
	private static CGameState State(out CCountry germany, out CCountry poland, bool secondPort = false, bool atWar = true,
		params CSubUnitType[] types)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = Berlin };
		poland = new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = Strand };
		var defines = new CDefines();
		void Military(string name, string value) => defines.Set(CManpower.MilitarySection, name, CFixedPoint.Parse(value));
		Military(CMovementSpeed.AirSpeedModifier, "0.5");
		Military(CMovementSpeed.NavalSpeedModifier, "0.5");
		Military(CMovementSpeed.LandSpeedModifier, "1");
		var wars = new List<CWar>();
		if (atWar)
		{
			var war = new CWar("war");
			war.Attackers.Add(Ger);
			war.Defenders.Add(Pol);
			wars.Add(war);
		}
		var empty = new CProvince(0, "", isSea: false);
		var provinces = new CProvince[14];
		for (int id = 0; id < provinces.Length; id++)
		{
			provinces[id] = id == 0 ? empty : new CProvince(id, "", isSea: false) { SeaIndex = -1 };
		}
		provinces[Kiel] = Land(Kiel, "Kiel", Ger, 10, 10, Bight, Bight, Berlin);
		provinces[Berlin] = Land(Berlin, "Berlin", Ger, 10, 30, 0, Kiel);
		provinces[Insel] = Land(Insel, "Insel", Ger, 60, 10, Sound, Sound, Hinterland);
		provinces[Hinterland] = Land(Hinterland, "Hinterland", Ger, 80, 10, secondPort ? Gulf : 0, secondPort ? new[] { Insel, Gulf } : new[] { Insel });
		provinces[Hel] = Land(Hel, "Hel", Pol, 80, 50, Reef, Reef, Strand);
		provinces[Strand] = Land(Strand, "Strand", Pol, 95, 50, 0, Hel);
		provinces[Bight] = Sea(Bight, "Bight", 0, 25, 10, Kiel, Sound, Reef);
		provinces[Sound] = Sea(Sound, "Sound", 1, 45, 10, Bight, Insel, Gulf);
		provinces[Gulf] = Sea(Gulf, "Gulf", 2, 95, 10, secondPort ? new[] { Sound, Hinterland, Reef } : new[] { Sound, Reef });
		provinces[Reef] = Sea(Reef, "Reef", 3, 60, 50, Bight, Gulf, Hel);
		var state = new CGameState(new CDate(1936, 6, 1), provinces, new[] { germany, poland },
			buildings: CTestRoads.With(NavalBase), defines: defines, wars: wars)
		{
			MapWidth = 1000,
			MapHeight = 1000,
			SubUnitTypes = types.ToDictionary(type => type.Key, type => type, System.StringComparer.OrdinalIgnoreCase),
		};
		return state.Paved();
	}

	private static CUnit Unit(CGameState state, CCountry country, EUnitKind kind, int province, CSubUnitType type, int based = 0)
	{
		var unit = new CUnit(kind, country.Tag) { Id = ++state.LastUnitId, Location = province, Base = based, Name = type.Key };
		var sub = new CSubUnit(type)
		{
			Id = ++state.LastUnitId, Unit = unit, Strength = type.Stats.Values[CSubUnitType.MaxStrength],
			Organisation = CFixedPoint.FromInt(30), Name = type.Key,
		};
		sub.Stats.CopyFrom(type.Stats);
		unit.SubUnits.Add(sub);
		country.Units.Add(unit);
		state.ForgetPositions();
		return unit;
	}

	private static CUnit Division(CGameState state, CCountry country, int province) =>
		Unit(state, country, EUnitKind.Division, province, Infantry);

	private static CUnit Fleet(CGameState state, CCountry country, int province) =>
		Unit(state, country, EUnitKind.Navy, province, Transport, based: Kiel);

	/// <summary>An invasion of Hel sailing from Kiel, the fleets to meet at Kiel.</summary>
	private static CInvasion Invasion(params CUnit[] units)
	{
		var invasion = new CInvasion(Ger, Hel) { EmbarkationPort = Kiel, Rendezvous = Kiel };
		foreach (CUnit unit in units)
		{
			invasion.Add(unit);
		}
		return invasion;
	}

	/// <summary>The orders posted, each as its command says itself.</summary>
	private static List<string> Posted(CGameState state) => state.Outbox.Select(command => command.ToString()!).ToList();

	/// <summary>Whether the AI sent a unit to a province: by a move, or by the strategic redeployment a long way becomes.</summary>
	private static bool SentTo(CGameState state, CUnit unit, int province)
	{
		return Posted(state).Any(order => order == $"move unit {unit.Id} to {province}"
			|| order == $"order StrategicRedeployment to unit {unit.Id} at {province}");
	}

	[Fact]
	public void AnEnemysDepotWithShipsIsHandedToAnAgentWithAPortInReachAndIsNoFleet()
	{
		CGameState state = State(out CCountry germany, out CCountry poland);
		var theatre = new OpenHOI3.Sim.Theatres.CTheatre(1, Ger);
		theatre.Ports.Add(Kiel);
		state.Theatres[1] = theatre;
		var agent = new CAgent(Ger, 1);
		germany.UnitAi.Agents.Add(agent);
		state.UnitDepots[Hel] = Pol;
		CSeaTargets.Assign(state, germany);
		Assert.Empty(agent.EnemyDepots);

		CUnit ship = Unit(state, poland, EUnitKind.Navy, Hel, Transport);
		poland.Units.Remove(ship);
		poland.StoredUnits.Add(ship);
		state.ForgetPositions();
		CSeaTargets.Assign(state, germany);
		Assert.Equal(new[] { Hel }, agent.EnemyDepots);
		Assert.Empty(agent.EnemyFleets);

		state.Wars.Clear();
		CSeaTargets.Assign(state, germany);
		Assert.Empty(agent.EnemyDepots);
	}

	// --- stage 1: the troops ---

	[Fact]
	public void TroopsWithAWayByLandMarchToTheEmbarkationPortAndThoseWithNoneToAPortOfTheirOwnArea()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit island = Division(state, germany, Hinterland);
		CUnit mainland = Division(state, germany, Berlin);
		CInvasion invasion = Invasion(island, mainland);

		CInvasionTick.March(state, germany, invasion);

		// No way by land from the island to Kiel: to Insel, its own area's port, which is where the fleets now meet.
		Assert.True(SentTo(state, island, Insel));
		Assert.Equal(Insel, island.Staging);
		Assert.Equal(Insel, invasion.Rendezvous);
		Assert.Equal(Kiel, invasion.EmbarkationPort);
		// From Berlin there is one: to the port itself.
		Assert.True(SentTo(state, mainland, Kiel));
		Assert.Equal(Kiel, mainland.Staging);
		Assert.Equal(2, state.Outbox.Count);
	}

	[Fact]
	public void OfAnAreasPortsTheNearestToTheEmbarkationPortBySeaIsTaken()
	{
		CGameState state = State(out CCountry germany, out _, secondPort: true);
		// Standing in Hinterland, itself a port now - and further from Kiel by sea than Insel's.
		CUnit island = Division(state, germany, Hinterland);
		CInvasion invasion = Invasion(island);
		Assert.True(CSeaTargets.Sea(state, Insel, Kiel) < CSeaTargets.Sea(state, Hinterland, Kiel));

		CInvasionTick.March(state, germany, invasion);

		Assert.True(SentTo(state, island, Insel));
		Assert.Equal(Insel, island.Staging);
		Assert.Equal(Insel, invasion.Rendezvous);
	}

	[Fact]
	public void AUnitAtThePortIsStagedThereAndOneAtItsStagingMovesTheMeetingPlaceBackToIt()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit atPort = Division(state, germany, Kiel);
		CUnit staged = Division(state, germany, Insel);
		staged.Staging = Insel;
		CInvasion invasion = Invasion(atPort, staged);

		CInvasionTick.March(state, germany, invasion);

		// Nobody is sent anywhere: the one stands at the port, the other at its staging.
		Assert.Empty(state.Outbox);
		Assert.Equal(Kiel, atPort.Staging);
		// Everyone settled and the fleets still to meet at the port: they meet where the staged unit is.
		Assert.Equal(Insel, invasion.Rendezvous);

		// With a unit still to be sent, the meeting place is not moved by that rule - only by the sending.
		invasion.Rendezvous = Kiel;
		CUnit late = Division(state, germany, Berlin);
		invasion.Add(late);
		CInvasionTick.March(state, germany, invasion);
		Assert.True(SentTo(state, late, Kiel));
		Assert.Equal(Kiel, invasion.Rendezvous);
	}

	[Fact]
	public void AUnitThatCanWalkToTheObjectiveIsLetGo()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit ashore = Division(state, germany, Strand);
		CUnit waiting = Division(state, germany, Kiel);
		CInvasion invasion = Invasion(ashore, waiting);

		CInvasionTick.March(state, germany, invasion);

		Assert.Equal(new[] { waiting }, invasion.LandForce);
		Assert.Null(ashore.Invasion);
		Assert.Same(invasion, waiting.Invasion);
	}

	// --- stage 3: the fleets ---

	[Fact]
	public void AnEmptyFleetUnderAnyOrderHasItTakenAwayAndSailsTheHourAfter()
	{
		CGameState state = State(out CCountry germany, out _);
		// Back at its base under the transport that put its troops off: empty, and still under the order.
		CUnit fleet = Fleet(state, germany, Insel);
		fleet.Order = EUnitOrder.Transport;
		fleet.OrderProvince = Kiel;
		CInvasion invasion = Invasion(fleet, Division(state, germany, Kiel));

		CInvasionTick.Sail(state, germany, invasion);

		// The order goes, and the meeting place is where the AI has it bound - so nothing sends it this hour.
		Assert.Equal(new[] { typeof(CDropOrderCommand) }, state.Outbox.Select(command => command.GetType()));
		Assert.Equal(Kiel, fleet.AiBound);

		// The hour after, the order gone and nothing bound: sent to the meeting place.
		state.Outbox[0].Execute(state);
		state.Outbox.Clear();
		fleet.AiBound = -1;
		Assert.Equal(EUnitOrder.None, fleet.Order);
		CInvasionTick.Sail(state, germany, invasion);
		Assert.Equal(new[] { $"move unit {fleet.Id} to {Kiel}" }, Posted(state));
	}

	[Fact]
	public void AnEmptyFleetIsSentToTheMeetingPlaceByAMoveThatAsksNoRange()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit fleet = Fleet(state, germany, Insel);
		// Based where it lies, with a range that reaches nowhere from there.
		fleet.Base = Insel;
		fleet.SubUnits[0].Stats.Values.Set(CUnitOrders.Range, CFixedPoint.Parse("0.001"));
		CInvasion invasion = Invasion(fleet, Division(state, germany, Kiel));

		CInvasionTick.Sail(state, germany, invasion);

		CCommand move = Assert.Single(state.Outbox);
		Assert.Equal($"move unit {fleet.Id} to {Kiel}", move.ToString());
		Assert.True(move.MayExecute(state));
		// A player's move of the same fleet there is refused for its range.
		Assert.False(new CMoveUnitCommand(Ger, fleet.Id, Kiel).MayExecute(state));
	}

	[Fact]
	public void TwoFleetsArrivedAreMergedAndNothingIsLoadedThatHour()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit first = Fleet(state, germany, Kiel);
		CUnit second = Fleet(state, germany, Kiel);
		CUnit division = Division(state, germany, Kiel);
		CInvasion invasion = Invasion(first, second, division);

		CInvasionTick.Sail(state, germany, invasion);

		CCommand join = Assert.Single(state.Outbox);
		Assert.IsType<CJoinUnitCommand>(join);
	}

	[Fact]
	public void TheLoneFleetLoadsWhoStandsAtTheMeetingPlaceAndSailsForThePortTheSameHour()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit fleet = Fleet(state, germany, Insel);
		CUnit division = Division(state, germany, Insel);
		CInvasion invasion = Invasion(fleet, division);
		invasion.Rendezvous = Insel;

		CInvasionTick.Sail(state, germany, invasion);

		// Loaded, and with nobody else coming the transport to the embarkation port right behind the load.
		Assert.Collection(state.Outbox,
			command => Assert.IsType<CLoadUnitCommand>(command),
			command => Assert.Equal($"order Transport to unit {fleet.Id} at {Kiel}", command.ToString()));
		Assert.Equal(Kiel, invasion.Rendezvous);
		Assert.Equal(Kiel, fleet.AiBound);
	}

	[Fact]
	public void TheLoneFleetWaitsForTroopsStillWalkingThereWhileTheSmallestStillFits()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit fleet = Fleet(state, germany, Insel);
		CUnit there = Division(state, germany, Insel);
		CUnit coming = Division(state, germany, Hinterland);
		CMovement.SetPath(coming, new[] { Insel }, clear: true);
		CInvasion invasion = Invasion(fleet, there, coming);
		invasion.Rendezvous = Insel;

		CInvasionTick.Sail(state, germany, invasion);

		// Ten of room, five aboard with this load and five still coming: it loads the one and waits for the other.
		CCommand load = Assert.Single(state.Outbox);
		Assert.IsType<CLoadUnitCommand>(load);
		Assert.Equal(Insel, invasion.Rendezvous);

		// A ship that holds only the one does not wait for a unit it could not take.
		state.Outbox.Clear();
		fleet.SubUnits[0].Stats.Values.Set(CTransport.TransportCapability, CFixedPoint.FromInt(5));
		CInvasionTick.Sail(state, germany, invasion);
		Assert.Collection(state.Outbox,
			command => Assert.IsType<CLoadUnitCommand>(command),
			command => Assert.Equal($"order Transport to unit {fleet.Id} at {Kiel}", command.ToString()));
	}

	[Fact]
	public void AFleetNotAtTheMeetingPlaceOrUnderAnOrderLoadsNothingAndIsGivenNoOrder()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit fleet = Fleet(state, germany, Kiel);
		CUnit division = Division(state, germany, Kiel);
		CInvasion invasion = Invasion(fleet, division);

		// Carrying and under its invasion: nothing of the stage touches it.
		CTransport.Board(fleet, division);
		fleet.Order = EUnitOrder.Invasion;
		fleet.OrderProvince = Hel;
		CInvasionTick.Sail(state, germany, invasion);
		Assert.Empty(state.Outbox);

		// Already sent somewhere by the AI this hour: nothing either.
		fleet.Order = EUnitOrder.None;
		fleet.AiBound = Insel;
		CInvasionTick.Sail(state, germany, invasion);
		Assert.Empty(state.Outbox);
	}

	[Fact]
	public void AtThePortTheFleetIsGivenTheInvasionOnAnEnemysCoastAndATransportToAnObjectiveNoEnemyHolds()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit fleet = Fleet(state, germany, Kiel);
		CUnit division = Division(state, germany, Kiel);
		CInvasion invasion = Invasion(fleet, division);
		CTransport.Board(fleet, division);
		var agent = new CAgent(Ger, 1);
		germany.UnitAi.Agents.Add(agent);

		CInvasionTick.Sail(state, germany, invasion);

		// The landing picked again in the objective's area, the invasion on it, and every agent told to sort its units again.
		CCommand order = Assert.Single(state.Outbox);
		Assert.Equal($"order Invasion to unit {fleet.Id} at {invasion.Objective}", order.ToString());
		Assert.Contains(invasion.Objective, new[] { Hel, Strand });
		Assert.Equal(invasion.Objective, fleet.AiBound);
		Assert.True(agent.ReplanSubordinates);

		// An objective no enemy holds any more: the troops are carried there.
		state.Outbox.Clear();
		fleet.AiBound = -1;
		invasion.Objective = Hel;
		state.Province(Hel).Controller = Ger;
		CInvasionTick.Sail(state, germany, invasion);
		Assert.Equal(new[] { $"order Transport to unit {fleet.Id} at {Hel}" }, Posted(state));
	}

	[Fact]
	public void TheOrderAtThePortIsGivenWhetherOrNotAnythingIsAboard()
	{
		CGameState state = State(out CCountry germany, out _);
		CUnit fleet = Fleet(state, germany, Kiel);
		// The one division of the force is far off and bound nowhere near: nobody at the port, nobody coming.
		CUnit division = Division(state, germany, Hinterland);
		CInvasion invasion = Invasion(fleet, division);
		state.Province(Hel).Controller = Ger;

		CInvasionTick.Sail(state, germany, invasion);

		Assert.Empty(fleet.Passengers);
		Assert.Equal(new[] { $"order Transport to unit {fleet.Id} at {Hel}" }, Posted(state));
	}

	// --- the played country's planning, with an agent (moving.md, section 16) ---

	/// <summary>Infantry the role rule takes for infantry: soft and a whole width.</summary>
	private static readonly CSubUnitType Foot = Type("infantry_brigade", EUnitBranch.Land, (CSubUnitType.TransportWeight, "5"),
		("softness", "1"), ("combat_width", "1"));

	private static readonly CSubUnitType Tanks = Type("armor_brigade", EUnitBranch.Land, (CSubUnitType.TransportWeight, "5"),
		("softness", "0"), ("combat_width", "1"));

	/// <summary>Germany played, a theatre's headquarters at Kiel handed to the AI with its agent, and the unit types known.</summary>
	private static (CGameState, CCountry, CAgent, CUnit) Delegated()
	{
		CGameState state = State(out CCountry germany, out _, false, true, Foot, Tanks, Transport);
		germany.UnitAi.RunsUnits = false;
		CUnit headquarters = Unit(state, germany, EUnitKind.Theatre, Kiel, Foot);
		var agent = new CAgent(Ger, 0) { Unit = headquarters };
		headquarters.Agent = agent;
		germany.UnitAi.Agents.Add(agent);
		return (state, germany, agent, headquarters);
	}

	/// <summary>A unit put under the headquarters, the agent's land among its land.</summary>
	private static CUnit Under(CCountry country, CAgent agent, CUnit headquarters, CUnit unit)
	{
		country.Units.Remove(unit);
		unit.Parent = headquarters;
		headquarters.Children.Add(unit);
		if (unit.Kind == EUnitKind.Division)
		{
			agent.Land.Add(unit);
		}
		return unit;
	}

	private static CUnit DivisionOf(CGameState state, CCountry country, int province, CSubUnitType type, int brigades)
	{
		CUnit division = Unit(state, country, EUnitKind.Division, province, type);
		for (int index = 1; index < brigades; index++)
		{
			var sub = new CSubUnit(type)
			{
				Id = ++state.LastUnitId, Unit = division, Strength = type.Stats.Values[CSubUnitType.MaxStrength],
				Organisation = CFixedPoint.FromInt(30), Name = type.Key,
			};
			sub.Stats.CopyFrom(type.Stats);
			division.SubUnits.Add(sub);
		}
		// Fit to sail: every brigade at its ceiling.
		foreach (CSubUnit brigade in division.SubUnits)
		{
			brigade.Organisation = COrganisation.Ceiling(state, country, brigade);
		}
		return division;
	}

	/// <summary>
	/// A division of one brigade at Kiel, which no invasion takes: the area needs one division, so it is what leaves the
	/// others there spare.
	/// </summary>
	private static void Garrisoned(CGameState state, CCountry country, CAgent agent, CUnit headquarters)
	{
		Under(country, agent, headquarters, DivisionOf(state, country, Kiel, Foot, 1));
	}

	private static OpenHOI3.Sim.Supply.CSupplyArea AreaOf(CGameState state, int province) =>
		OpenHOI3.Sim.Supply.CSupplyNetworks.Refresh(state).AreaOf(province)!;

	[Fact]
	public void An_agent_takes_a_division_past_the_lift_and_keeps_the_transports_it_was_short()
	{
		(CGameState state, CCountry germany, CAgent agent, CUnit headquarters) = Delegated();
		Under(germany, agent, headquarters, Fleet(state, germany, Kiel));
		Under(germany, agent, headquarters, Fleet(state, germany, Kiel));
		// Five brigades of 5 against a lift of 20: 5 over, a transport of 10 short and one more.
		Under(germany, agent, headquarters, DivisionOf(state, germany, Kiel, Foot, 5));
		germany.UnitAi.RankedAreas.Add((AreaOf(state, Hel), 1));

		Garrisoned(state, germany, agent, headquarters);

		CInvasionPlanner.Plan(state, germany, agent, new HashSet<OpenHOI3.Sim.Supply.CSupplyArea>());
		Assert.Equal(1, agent.InvasionTransportNeed);
		Assert.Equal(0, agent.InvasionBrigadeNeed);
		// The two transports cannot carry it, so no invasion is made of it.
		Assert.Empty(germany.UnitAi.Invasions);
	}

	[Fact]
	public void An_agent_keeps_the_divisions_its_invasion_was_short_and_armour_stays_off_an_enemys_beach()
	{
		(CGameState state, CCountry germany, CAgent agent, CUnit headquarters) = Delegated();
		// Two brigades of Poland's in a small area of one port: twice a third of them at the least, two.
		CCountry poland = state.Country(Pol)!;
		DivisionOf(state, poland, Hel, Foot, 1);
		DivisionOf(state, poland, Hel, Foot, 1);
		Under(germany, agent, headquarters, Fleet(state, germany, Kiel));
		Under(germany, agent, headquarters, Fleet(state, germany, Kiel));
		Under(germany, agent, headquarters, DivisionOf(state, germany, Kiel, Foot, 2));
		Under(germany, agent, headquarters, DivisionOf(state, germany, Kiel, Tanks, 2));
		Garrisoned(state, germany, agent, headquarters);
		germany.UnitAi.RankedAreas.Add((AreaOf(state, Hel), 1));
		agent.InvasionTransportNeed = 7;

		CInvasionPlanner.Plan(state, germany, agent, new HashSet<OpenHOI3.Sim.Supply.CSupplyArea>());
		// Two wanted against the one division that may land: one short. The planning cleared the old tallies first.
		Assert.Equal(1, agent.InvasionBrigadeNeed);
		Assert.Equal(0, agent.InvasionTransportNeed);
		Assert.Empty(germany.UnitAi.Invasions);
	}

	[Fact]
	public void An_agents_ranking_is_of_its_objectives_areas_alone()
	{
		(CGameState state, CCountry germany, CAgent agent, CUnit headquarters) = Delegated();
		Under(germany, agent, headquarters, Fleet(state, germany, Kiel));
		Under(germany, agent, headquarters, Fleet(state, germany, Kiel));

		// At war with Poland, but with no objective the agent ranks nothing.
		CInvasionPlanner.Rank(state, germany, agent);
		Assert.Empty(germany.UnitAi.RankedAreas);

		headquarters.Plan.Objectives.Add(new CObjective(Hel, 1));
		CInvasionPlanner.Rank(state, germany, agent);
		Assert.Same(AreaOf(state, Hel), Assert.Single(germany.UnitAi.RankedAreas).Area);
	}

	[Fact]
	public void The_played_countrys_invasion_is_kept_while_an_agent_has_an_objective_in_its_area()
	{
		(CGameState state, CCountry germany, CAgent _, CUnit headquarters) = Delegated();
		germany.UnitAi.Invasions.Add(new CInvasion(Ger, Hel));
		headquarters.Plan.Objectives.Add(new CObjective(Strand, 1));
		CInvasionPlanner.Prune(state, germany);
		Assert.Single(germany.UnitAi.Invasions);

		headquarters.Plan.Objectives.Clear();
		CInvasionPlanner.Prune(state, germany);
		Assert.Empty(germany.UnitAi.Invasions);
	}

	// --- the sealift after boarding (moving.md, section 15) ---

	[Fact]
	public void The_last_passenger_off_a_fleet_with_a_base_takes_the_fleets_order_away_there()
	{
		(CGameState state, CCountry germany, CAgent agent, CUnit headquarters) = Delegated();
		CUnit fleet = Under(germany, agent, headquarters, Fleet(state, germany, Insel));
		CUnit first = Under(germany, agent, headquarters, DivisionOf(state, germany, Insel, Foot, 1));
		CUnit second = Under(germany, agent, headquarters, DivisionOf(state, germany, Insel, Foot, 1));
		CTransport.Board(fleet, first);
		CTransport.Board(fleet, second);

		// One of two off: the fleet keeps its order.
		CSealiftArrival.OnUnloaded(state, fleet, first, Insel);
		Assert.Empty(state.Outbox.OfType<CDropOrderCommand>());
		fleet.Passengers.Remove(first);

		// The last off: its order taken away, its base its destination at once.
		CSealiftArrival.OnUnloaded(state, fleet, second, Insel);
		Assert.Single(state.Outbox.OfType<CDropOrderCommand>());
		Assert.Equal(Kiel, fleet.AiBound);
	}

	[Fact]
	public void At_embark_the_agents_transports_put_off_who_is_bound_elsewhere_and_are_merged()
	{
		(CGameState state, CCountry germany, CAgent agent, CUnit headquarters) = Delegated();
		CUnit one = Under(germany, agent, headquarters, Fleet(state, germany, Kiel));
		CUnit two = Under(germany, agent, headquarters, Fleet(state, germany, Kiel));
		agent.TransportFleets.Add(one);
		agent.TransportFleets.Add(two);
		CUnit bound = Under(germany, agent, headquarters, DivisionOf(state, germany, Kiel, Foot, 1));
		CUnit elsewhere = Under(germany, agent, headquarters, DivisionOf(state, germany, Kiel, Foot, 1));
		bound.SealiftTarget = Hel;
		elsewhere.SealiftTarget = Insel;
		CTransport.Board(one, bound);
		CTransport.Board(two, elsewhere);

		Assert.True(CSealift.UnloadAndMerge(state, germany, agent, Kiel, Hel));
		Assert.Single(state.Outbox.OfType<CUnloadUnitCommand>());
		Assert.Single(state.Outbox.OfType<CMergeCommand>());

		// One transport alone at embark: nothing merged, so the sailing is asked instead.
		state.Outbox.Clear();
		agent.TransportFleets.Remove(two);
		Assert.False(CSealift.UnloadAndMerge(state, germany, agent, Kiel, Hel));
		Assert.Empty(state.Outbox.OfType<CMergeCommand>());
	}

	private static readonly CSubUnitType Destroyer = Type("destroyer", EUnitBranch.Naval);

	/// <summary>A loaded transport at Kiel whose plan sails from Kiel for Poland's Hel, and a destroyer of the agent's at Insel.</summary>
	private static (CGameState, CCountry, CAgent, CUnit, CUnit) BoundForHel()
	{
		CGameState state = State(out CCountry germany, out _, false, true, Foot, Tanks, Transport, Destroyer);
		germany.UnitAi.RunsUnits = false;
		CUnit headquarters = Unit(state, germany, EUnitKind.Theatre, Kiel, Foot);
		var agent = new CAgent(Ger, 0) { Unit = headquarters };
		headquarters.Agent = agent;
		germany.UnitAi.Agents.Add(agent);
		headquarters.Plan.Embark = Kiel;
		headquarters.Plan.Debark = Hel;
		CUnit transport = Under(germany, agent, headquarters, Fleet(state, germany, Kiel));
		CUnit division = Under(germany, agent, headquarters, DivisionOf(state, germany, Kiel, Foot, 1));
		division.SealiftTarget = Hel;
		CTransport.Board(transport, division);
		CUnit destroyer = Under(germany, agent, headquarters, Unit(state, germany, EUnitKind.Navy, Insel, Destroyer, based: Insel));
		foreach (CSubUnit ship in destroyer.SubUnits)
		{
			ship.Organisation = COrganisation.Ceiling(state, germany, ship);
		}
		agent.Fleets.Add(transport);
		agent.Fleets.Add(destroyer);
		return (state, germany, agent, transport, destroyer);
	}

	[Fact]
	public void A_transport_bound_for_an_enemys_coast_waits_while_the_nearest_warship_is_sent_to_join_it()
	{
		(CGameState state, CCountry germany, CAgent agent, CUnit transport, CUnit destroyer) = BoundForHel();
		// The enemy's fleets near the theatre's ports are stronger than twice the transport.
		agent.EnemyNavalPowerNear = CUnitPower.Of(transport) * 2 + CUnitPower.Of(destroyer) + 1000;

		Assert.False(CSealiftSailing.Run(state, germany, agent, transport));
		Assert.Equal(new[] { $"join unit {destroyer.Id} to unit {transport.Id}" }, Posted(state));
		Assert.Equal(Kiel, destroyer.AiBound);
	}

	[Fact]
	public void A_transport_bound_for_an_enemys_coast_sails_under_an_invasion_with_no_enemy_near_and_not_at_naval_stance_0()
	{
		(CGameState state, CCountry germany, CAgent agent, CUnit transport, _) = BoundForHel();
		Assert.True(CSealiftSailing.Run(state, germany, agent, transport));
		Assert.Equal(new[] { $"order Invasion to unit {transport.Id} at {Hel}" }, Posted(state));

		state.Outbox.Clear();
		agent.Unit!.Plan.NavalStance = 0;
		Assert.False(CSealiftSailing.Run(state, germany, agent, transport));
		Assert.Empty(state.Outbox);
	}
}
