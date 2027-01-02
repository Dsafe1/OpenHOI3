using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Fleets and air units against <c>docs/mechanics/fleetsandair.md</c>, on a small coast:
///
///     5 Kiel Bay ------ 6 Baltic ------ 8 Gulf
///         |            /     \
///     1 Kiel      3 Danzig - 4 Gdynia (Poland's)
///         |
///     2 Hamburg                          7 a lake
///
/// Kiel, Danzig and Gdynia have ports; Kiel's opens onto Kiel Bay and the other two onto
/// the Baltic. A step by sea is four times the pixels between the two provinces' centres.
/// </summary>
public class FleetsAndAirTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private const int Kiel = 1;
	private const int Hamburg = 2;
	private const int Danzig = 3;
	private const int Gdynia = 4;
	private const int KielBay = 5;
	private const int Baltic = 6;
	private const int Lake = 7;
	private const int Gulf = 8;

	private static readonly CBuilding NavalBase = new(0, "naval_base", 10, "", CFixedPoint.Zero);
	private static readonly CBuilding AirBase = new(1, "air_base", 10, "", CFixedPoint.Zero);

	private static CProvinceEdge Edge(int to, string distance = "10")
	{
		return new CProvinceEdge(to, EProvinceEdgeKind.Plain, 0, CFixedPoint.Parse(distance));
	}

	private static CProvince Land(int id, string name, CCountryTag owner, int x, int y, int portSea, int seaIndex,
		int navalBase, int airBase, params CProvinceEdge[] edges)
	{
		var province = new CProvince(id, name, isSea: false)
		{
			Owner = owner, Controller = owner, CentreX = x, CentreY = y, PortSea = portSea, SeaIndex = seaIndex, Edges = edges,
		};
		province.SetBuildingLevel(NavalBase, CFixedPoint.FromInt(navalBase));
		province.SetBuildingLevel(AirBase, CFixedPoint.FromInt(airBase));
		return province;
	}

	private static CProvince Sea(int id, string name, int x, int y, int seaIndex, params CProvinceEdge[] edges)
	{
		return new CProvince(id, name, isSea: true) { CentreX = x, CentreY = y, SeaIndex = seaIndex, Edges = edges };
	}

	private static CGameState State(out CCountry germany, IEnumerable<CWar>? wars = null, CNavalDistances? naval = null)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
		var poland = new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" };
		var defines = new CDefines();
		defines.Set(CManpower.MilitarySection, CMovementSpeed.NavalSpeedModifier, CFixedPoint.Parse("0.5"));
		defines.Set(CManpower.MilitarySection, CMovementSpeed.AirSpeedModifier, CFixedPoint.Parse("0.3"));
		return new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				Land(Kiel, "Kiel", Ger, 10, 10, KielBay, 0, navalBase: 2, airBase: 1, Edge(Hamburg), Edge(KielBay), Edge(Baltic)),
				Land(Hamburg, "Hamburg", Ger, 10, 0, 0, -1, navalBase: 0, airBase: 3, Edge(Kiel)),
				Land(Danzig, "Danzig", Ger, 40, 10, Baltic, 1, navalBase: 1, airBase: 0, Edge(Baltic), Edge(Gdynia)),
				Land(Gdynia, "Gdynia", Pol, 40, 0, Baltic, 2, navalBase: 1, airBase: 1, Edge(Baltic), Edge(Danzig)),
				Sea(KielBay, "Kiel Bay", 10, 20, 3, Edge(Kiel), Edge(Baltic)),
				Sea(Baltic, "Baltic", 40, 20, 4, Edge(KielBay), Edge(Kiel), Edge(Danzig), Edge(Gdynia), Edge(Gulf)),
				Sea(Lake, "Lake", 90, 90, -1),
				Sea(Gulf, "Gulf", 70, 20, 5, Edge(Baltic)),
			},
			new[] { germany, poland }, buildings: new[] { NavalBase, AirBase }, defines: defines, wars: wars)
		{
			MapWidth = 1000,
			NavalDistances = naval!,
		};
	}

	private static CUnit Unit(CGameState state, CCountry country, EUnitKind kind, int province, string speed, string range)
	{
		var type = new CSubUnitType(kind == EUnitKind.Navy ? "destroyer" : "interceptor",
			kind == EUnitKind.Navy ? EUnitBranch.Naval : EUnitBranch.Air);
		type.Stats.Values.Set(CMovementSpeed.MaximumSpeed, CFixedPoint.Parse(speed));
		type.Stats.Values.Set(CUnitOrders.Range, CFixedPoint.Parse(range));
		// The most organisation it may have: an air unit away from its base with none is sent home.
		type.Stats.Values.Set(CSubUnitType.DefaultOrganisation, CFixedPoint.FromInt(100));
		var unit = new CUnit(kind, country.Tag) { Id = ++state.LastUnitId, Location = province, Base = province, Name = "Unit" };
		var subUnit = new CSubUnit(type) { Id = ++state.LastUnitId, Unit = unit };
		subUnit.Stats.CopyFrom(type.Stats);
		unit.SubUnits.Add(subUnit);
		country.Units.Add(unit);
		return unit;
	}

	private static CUnit Fleet(CGameState state, CCountry country, int province, string range = "1000")
	{
		return Unit(state, country, EUnitKind.Navy, province, "20", range);
	}

	private static CUnit Wing(CGameState state, CCountry country, int province, string range = "1000")
	{
		return Unit(state, country, EUnitKind.Air, province, "200", range);
	}

	// --- distances ---

	[Fact]
	public void AStraightLineIsFourTimesThePixelsBetweenTwoCentresTheShortWayRound()
	{
		CGameState state = State(out _);
		Assert.Equal(40, CMapDistance.Between(state.Province(Kiel), state.Province(KielBay), 1000));
		Assert.Equal(120, CMapDistance.Between(state.Province(KielBay), state.Province(Baltic), 1000));
		// 30 across and 10 up: the root of 16 * 1000, rounded down.
		Assert.Equal(126, CMapDistance.Between(state.Province(Kiel), state.Province(Baltic), 1000));
		// On a map 35 wide the two are 5 apart the other way round.
		Assert.Equal(20, CMapDistance.Between(state.Province(KielBay), state.Province(Baltic), 35));
	}

	[Fact]
	public void ADistanceBySeaIsTheShortestSumOfStepsBetweenPortsAndSeas()
	{
		CGameState state = State(out _);
		CNavalDistances distances = state.NavalDistances;

		Assert.Equal(6, distances.Count);
		// Kiel touches the Baltic too, and the straight step is shorter than the way round by its bay.
		Assert.Equal(126, distances.Between(state.Province(Kiel), state.Province(Baltic)));
		Assert.Equal(166, distances.Between(state.Province(Kiel), state.Province(Danzig)));
		// Two ports that touch are joined, so the way to Gdynia may go through Danzig's.
		Assert.Equal(40, distances.Between(state.Province(Danzig), state.Province(Gdynia)));
		Assert.Equal(distances.Between(state.Province(Kiel), state.Province(Danzig)),
			distances.Between(state.Province(Danzig), state.Province(Kiel)));
		Assert.Equal(0, distances.Between(state.Province(Kiel), state.Province(Kiel)));
	}

	[Fact]
	public void ATableMeasuredSideBySideBesideTheCallerHoldsTheRowsMeasuredOneByOne()
	{
		CGameState state = State(out _);
		var beside = new CNavalDistances(state.Provinces, state.MapWidth);

		var failures = new System.Collections.Concurrent.ConcurrentBag<Exception>();
		beside.MeasureAllBeside(failures.Add);
		beside.WaitMeasured();

		Assert.Empty(failures);
		Assert.Equal(beside.Count, beside.MeasuredRows);
		for (int index = 0; index < beside.Count; index++)
		{
			Assert.Equal(state.NavalDistances.Row(index), beside.Row(index));
		}
	}

	[Fact]
	public void HalfOfTheTableStandsForAllOfItWhereEveryStepGoesBothWays()
	{
		CGameState state = State(out _);
		var distances = new CNavalDistances(state.Provinces, state.MapWidth);

		Assert.True(distances.KeepsHalf);
		Assert.Equal(3, distances.Row(2).Length);
		AssertAsMeasured(state, distances);
	}

	/// <summary>A submod's map may have a way in one direction alone: the whole table is kept, each way as long as it is.</summary>
	[Fact]
	public void AMapWithAStepThatGoesOneWayAloneKeepsTheWholeTable()
	{
		CGameState state = State(out _);
		CProvince[] provinces = state.Provinces.Select(p => p.Id != Gulf ? p
			: new CProvince(Gulf, "Gulf", isSea: true) { CentreX = p.CentreX, CentreY = p.CentreY, SeaIndex = p.SeaIndex }).ToArray();
		var distances = new CNavalDistances(provinces, state.MapWidth);

		Assert.False(distances.KeepsHalf);
		Assert.Equal(120, distances.Between(provinces[Baltic], provinces[Gulf]));
		Assert.Equal(0, distances.Between(provinces[Gulf], provinces[Baltic]));
		AssertAsMeasured(state, distances);
	}

	private static void AssertAsMeasured(CGameState state, CNavalDistances distances)
	{
		for (int from = 0; from < distances.Count; from++)
		{
			ushort[] whole = distances.Measure(from);
			for (int to = 0; to < distances.Count; to++)
			{
				Assert.Equal(whole[to], distances.Between(state.Province(distances.ProvinceOf(from)), state.Province(distances.ProvinceOf(to))));
			}
		}
	}

	/// <summary>A failure of the measuring beside the load handed to the caller as itself, not left unseen on its task.</summary>
	[Fact]
	public void AFailureOfTheMeasuringBesideIsHandedOverAsItself()
	{
		CGameState state = State(out _);
		// Set beside the table a map 35 wide would have, whose rows are other: a row measured throws.
		var other = new CNavalDistances(state.Provinces, 35);
		var beside = new CNavalDistances(state.Provinces, state.MapWidth) { Kept = other };
		var failures = new System.Collections.Concurrent.ConcurrentBag<Exception>();

		beside.MeasureAllBeside(failures.Add);
		beside.WaitMeasured();

		Exception failure = Assert.Single(failures);
		Assert.IsType<InvalidOperationException>(failure);
		Assert.Contains("the distances by sea from province", failure.Message);
	}

	[Fact]
	public void AGameGivenATableAsksItAndCheckingWhatIsKeptSetsEachRowBesideItsOwn()
	{
		// The table a map 35 wide would have: Kiel Bay and the Baltic 5 pixels apart the other way round, not 30.
		var narrow = new CNavalDistances(State(out _).Provinces, 35);
		CGameState state = State(out _, naval: narrow);
		Assert.Equal(20, state.NavalDistances.Between(state.Province(KielBay), state.Province(Baltic)));

		state.CheckKept = true;

		Assert.Throws<InvalidOperationException>(() => state.NavalDistances.Between(state.Province(KielBay), state.Province(Baltic)));
		CGameState same = State(out _, naval: new CNavalDistances(State(out _).Provinces, 1000));
		same.CheckKept = true;
		Assert.Equal(120, same.NavalDistances.Between(same.Province(KielBay), same.Province(Baltic)));
	}

	[Fact]
	public void AProvinceWithNoPlaceInTheTableIsNoDistanceAway()
	{
		CGameState state = State(out _);
		// A lake has no number, and a land province with no port has none to borrow.
		Assert.Equal(0, state.NavalDistances.Between(state.Province(Kiel), state.Province(Lake)));
		Assert.Equal(0, state.NavalDistances.Between(state.Province(Hamburg), state.Province(Baltic)));
		Assert.Equal(-1, state.NavalDistances.IndexOf(state.Province(Hamburg)));
	}

	// --- where a fleet may be ---

	[Fact]
	public void AFleetLiesOnLandOnlyInAFriendsPortThatHasANavalBase()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Kiel);

		Assert.True(CMovementRules.MayStandIn(state, country, fleet, state.Province(Danzig)));
		Assert.True(CMovementRules.MayStandIn(state, country, fleet, state.Province(Baltic)));
		Assert.False(CMovementRules.MayStandIn(state, country, fleet, state.Province(Hamburg)));   // no port
		Assert.False(CMovementRules.MayStandIn(state, country, fleet, state.Province(Gdynia)));    // no friend's

		state.Province(Danzig).SetBuildingLevel(NavalBase, CFixedPoint.Zero);
		Assert.False(CMovementRules.MayStandIn(state, country, fleet, state.Province(Danzig)));    // no naval base
	}

	[Fact]
	public void AFleetGoesBetweenLandAndSeaOnlyThroughThePortsOwnSea()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Kiel);
		CProvince kiel = state.Province(Kiel);

		// Kiel touches the Baltic as well, but its port opens onto Kiel Bay.
		Assert.True(CMovementRules.MayStep(state, country, fleet, kiel, state.Province(KielBay), Edge(KielBay)));
		Assert.False(CMovementRules.MayStep(state, country, fleet, kiel, state.Province(Baltic), Edge(Baltic)));
		Assert.False(CMovementRules.MayStep(state, country, fleet, state.Province(Baltic), kiel, Edge(Kiel)));
		Assert.False(CMovementRules.MayStep(state, country, fleet, kiel, state.Province(Hamburg), Edge(Hamburg)));
		Assert.Equal(new[] { KielBay, Baltic, Danzig }, CRouteFinder.Find(state, country, fleet, Kiel, Danzig));
	}

	[Fact]
	public void AFleetPutsToSeaFromAPortItMayNoLongerLieIn()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Gdynia);

		// Gdynia is no friend's port, and the fleet in it may leave all the same.
		Assert.False(CMovementRules.MayStandIn(state, country, fleet, state.Province(Gdynia)));
		Assert.True(CMovementRules.MayStep(state, country, fleet, state.Province(Gdynia), state.Province(Baltic), Edge(Baltic)));
	}

	[Fact]
	public void AWaterTheDefinesNameIsClosedWhileAnEnemyHoldsItsBlocker()
	{
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		CGameState state = State(out CCountry country, new[] { war });
		CUnit fleet = Fleet(state, country, Kiel);

		Assert.True(CMovementRules.MayStandIn(state, country, fleet, state.Province(Gulf)));
		state.Defines.Set(CMovementRules.MapSection, "SUEZ", CFixedPoint.FromInt(Gulf));
		state.Defines.Set(CMovementRules.MapSection, "SUEZ_BLOCKER", CFixedPoint.FromInt(Gdynia));
		Assert.False(CMovementRules.MayStandIn(state, country, fleet, state.Province(Gulf)));
		Assert.Null(CRouteFinder.Find(state, country, fleet, Kiel, Gulf));

		// Held by the fleet's own country, the blocker closes nothing.
		state.Province(Gdynia).Controller = Ger;
		Assert.True(CMovementRules.MayStandIn(state, country, fleet, state.Province(Gulf)));
	}

	// --- range and the orders ---

	[Fact]
	public void AUnitReachesAsFarAsItsShortestRangedShipFromItsBase()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Kiel, range: "160");
		CUnit wing = Wing(state, country, Kiel, range: "120");

		Assert.Equal(CFixedPoint.FromInt(160), CUnitOrders.RangeOf(fleet));
		Assert.True(CUnitOrders.IsInRange(state, fleet, EUnitOrder.Move, state.Province(Baltic)));     // 126
		Assert.False(CUnitOrders.IsInRange(state, fleet, EUnitOrder.Move, state.Province(Danzig)));    // 166
		// A change of base is never out of reach, nor anything for a unit with no base.
		Assert.True(CUnitOrders.IsInRange(state, fleet, EUnitOrder.Rebase, state.Province(Danzig)));
		fleet.Base = 0;
		Assert.True(CUnitOrders.IsInRange(state, fleet, EUnitOrder.Move, state.Province(Danzig)));

		// An air unit's is a straight line: Danzig is 120 from Kiel and the Baltic 126.
		Assert.Equal(CFixedPoint.FromInt(120), CUnitOrders.DistanceFromBase(state, wing, state.Province(Danzig)));
		Assert.True(CUnitOrders.IsInRange(state, wing, EUnitOrder.Move, state.Province(Danzig)));
		Assert.False(CUnitOrders.IsInRange(state, wing, EUnitOrder.Move, state.Province(Baltic)));
	}

	[Fact]
	public void AMoveIsGivenWithinRangeAndARebaseWhereverThereIsAFriendsBase()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Kiel, range: "160");

		Assert.True(CUnitOrders.MayGive(state, country, fleet, EUnitOrder.Move, state.Province(Baltic)));
		Assert.False(CUnitOrders.MayGive(state, country, fleet, EUnitOrder.Move, state.Province(Danzig)));    // out of range
		Assert.True(CUnitOrders.MayGive(state, country, fleet, EUnitOrder.Rebase, state.Province(Danzig)));
		Assert.False(CUnitOrders.MayGive(state, country, fleet, EUnitOrder.Rebase, state.Province(Baltic)));  // no base there
		Assert.False(CUnitOrders.MayGive(state, country, fleet, EUnitOrder.Rebase, state.Province(Gdynia)));  // no friend's
		Assert.False(CUnitOrders.MayGive(state, country, fleet, EUnitOrder.RebaseAir, state.Province(Danzig)));

		// The window ticks a rebase where the province has a base for one, and a move otherwise.
		Assert.Equal(EUnitOrder.Rebase, CUnitOrders.Suggested(state, country, fleet, state.Province(Danzig)));
		Assert.Equal(EUnitOrder.Move, CUnitOrders.Suggested(state, country, fleet, state.Province(Baltic)));
		Assert.Equal(EUnitOrder.None, CUnitOrders.Suggested(state, country, fleet, state.Province(Gulf)));    // 246 away
	}

	[Fact]
	public void ARebaseMakesThePortTheFleetsBaseTheFirstHourAndIsDoneWhenTheFleetIsThere()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Kiel);
		var simulation = new CSimulation(state);

		simulation.Post(new CSetUnitOrderCommand(Ger, fleet.Id, EUnitOrder.Rebase, Danzig));
		simulation.Pump();
		Assert.Equal(EUnitOrder.Rebase, fleet.Order);
		Assert.Equal(new[] { KielBay, Baltic, Danzig }, fleet.Path);
		Assert.Equal(Kiel, fleet.Base);                                 // not until the order is first looked at

		// At 20 and half of it an hour, each edge of 10 is one hour.
		CMovement.RunHourly(state);
		Assert.Equal(Danzig, fleet.Base);
		Assert.Equal(KielBay, fleet.Location);
		CMovement.RunHourly(state);
		CMovement.RunHourly(state);
		Assert.Equal(Danzig, fleet.Location);
		Assert.Equal(EUnitOrder.Rebase, fleet.Order);                   // it arrived after this hour's look
		CMovement.RunHourly(state);
		Assert.Equal(EUnitOrder.None, fleet.Order);
		Assert.Equal(0, fleet.OrderProvince);
	}

	[Fact]
	public void AnIdleFleetWithNoBaseIsGivenOneAtTheEndOfItsHour()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Baltic);
		fleet.Base = 0;

		// At peace and with no order its hour does nothing - but it still ends in the base check.
		CMovement.RunHourly(state);

		Assert.Contains(fleet.Base, new[] { Kiel, Danzig });
		Assert.Empty(state.PendingUnitRemovals);
	}

	[Fact]
	public void AFleetWithNoBaseAndNoPortLeftToItsCountryIsRemovedAtTheEndOfTheHour()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Baltic);
		fleet.Base = 0;
		state.Province(Kiel).SetBuildingLevel(NavalBase, CFixedPoint.Zero);
		state.Province(Danzig).SetBuildingLevel(NavalBase, CFixedPoint.Zero);

		CMovement.RunHourly(state);
		Assert.Equal(new[] { fleet.Id }, state.PendingUnitRemovals);
		Assert.False(fleet.IsRemoved);                                  // not until the hour's very end

		CPendingUnitRemovals.Drain(state);
		Assert.True(fleet.IsRemoved);
		Assert.DoesNotContain(fleet, country.Units);
	}

	[Fact]
	public void AFleetLeftWithNoBaseIsKeptWhileItsCountryOwnsAPortSomebodyElseHolds()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Baltic);
		fleet.Base = 0;
		state.Province(Kiel).SetBuildingLevel(NavalBase, CFixedPoint.Zero);
		state.Province(Danzig).Controller = Pol;

		CMovement.RunHourly(state);

		// Danzig is Germany's still, so total_num_of_ports counts it; Poland's naval bases are no base of a German fleet.
		Assert.Equal(0, fleet.Base);
		Assert.Empty(state.PendingUnitRemovals);
	}

	[Fact]
	public void AMoveOrderIsDroppedWhenTheFleetArrivesOrHasNoWayLeft()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Kiel);

		CUnitOrders.Give(state, country, fleet, EUnitOrder.Move, Baltic);
		Assert.Equal(new[] { KielBay, Baltic }, fleet.Path);
		CMovement.Cancel(fleet);
		CMovement.RunHourly(state);
		Assert.Equal(EUnitOrder.None, fleet.Order);
		Assert.Equal(Kiel, fleet.Base);                                 // a move leaves the base alone
	}

	[Fact]
	public void AnAirUnitChangesItsBaseAtOnceAndLandsWithHalfItsOrganisation()
	{
		CGameState state = State(out CCountry country);
		CUnit wing = Wing(state, country, Kiel);
		wing.SubUnits[0].Organisation = CFixedPoint.FromInt(60);

		Assert.True(CUnitOrders.MayGive(state, country, wing, EUnitOrder.RebaseAir, state.Province(Hamburg)));
		Assert.False(CUnitOrders.MayGive(state, country, wing, EUnitOrder.RebaseAir, state.Province(Danzig)));   // no air base
		Assert.False(CUnitOrders.MayGive(state, country, wing, EUnitOrder.RebaseAir, state.Province(Gdynia)));   // no friend's
		Assert.False(CUnitOrders.MayGive(state, country, wing, EUnitOrder.RebaseAir, state.Province(Baltic)));   // the sea
		Assert.False(CUnitOrders.MayGive(state, country, wing, EUnitOrder.Move, state.Province(Hamburg)));       // no such order for it

		CUnitOrders.Give(state, country, wing, EUnitOrder.RebaseAir, Hamburg);
		Assert.Equal(new[] { Hamburg }, wing.Path);
		CMovement.RunHourly(state);                                     // base changed, then flown: 60 an hour over 10
		Assert.Equal(Hamburg, wing.Base);
		Assert.Equal(Hamburg, wing.Location);
		Assert.Equal(CFixedPoint.FromInt(60), wing.SubUnits[0].Organisation);
		CMovement.RunHourly(state);                                     // and the next look finds it there
		Assert.Equal(CFixedPoint.FromInt(30), wing.SubUnits[0].Organisation);
		Assert.Equal(EUnitOrder.None, wing.Order);
	}

	/// <summary>An air reserve given at Hamburg to a wing based at Kiel, flown there and looked at twice more.</summary>
	private static CUnit ReserveFlownToHamburg(CGameState state, CCountry country)
	{
		CUnit wing = Wing(state, country, Kiel);
		wing.SubUnits[0].Organisation = CFixedPoint.FromInt(60);
		CUnitOrders.Give(state, country, wing, EUnitOrder.AirReserve, Hamburg);
		Assert.Equal(Hamburg, wing.Base);
		for (int hour = 0; hour < 4; hour++)
		{
			CMovement.RunHourly(state);
		}
		Assert.Equal(Hamburg, wing.Location);
		Assert.Equal(EUnitOrder.AirReserve, wing.Order);
		return wing;
	}

	[Fact]
	public void AnAirReserveMovesItsWingToAnotherBaseForNothingInTheOriginal()
	{
		CGameState state = State(out CCountry country);
		CUnit wing = ReserveFlownToHamburg(state, country);
		Assert.Equal(CFixedPoint.FromInt(60), wing.SubUnits[0].Organisation);
		Assert.False(wing.Mission.RebaseOwed);
	}

	[Fact]
	public void UnderTheFixAnAirReserveThatMovesItsWingToAnotherBaseHalvesItsOrganisationOnceOnArrival()
	{
		CGameState state = State(out CCountry country);
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(), new[] { OpenHOI3.Sim.Rules.EChoice.AirReserveRebase }));
		CUnit wing = ReserveFlownToHamburg(state, country);
		// Halved the first look it was there, and not again for every hour it lies there.
		Assert.Equal(CFixedPoint.FromInt(30), wing.SubUnits[0].Organisation);
		Assert.False(wing.Mission.RebaseOwed);

		// A reserve at the wing's own base moves it nowhere and costs nothing.
		CUnit home = Wing(state, country, Kiel);
		home.SubUnits[0].Organisation = CFixedPoint.FromInt(60);
		CUnitOrders.Give(state, country, home, EUnitOrder.AirReserve, Kiel);
		CMovement.RunHourly(state);
		Assert.Equal(CFixedPoint.FromInt(60), home.SubUnits[0].Organisation);
	}

	[Fact]
	public void AReserveOnItsWayKeepsItsDebtThroughAnEnhancedSaveAndAFaithfulOneHoldsNone()
	{
		CGameState state = State(out CCountry country);
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(), new[] { OpenHOI3.Sim.Rules.EChoice.AirReserveRebase }));
		CUnit wing = Wing(state, country, Kiel);
		CUnitOrders.Give(state, country, wing, EUnitOrder.AirReserve, Hamburg);
		Assert.True(wing.Mission.RebaseOwed);

		var writer = new OpenHOI3.Content.Saves.CSaveTextWriter();
		OpenHOI3.Content.Saves.CSaveReserveRebase.Write(writer, state);
		Assert.Contains(OpenHOI3.Content.Saves.CSaveReserveRebase.Key, writer.Text);
		wing.Mission.RebaseOwed = false;
		var units = new Dictionary<int, CUnit> { [wing.Id] = wing };
		OpenHOI3.Content.Saves.CSaveReserveRebase.Read(
			OpenHOI3.Content.Clausewitz.ClausewitzParser.Parse(writer.Text).Get(OpenHOI3.Content.Saves.CSaveReserveRebase.Key)!, units);
		Assert.True(wing.Mission.RebaseOwed);

		CGameState faithful = State(out CCountry other);
		CUnit plain = Wing(faithful, other, Kiel);
		CUnitOrders.Give(faithful, other, plain, EUnitOrder.AirReserve, Hamburg);
		var none = new OpenHOI3.Content.Saves.CSaveTextWriter();
		OpenHOI3.Content.Saves.CSaveReserveRebase.Write(none, faithful);
		Assert.DoesNotContain(OpenHOI3.Content.Saves.CSaveReserveRebase.Key, none.Text);
	}

	[Fact]
	public void AFleetSentStraightThereGoesOnlyWithinItsRangeAndAnAirUnitOnlyByAPlayer()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Kiel, range: "160");
		CUnit wing = Wing(state, country, Kiel);
		var simulation = new CSimulation(state);

		Assert.True(new CMoveUnitCommand(Ger, fleet.Id, Baltic).MayExecute(state));
		Assert.False(new CMoveUnitCommand(Ger, fleet.Id, Danzig).MayExecute(state));
		Assert.False(new CMoveUnitCommand(Ger, fleet.Id, Hamburg).MayExecute(state));
		// An air unit a player sends straight there - from a battle - is asked nothing, beyond its range too; the AI's move
		// takes none.
		Assert.True(new CMoveUnitCommand(Ger, wing.Id, Hamburg).MayExecute(state));
		Assert.False(new CMoveUnitCommand(Ger, wing.Id, Hamburg, ai: true).MayExecute(state));

		// It takes the place of whatever order the fleet had.
		CUnitOrders.Give(state, country, fleet, EUnitOrder.Rebase, Danzig);
		simulation.Post(new CMoveUnitCommand(Ger, fleet.Id, Baltic));
		simulation.Pump();
		Assert.Equal(EUnitOrder.None, fleet.Order);
		Assert.Equal(new[] { KielBay, Baltic }, fleet.Path);
	}

	[Fact]
	public void AFleetSailsAtItsSlowestShipsSpeedTimesTheDefineForShips()
	{
		CGameState state = State(out CCountry country);
		CUnit fleet = Fleet(state, country, Kiel);
		CUnit wing = Wing(state, country, Kiel);

		Assert.Equal(CFixedPoint.FromInt(10), CMovementSpeed.Speed(state, country, fleet));
		Assert.Equal(CFixedPoint.FromInt(60), CMovementSpeed.Speed(state, country, wing));
	}

	[Fact]
	public void AnAirUnitFliesOverTheSeaAndItsCountrysGroundAndNotOverANeutrals()
	{
		CGameState state = State(out CCountry country);
		CUnit wing = Wing(state, country, Danzig);

		Assert.True(CMovementRules.MayStandIn(state, country, wing, state.Province(Baltic)));
		Assert.True(CMovementRules.MayStandIn(state, country, wing, state.Province(Hamburg)));
		Assert.False(CMovementRules.MayStandIn(state, country, wing, state.Province(Gdynia)));
	}

	// --- transports gathered for the sea ---

	[Fact]
	public void A_transport_fleet_of_an_agent_with_troops_for_the_sea_goes_only_to_one_bound_for_an_enemys_coast()
	{
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		CGameState state = State(out CCountry germany, new[] { war });
		OpenHOI3.Sim.Agents.CAgent Agent(int theatre)
		{
			var headquarters = new CUnit(EUnitKind.Theatre, Ger) { Id = ++state.LastUnitId, Location = Kiel, Name = "HQ" };
			germany.Units.Add(headquarters);
			var agent = new OpenHOI3.Sim.Agents.CAgent(Ger, theatre) { Unit = headquarters };
			headquarters.Agent = agent;
			germany.UnitAi.Agents.Add(agent);
			return agent;
		}
		OpenHOI3.Sim.Agents.CAgent taker = Agent(1);
		OpenHOI3.Sim.Agents.CAgent holder = Agent(2);
		taker.SealiftPort = Kiel;
		taker.SealiftWeight = 50;
		holder.SealiftWeight = 10;
		taker.Unit!.Plan.Debark = Gdynia;

		// A squadron of 40 under the holder, at Danzig.
		var transportType = new CSubUnitType("transport_ship", EUnitBranch.Naval);
		transportType.Stats.Values.Set(OpenHOI3.Sim.Transport.CTransport.TransportCapability, CFixedPoint.FromInt(40));
		var squadron = new CUnit(EUnitKind.Navy, Ger) { Id = ++state.LastUnitId, Location = Danzig, Base = Danzig, Name = "Squadron" };
		var ship = new CSubUnit(transportType) { Id = ++state.LastUnitId, Unit = squadron };
		ship.Stats.CopyFrom(transportType.Stats);
		squadron.SubUnits.Add(ship);
		squadron.Parent = holder.Unit;
		holder.Unit!.Children.Add(squadron);

		// No troops of the taker's bound for Gdynia: the holder keeps it.
		OpenHOI3.Sim.Agents.CFleetMovers.Gather(state, germany);
		Assert.Empty(state.Outbox);

		// A division of weight 5 bound for Poland's Gdynia: the squadron is taken out and put under the taker.
		var infantryType = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		infantryType.Stats.Values.Set(CSubUnitType.TransportWeight, CFixedPoint.FromInt(5));
		var division = new CUnit(EUnitKind.Division, Ger) { Id = ++state.LastUnitId, Location = Kiel, SealiftTarget = Gdynia };
		var brigade = new CSubUnit(infantryType) { Id = ++state.LastUnitId, Unit = division };
		brigade.Stats.CopyFrom(infantryType.Stats);
		division.SubUnits.Add(brigade);
		taker.Land.Add(division);
		OpenHOI3.Sim.Agents.CFleetMovers.Gather(state, germany);
		Assert.Collection(state.Outbox,
			command => Assert.IsType<CDetachUnitCommand>(command),
			command => Assert.IsType<CAttachUnitCommand>(command));
	}

	// --- the pride of the fleet ---

	[Fact]
	public void An_AI_country_with_no_pride_names_its_ship_of_the_greatest_hull_the_first_of_equals()
	{
		CGameState state = State(out CCountry germany);
		CSubUnitType Ship(string key, int hull, bool mayBePride)
		{
			var type = new CSubUnitType(key, EUnitBranch.Naval);
			type.Stats.Values.Set(OpenHOI3.Sim.Combat.CNavalBattle.Hull, CFixedPoint.FromInt(hull));
			type.Flags[CPride.CanBePride] = mayBePride;
			return type;
		}
		CSubUnit Add(CUnit fleet, CSubUnitType type)
		{
			var ship = new CSubUnit(type) { Id = ++state.LastUnitId, Unit = fleet };
			ship.Stats.CopyFrom(type.Stats);
			fleet.SubUnits.Add(ship);
			return ship;
		}
		CUnit escorts = Fleet(state, germany, Kiel);
		escorts.SubUnits.Clear();
		Add(escorts, Ship("destroyer", 5, false));
		CUnit line = Fleet(state, germany, Kiel);
		line.SubUnits.Clear();
		Add(line, Ship("heavy_cruiser", 2, true));
		CSubUnit first = Add(line, Ship("battleship", 3, true));
		Add(line, Ship("battleship", 3, true));

		// The destroyer's hull is the greatest but its type may not be one; of the two battleships, the first.
		OpenHOI3.Sim.Agents.CPrideChoice.Choose(state, germany);
		CCommand command = Assert.Single(state.Outbox);
		state.Outbox.Clear();
		command.Execute(state);
		Assert.True(first.IsPride);

		// With a pride it names none.
		OpenHOI3.Sim.Agents.CPrideChoice.Choose(state, germany);
		Assert.Empty(state.Outbox);
	}
}
