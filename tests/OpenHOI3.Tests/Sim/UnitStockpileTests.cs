using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>An enhanced game's stockpile of units, as <c>docs/mechanics/unitstockpile.md</c> has it.</summary>
public class UnitStockpileTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Reb = new("REB");
	private static readonly CCountryTag Pol = new("POL");

	private const int Berlin = 1;
	private const int Kiel = 2;
	private const int Baltic = 3;
	private const int Posen = 4;
	private const int Lodz = 5;

	private static readonly CBuilding NavalBase = new(0, "naval_base", 10, "", CFixedPoint.Zero);
	private static readonly CBuilding AirBase = new(1, "air_base", 10, "", CFixedPoint.Zero);

	private static readonly CBuilding LandDepot = new(3, "ground_depot", 1, "", CFixedPoint.Zero) { Stores = EUnitBranch.Land, Refuses = { "Leader_Brigade" } };
	private static readonly CBuilding AirDepot = new(4, "air_depot", 1, "", CFixedPoint.Zero) { Stores = EUnitBranch.Air };
	private static readonly CBuilding NavalDepot = new(5, "naval_depot", 1, "", CFixedPoint.Zero) { Stores = EUnitBranch.Naval };

	private static CSubUnitType Type(string key, EUnitBranch branch, int strength, int men)
	{
		var type = new CSubUnitType(key, branch);
		type.Stats.Values.Set(CSubUnitStats.BuildCostIc, CFixedPoint.FromInt(2));
		type.Stats.Values.Set(CSubUnitStats.BuildCostManpower, CFixedPoint.FromInt(men));
		type.Stats.Values.Set(CSubUnitStats.RepairCostMultiplier, CFixedPoint.Parse("0.5"));
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(strength));
		return type;
	}

	private static readonly CSubUnitType Infantry = Type("infantry_brigade", EUnitBranch.Land, 30, 3);
	private static readonly CSubUnitType Artillery = Type("artillery_brigade", EUnitBranch.Land, 30, 1);
	private static readonly CSubUnitType Carrier = Type("carrier", EUnitBranch.Naval, 100, 4);
	private static readonly CSubUnitType Fighter = Type("interceptor", EUnitBranch.Air, 100, 2);

	/// <summary>
	/// Berlin with an air base, Kiel with a port, Posen between Berlin and Lodz, all of them German; depots for land units in Berlin
	/// and Lodz, for aircraft in Berlin, for ships in Kiel.
	/// </summary>
	private static CGameState State(bool enhanced = true)
	{
		var berlin = new CProvince(Berlin, "Berlin", isSea: false) { Owner = Ger, Controller = Ger, Neighbours = new[] { Kiel, Posen } };
		berlin.SetBuildingLevel(AirBase, CFixedPoint.FromInt(2));
		var kiel = new CProvince(Kiel, "Kiel", isSea: false) { Owner = Ger, Controller = Ger, Neighbours = new[] { Berlin, Baltic } };
		kiel.SetBuildingLevel(NavalBase, CFixedPoint.FromInt(4));
		var baltic = new CProvince(Baltic, "Baltic", isSea: true) { Neighbours = new[] { Kiel } };
		var posen = new CProvince(Posen, "Posen", isSea: false) { Owner = Ger, Controller = Ger, Neighbours = new[] { Berlin, Lodz } };
		var lodz = new CProvince(Lodz, "Lodz", isSea: false) { Owner = Ger, Controller = Ger, Neighbours = new[] { Posen } };
		TestRoads.Pave(new[] { berlin, kiel, baltic, posen, lodz });
		var defines = new CDefines();
		defines.Set(CManpower.MilitarySection, CUnitAvailability.BrigadesInDivision, CFixedPoint.FromInt(4));
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), berlin, kiel, baltic, posen, lodz },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = Berlin, Manpower = CFixedPoint.FromInt(100) },
				new CCountry { Tag = Reb, Name = "Rebels", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
			},
			buildings: new[] { NavalBase, AirBase, TestRoads.Infra, LandDepot, AirDepot, NavalDepot }, defines: defines)
		{
			SubUnitTypes = new[] { Infantry, Artillery, Carrier, Fighter }.ToDictionary(type => type.Key),
		};
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		berlin.SetBuildingLevel(LandDepot, CFixedPoint.One);
		berlin.SetBuildingLevel(AirDepot, CFixedPoint.One);
		lodz.SetBuildingLevel(LandDepot, CFixedPoint.One);
		kiel.SetBuildingLevel(NavalDepot, CFixedPoint.One);
		CUnitDepots.Enter(state);
		return state;
	}

	private static CUnit Unit(CGameState state, EUnitKind kind, int province, params CSubUnitType[] types) => Unit(state, Ger, kind, province, types);

	private static CUnit Unit(CGameState state, CCountryTag owner, EUnitKind kind, int province, params CSubUnitType[] types)
	{
		int id = ++state.LastUnitId;
		var unit = new CUnit(kind, owner) { Id = id, Location = province, Name = $"{kind} {id}" };
		if (kind is EUnitKind.Navy or EUnitKind.Air)
		{
			unit.Base = province;
		}
		foreach (CSubUnitType type in types)
		{
			int brigade = ++state.LastUnitId;
			unit.SubUnits.Add(new CSubUnit(type)
			{
				Id = brigade, Unit = unit, Name = $"{type.Key} {brigade}", Strength = type.Stats[CSubUnitType.MaxStrength],
			});
		}
		state.Country(owner)!.Units.Add(unit);
		state.ForgetPositions();
		return unit;
	}

	private static EStockpileRefusal WhyNot(CGameState state, CUnit unit)
	{
		return CUnitStockpile.WhyNot(unit, state);
	}

	/// <summary>The command given as a recording plays it back: written out and read again first.</summary>
	private static bool Run(CGameState state, CCommand given)
	{
		using var buffer = new MemoryStream();
		using (var writer = new Utf8JsonWriter(buffer))
		{
			CCommandCodec.Write(writer, given);
		}
		using JsonDocument document = JsonDocument.Parse(buffer.ToArray());
		CCommand command = CCommandCodec.Read(document.RootElement, state);
		if (!command.MayExecute(state))
		{
			return false;
		}
		command.Execute(state);
		return true;
	}

	// ---- what may be stored

	[Fact]
	public void A_unit_is_stored_only_where_its_country_has_a_depot_for_its_service()
	{
		CGameState state = State();
		Assert.Equal(EStockpileRefusal.None, WhyNot(state, Unit(state, EUnitKind.Division, Berlin, Infantry)));
		Assert.Equal(EStockpileRefusal.None, WhyNot(state, Unit(state, EUnitKind.Navy, Kiel, Carrier)));
		Assert.Equal(EStockpileRefusal.None, WhyNot(state, Unit(state, EUnitKind.Air, Berlin, Fighter)));
		Assert.Equal(EStockpileRefusal.Place, WhyNot(state, Unit(state, EUnitKind.Division, Kiel, Infantry)));    // a depot for ships
		Assert.Equal(EStockpileRefusal.Place, WhyNot(state, Unit(state, EUnitKind.Division, Posen, Infantry)));
		Assert.Equal(EStockpileRefusal.Place, WhyNot(state, Unit(state, EUnitKind.Navy, Baltic, Carrier)));       // at sea
		CUnit away = Unit(state, EUnitKind.Air, Berlin, Fighter);
		away.Base = Posen;
		Assert.Equal(EStockpileRefusal.Place, WhyNot(state, away));                                               // over another's base
	}

	[Fact]
	public void A_depot_cut_off_from_the_capital_still_stores_and_gives_out()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		Unit(state, Reb, EUnitKind.Division, Posen, Infantry);
		CUnit division = Unit(state, EUnitKind.Division, Lodz, Infantry);
		Assert.True(Run(state, new CStoreUnitsCommand(Ger, new[] { division.Id })));
		Assert.Equal(Lodz, germany.StoredUnits[0].Location);
		Assert.True(Run(state, new CTakeStoredUnitsCommand(Ger, new[] { germany.StoredUnits[0].Id }, asDivision: false)));
		Assert.Equal(Lodz, germany.Units[^1].Location);
	}

	[Fact]
	public void A_unit_that_only_waits_to_attack_again_is_stored_and_one_fighting_is_not()
	{
		CGameState state = State();
		CUnit division = Unit(state, EUnitKind.Division, Berlin, Infantry);
		division.AttackDelay = CFixedPoint.FromInt(200);                        // just come by strategic redeployment
		division.SubUnits[0].Organisation = CFixedPoint.Zero;
		Assert.Equal(EStockpileRefusal.None, WhyNot(state, division));

		division.IsRetreating = true;
		Assert.Equal(EStockpileRefusal.Fighting, WhyNot(state, division));
	}

	[Fact]
	public void A_fleet_or_an_air_unit_with_troops_aboard_is_not_stored_and_neither_are_the_troops()
	{
		CGameState state = State();
		CUnit fleet = Unit(state, EUnitKind.Navy, Kiel, Carrier, Carrier), planes = Unit(state, EUnitKind.Air, Berlin, Fighter);
		CUnit marines = Unit(state, EUnitKind.Division, Kiel, Infantry), paratroopers = Unit(state, EUnitKind.Division, Berlin, Infantry);
		marines.Transport = fleet;
		fleet.Passengers.Add(marines);
		paratroopers.Plane = planes;
		planes.Passengers.Add(paratroopers);
		foreach (CUnit carrying in new[] { fleet, planes })
		{
			Assert.Equal(EStockpileRefusal.Carrying, WhyNot(state, carrying));
			Assert.Equal(EStockpileRefusal.Aboard, WhyNot(state, carrying.Passengers[0]));
			Assert.False(new CStoreUnitsCommand(Ger, new[] { carrying.Id, carrying.Passengers[0].Id }).MayExecute(state));
		}
		marines.Transport = null;
		fleet.Passengers.Clear();
		Assert.Equal(EStockpileRefusal.None, WhyNot(state, fleet));
	}

	[Fact]
	public void A_unit_with_a_brigade_the_depots_refuse_is_stored_only_once_it_is_split()
	{
		CGameState state = State();
		CSubUnitType leader = Type("leader_brigade", EUnitBranch.Land, 1, 1);
		CUnit corps = Unit(state, EUnitKind.Corps, Berlin, Infantry, leader), alone = Unit(state, EUnitKind.Division, Berlin, leader);
		Assert.Equal(EStockpileRefusal.Type, WhyNot(state, corps));
		Assert.Equal(EStockpileRefusal.Type, WhyNot(state, alone));
		Assert.False(new CStoreUnitsCommand(Ger, new[] { corps.Id, alone.Id }).MayExecute(state));

		CUnitSplit.BreakUp(state, state.Country(Ger)!, corps);
		Assert.Equal(EStockpileRefusal.None, WhyNot(state, corps));
		Assert.Equal(EStockpileRefusal.Type, WhyNot(state, state.Country(Ger)!.Units[^1]));
	}

	[Fact]
	public void A_headquarters_keeps_its_level_and_name_and_what_it_commanded_goes_to_the_one_above()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit theatre = Unit(state, EUnitKind.Theatre, Berlin, Infantry);
		Assert.Equal(EStockpileRefusal.Theatre, WhyNot(state, theatre));
		CUnit army = Unit(state, EUnitKind.Army, Berlin, Infantry), corps = Unit(state, EUnitKind.Corps, Berlin, Artillery, Infantry, Infantry);
		CUnit division = Unit(state, EUnitKind.Division, Posen, Infantry);
		corps.Name = "East Anglia Area";
		CTheatres.Attach(germany, corps, army);
		CTheatres.Attach(germany, division, corps);

		Assert.True(Run(state, new CStoreUnitsCommand(Ger, new[] { corps.Id })));
		Assert.Same(army, division.Parent);
		Assert.Equal(new[] { division }, army.Children);
		Assert.Equal(new[] { EUnitKind.Corps, EUnitKind.Division, EUnitKind.Division }, germany.StoredUnits.Select(unit => unit.Kind));
		Assert.Equal("East Anglia Area", germany.StoredUnits[0].Name);

		// Chosen last it still leads; alone it is a headquarters of one brigade.
		int[] order = { germany.StoredUnits[1].Id, germany.StoredUnits[0].Id };
		Assert.True(Run(state, new CTakeStoredUnitsCommand(Ger, order, asDivision: true)));
		CUnit back = germany.Units[^1];
		Assert.Equal((EUnitKind.Corps, "East Anglia Area", Berlin), (back.Kind, back.Name, back.Location));
		Assert.Equal(new[] { Artillery, Infantry }, back.SubUnits.Select(brigade => brigade.Type));
		Assert.All(back.SubUnits, brigade => Assert.Same(back, brigade.Unit));

		// Two of them are never one unit.
		germany.StoredUnits.Clear();
		CUnitStockpile.Store(state, germany, back);
		CUnitStockpile.Store(state, germany, army);
		Assert.False(CUnitStockpile.MayFormDivision(state, germany, germany.StoredUnits));
		Assert.True(CUnitStockpile.MayTakeOut(state, germany, germany.StoredUnits));
		Assert.Null(division.Parent);                                           // nothing above the army
		Assert.Contains(division, germany.Units);
	}

	[Fact]
	public void The_depots_of_the_mods_file_stand_as_a_game_starts_and_come_to_a_save_that_has_none()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		LandDepotOf(state).Stands.Clear();
		try
		{
			LandDepotOf(state).Stands.AddRange(new[] { (Ger, Posen), (Pol, Lodz), (Ger, Baltic), (Ger, 99) });
			CUnitDepots.Enter(state);
			Assert.False(CUnitDepots.MayUse(state, germany, Posen, EUnitBranch.Land));      // it has depots on record

			foreach (int province in new[] { Berlin, Kiel, Lodz })
			{
				foreach (CBuilding depot in new[] { LandDepot, AirDepot, NavalDepot })
				{
					state.Province(province).SetBuildingLevel(depot, CFixedPoint.Zero);
				}
			}
			state.UnitDepots.Clear();
			CUnitDepots.Enter(state);
			Assert.Equal(new[] { (Posen, Ger) }, state.UnitDepots.Select(entry => (entry.Key, entry.Value)));      // Lodz is not Poland's
			Assert.True(CUnitDepots.MayUse(state, germany, Posen, EUnitBranch.Land));
		}
		finally
		{
			LandDepotOf(state).Stands.Clear();
		}
	}

	private static CBuilding LandDepotOf(CGameState state) => state.Buildings.First(building => building == LandDepot);

	[Fact]
	public void The_original_game_has_no_stockpile_of_units()
	{
		CGameState state = State(enhanced: false);
		CUnit division = Unit(state, EUnitKind.Division, Berlin, Infantry);
		Assert.False(new CStoreUnitsCommand(Ger, new[] { division.Id }).MayExecute(state));
	}

	// ---- storing

	[Fact]
	public void A_division_is_stored_as_its_brigades_and_its_men_go_home()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit division = Unit(state, EUnitKind.Division, Berlin, Infantry, Artillery);
		CUnit cutOff = Unit(state, EUnitKind.Navy, Baltic, Carrier);
		division.SubUnits[0].Strength = CFixedPoint.FromInt(20);
		CSubUnit[] brigades = division.SubUnits.ToArray();

		Assert.True(Run(state, new CStoreUnitsCommand(Ger, new[] { division.Id, cutOff.Id })));

		Assert.True(division.IsRemoved);
		Assert.Equal(new[] { cutOff }, germany.Units);                 // the one that may not go stays
		Assert.Equal(CFixedPoint.FromInt(103), germany.Manpower);      // 3 x 20/30, and 1
		Assert.Equal(brigades, germany.StoredUnits.Select(unit => Assert.Single(unit.SubUnits)));
		Assert.All(germany.StoredUnits, unit => Assert.Same(unit, unit.SubUnits[0].Unit));
		Assert.Equal(CFixedPoint.FromInt(20), brigades[0].Strength);
		Assert.Empty(state.SunkShips);
	}

	[Fact]
	public void A_carrier_is_stored_only_with_no_air_group_aboard_and_does_not_count_as_sunk()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit fleet = Unit(state, EUnitKind.Navy, Kiel, Carrier);
		CUnit group = Unit(state, EUnitKind.Air, Kiel, Fighter);
		group.CarriedBy = fleet.SubUnits[0];
		fleet.SubUnits[0].Carried.Add(group);

		// Not even where there is a depot for aircraft too, and one of two carriers with a group is enough.
		Assert.Equal(EStockpileRefusal.AirGroups, WhyNot(state, fleet));
		state.Province(Kiel).SetBuildingLevel(AirDepot, CFixedPoint.One);
		CUnitDepots.Changed(state, state.Province(Kiel));
		Assert.Equal(EStockpileRefusal.AirGroups, WhyNot(state, fleet));
		Assert.False(new CStoreUnitsCommand(Ger, new[] { fleet.Id }).MayExecute(state));

		// The group itself may go into that depot, and then she may into hers.
		Assert.True(Run(state, new CStoreUnitsCommand(Ger, new[] { group.Id })));
		Assert.Empty(fleet.SubUnits[0].Carried);
		Assert.True(Run(state, new CStoreUnitsCommand(Ger, new[] { fleet.Id })));
		Assert.Empty(germany.Units);
		Assert.Empty(state.SunkShips);
		Assert.Equal(new[] { EUnitKind.Air, EUnitKind.Navy }, germany.StoredUnits.Select(unit => unit.Kind));
	}

	// ---- the months

	[Fact]
	public void A_month_takes_two_of_experience_and_a_twenty_fifth_of_the_strength_down_to_half()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit division = Unit(state, EUnitKind.Division, Berlin, Infantry, Artillery);
		CSubUnit infantry = division.SubUnits[0];
		CSubUnit artillery = division.SubUnits[1];
		infantry.Experience = CFixedPoint.FromInt(5);
		artillery.Strength = CFixedPoint.FromInt(9);                   // under the half already
		CUnitStockpile.Store(state, germany, division);

		CUnitStockpile.RunMonthly(state);
		Assert.Equal(CFixedPoint.Parse("28.8"), infantry.Strength);
		Assert.Equal(CFixedPoint.FromInt(3), infantry.Experience);
		Assert.Equal(CFixedPoint.FromInt(9), artillery.Strength);

		for (int month = 0; month < 24; month++)
		{
			CUnitStockpile.RunMonthly(state);
		}
		Assert.Equal(CFixedPoint.FromInt(15), infantry.Strength);
		Assert.Equal(CFixedPoint.Zero, infantry.Experience);
	}

	[Fact]
	public void Stored_brigades_come_out_in_their_depots_province_as_one_division_or_each_alone()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Division, Berlin, Infantry, Artillery, Infantry));
		int[] ids = germany.StoredUnits.Select(unit => unit.Id).ToArray();
		Assert.True(CUnitAvailability.MostBrigades(state, germany) >= 2);

		Assert.True(Run(state, new CTakeStoredUnitsCommand(Ger, new[] { ids[1], ids[0] }, asDivision: true)));
		Assert.False(new CTakeStoredUnitsCommand(Ger, new[] { ids[0] }, asDivision: false).MayExecute(state));     // out already
		Assert.False(new CTakeStoredUnitsCommand(Ger, new[] { ids[2] }, asDivision: true).MayExecute(state));      // one is no division
		CUnit division = Assert.Single(germany.Units);
		Assert.Equal(new[] { Artillery, Infantry }, division.SubUnits.Select(brigade => brigade.Type));
		Assert.All(division.SubUnits, brigade =>
		{
			Assert.Same(division, brigade.Unit);
			Assert.Equal(CFixedPoint.FromInt(30), brigade.Strength);
			Assert.Equal(CFixedPoint.Zero, brigade.Equipment);
		});
		Assert.Equal(Berlin, division.Location);
		Assert.Contains(division, state.UnitsIn(Berlin));

		Assert.True(Run(state, new CTakeStoredUnitsCommand(Ger, new[] { ids[2] }, asDivision: false)));
		Assert.Empty(germany.StoredUnits);
		Assert.Empty(germany.Deployments);
		Assert.Equal(germany.Units[1].SubUnits[0].Name, germany.Units[1].Name);
	}

	/// <summary>Not after its first brigade: BlackICE's lists begin with a headquarters, whose type has no name for a division.</summary>
	[Fact]
	public void A_division_from_the_stockpile_is_named_after_its_widest_brigade()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CSubUnitType staff = Type("staff", EUnitBranch.Land, 4, 1), line = Type("line", EUnitBranch.Land, 30, 3);
		staff.Stats.Values.Set(CSubUnitType.CombatWidth, CFixedPoint.Parse("0.1"));
		line.Stats.Values.Set(CSubUnitType.CombatWidth, CFixedPoint.One);
		germany.UnitNames["staff"] = new List<string> { "Staff" };
		germany.UnitNames["line"] = new List<string> { "1. Line" };
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Division, Berlin, staff, line));
		CUnitStockpile.TakeOut(state, germany, germany.StoredUnits.ToList(), asDivision: true);
		Assert.Equal("1. Line", Assert.Single(germany.Units).Name);
	}

	[Fact]
	public void Units_of_two_depots_do_not_come_out_together_and_a_wing_needs_its_base()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Division, Berlin, Infantry));
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Division, Lodz, Infantry));
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Air, Berlin, Fighter));
		int[] ids = germany.StoredUnits.Select(unit => unit.Id).ToArray();
		Assert.False(new CTakeStoredUnitsCommand(Ger, new[] { ids[0], ids[1] }, asDivision: true).MayExecute(state));
		Assert.False(new CTakeStoredUnitsCommand(Ger, new[] { ids[0], ids[2] }, asDivision: false).MayExecute(state));
		state.Province(Berlin).SetBuildingCurrentLevel(AirBase, CFixedPoint.Zero);
		Assert.False(new CTakeStoredUnitsCommand(Ger, new[] { ids[2] }, asDivision: false).MayExecute(state));
		state.Province(Berlin).SetBuildingCurrentLevel(AirBase, CFixedPoint.One);
		Assert.True(Run(state, new CTakeStoredUnitsCommand(Ger, new[] { ids[2] }, asDivision: false)));
		Assert.Equal((Berlin, Berlin), (germany.Units[0].Location, germany.Units[0].Base));
	}

	// ---- the depot's province changing hands

	[Fact]
	public void An_enemy_taking_the_province_destroys_what_is_stored_there_and_has_no_use_of_the_depot()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		state.Played.Add(Ger);
		var told = new List<OpenHOI3.Sim.Agreements.CPactMessage>();
		state.PactMessaged += told.Add;
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Division, Lodz, Infantry, Artillery));
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Division, Berlin, Infantry));

		CProvinceHands.SetController(state, state.Province(Lodz), Reb, consequences: true);

		Assert.Equal(Berlin, Assert.Single(germany.StoredUnits).Location);
		OpenHOI3.Sim.Agreements.CPactMessage message = Assert.Single(told, each => each.We == CUnitDepots.LostMessage);
		Assert.Equal((Ger, Lodz), (message.Told!.Value, message.Province));
		Assert.Contains(("NUM", "2"), message.Values);
		Assert.False(CUnitDepots.MayUse(state, state.Country(Reb)!, Lodz, EUnitBranch.Land));
		Assert.False(CUnitDepots.MayUse(state, germany, Lodz, EUnitBranch.Land));

		// Owning the land makes it no depot of the taker's either; back in the hands of its country it serves again, empty.
		state.Province(Lodz).Owner = Reb;
		CUnitDepots.Enter(state);
		Assert.False(CUnitDepots.MayUse(state, state.Country(Reb)!, Lodz, EUnitBranch.Land));
		CProvinceHands.SetController(state, state.Province(Lodz), Ger, consequences: true);
		Assert.True(CUnitDepots.MayUse(state, germany, Lodz, EUnitBranch.Land));
	}

	[Fact]
	public void Handed_over_without_a_war_the_units_go_to_another_depot_or_wait()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Division, Lodz, Infantry));
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Navy, Kiel, Carrier));
		CProvinceHands.SetController(state, state.Province(Lodz), Pol, consequences: true, peaceful: true);
		CProvinceHands.SetController(state, state.Province(Kiel), Pol, consequences: true, peaceful: true);
		Assert.Equal(new[] { Berlin, Kiel }, germany.StoredUnits.Select(unit => unit.Location));
		Assert.False(CUnitStockpile.MayTakeOut(state, germany, new[] { germany.StoredUnits[1] }));
	}

	[Fact]
	public void Units_stored_before_there_were_depots_go_to_the_first_one_an_effect_gives()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Division, Lodz, Infantry));
		germany.StoredUnits[0].Location = 0;
		Assert.False(CUnitStockpile.MayTakeOut(state, germany, germany.StoredUnits));
		state.Province(Posen).SetBuildingLevel(LandDepot, CFixedPoint.One);
		CUnitDepots.Changed(state, state.Province(Posen));
		Assert.Equal(Berlin, germany.StoredUnits[0].Location);

		// One taken away gives its units to the next.
		state.Province(Berlin).SetBuildingLevel(LandDepot, CFixedPoint.Zero);
		CUnitDepots.Changed(state, state.Province(Berlin));
		Assert.Equal(Posen, germany.StoredUnits[0].Location);
		Assert.True(CUnitDepots.MayUse(state, germany, Berlin, EUnitBranch.Air));
	}

	[Fact]
	public void Ships_and_more_brigades_than_a_division_holds_make_no_division()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		int most = CUnitAvailability.MostBrigades(state, germany);
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Division, Berlin, Enumerable.Repeat(Infantry, most + 1).ToArray()));
		Assert.False(CUnitStockpile.MayFormDivision(state, germany, germany.StoredUnits));
		Assert.True(CUnitStockpile.MayFormDivision(state, germany, germany.StoredUnits.Take(most).ToList()));
		germany.StoredUnits.Clear();
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Navy, Kiel, Carrier, Carrier));
		Assert.False(CUnitStockpile.MayFormDivision(state, germany, germany.StoredUnits));
	}

	// ---- refilling

	/// <summary>A brigade deployed again while the pool was empty: its equipment waits for all its men.</summary>
	private static CUnit Redeployed(CGameState state, int equipment)
	{
		CCountry germany = state.Country(Ger)!;
		CUnit division = Unit(state, EUnitKind.Division, Berlin, Infantry);
		division.SubUnits[0].Strength = CFixedPoint.FromInt(equipment);
		division.SubUnits[0].Experience = CFixedPoint.FromInt(10);
		CUnitStockpile.Store(state, germany, division);
		CFixedPoint pool = germany.Manpower;
		germany.Manpower = CFixedPoint.Zero;
		CUnitStockpile.TakeOut(state, germany, germany.StoredUnits.ToList(), asDivision: false);
		germany.Manpower = pool;
		return germany.Units[^1];
	}

	[Fact]
	public void Its_own_equipment_is_manned_with_no_IC_and_keeps_its_experience()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CSubUnit brigade = Redeployed(state, 20).SubUnits[0];
		CFixedPoint men = germany.Manpower;

		// Nothing is given, and nothing is asked for, while the equipment lasts.
		CFixedPoint spent = CReinforcement.Run(state, germany, CFixedPoint.Zero, apply: true);
		Assert.Equal(CFixedPoint.Zero, spent);
		Assert.Equal(CFixedPoint.Zero, germany.ReinforcementCost);
		Assert.Equal(CFixedPoint.Zero, CReinforcement.DailyCost(state, germany, brigade.Unit!, brigade, new CBaseCrowding(state)));
		Assert.True(brigade.Strength > CFixedPoint.Zero);
		Assert.True(germany.Manpower < men);
		Assert.Equal(CFixedPoint.FromInt(20), brigade.Strength + brigade.Equipment);
		Assert.Equal(CFixedPoint.FromInt(10), brigade.Experience);

		for (int day = 0; day < 100; day++)
		{
			CReinforcement.Run(state, germany, CFixedPoint.Zero, apply: true);
		}
		Assert.Equal(CFixedPoint.FromInt(20), brigade.Strength);
		Assert.Equal(CFixedPoint.Zero, brigade.Equipment);
		// The men were those of two thirds of a brigade, but for what the thousandths drop.
		Assert.InRange((men - germany.Manpower).Raw, 1_900, 2_000);

		// The rest is new equipment: paid for, and it waters the experience down.
		Assert.True(germany.ReinforcementCost > CFixedPoint.Zero);
		Assert.Equal(germany.ReinforcementCost, CReinforcement.DailyCost(state, germany, brigade.Unit!, brigade, new CBaseCrowding(state)));
		Assert.True(CReinforcement.Run(state, germany, CFixedPoint.FromInt(10), apply: true) > CFixedPoint.Zero);
		Assert.True(brigade.Strength > CFixedPoint.FromInt(20));
		Assert.True(brigade.Experience < CFixedPoint.FromInt(10));
	}

	[Fact]
	public void A_wing_at_a_crowded_base_is_manned_though_a_day_of_it_takes_less_than_a_thousandth_of_men()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CSubUnitType few = Type("multi_role", EUnitBranch.Air, 100, 0);
		few.Stats.Values.Set(CSubUnitStats.BuildCostManpower, CFixedPoint.Parse("0.1"));
		Unit(state, EUnitKind.Air, Berlin, Fighter, Fighter, Fighter, Fighter);
		CUnit damaged = Unit(state, EUnitKind.Air, Berlin, few);
		damaged.SubUnits[0].Strength = CFixedPoint.FromInt(50);
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Air, Berlin, few));
		CFixedPoint men = germany.Manpower;
		germany.Manpower = CFixedPoint.Zero;
		CUnitStockpile.TakeOut(state, germany, germany.StoredUnits.ToList(), asDivision: false);
		CUnit wing = germany.Units[^1];
		germany.Manpower = men;

		for (int day = 0; day < 300; day++)
		{
			CReinforcement.Run(state, germany, CFixedPoint.FromInt(10), apply: true);
		}

		// The original's own rule leaves the damaged one as it is.
		Assert.Equal(CFixedPoint.FromInt(50), damaged.SubUnits[0].Strength);
		Assert.Equal(CFixedPoint.FromInt(100), wing.SubUnits[0].Strength);
		Assert.Equal(CFixedPoint.Zero, wing.SubUnits[0].Equipment);
		Assert.Equal(CFixedPoint.Parse("0.1"), men - germany.Manpower);
	}

	[Fact]
	public void A_division_and_a_wing_are_placed_at_the_strength_they_were_stored_with()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit division = Unit(state, EUnitKind.Division, Berlin, Infantry, Artillery);
		division.SubUnits[1].Strength = CFixedPoint.FromInt(18);
		CFixedPoint before = germany.Manpower;
		CUnitStockpile.Store(state, germany, division);
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Air, Berlin, Fighter));
		Assert.Equal(before + CFixedPoint.Parse("5.6"), germany.Manpower);
		CUnitStockpile.TakeOut(state, germany, germany.StoredUnits.Take(2).ToList(), asDivision: true);
		CUnitStockpile.TakeOut(state, germany, germany.StoredUnits.ToList(), asDivision: false);
		foreach (CUnit unit in germany.Units)
		{
			Assert.All(unit.SubUnits, brigade => Assert.Equal(CFixedPoint.Zero, brigade.Equipment));
			Assert.All(unit.SubUnits, brigade => Assert.Equal(CFixedPoint.Zero, brigade.Organisation));
		}

		// The men that went home are those that came back.
		Assert.Equal(before, germany.Manpower);
		Assert.Equal(new[] { 30, 18, 100 }, germany.Units.SelectMany(unit => unit.SubUnits).Select(brigade => (int)(brigade.Strength.Raw / 1000)));
	}

	[Fact]
	public void With_too_few_men_the_first_brigades_of_a_division_have_them()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Division, Berlin, Infantry, Infantry, Infantry));
		germany.Manpower = CFixedPoint.Parse("4.5");
		CUnitStockpile.TakeOut(state, germany, germany.StoredUnits.ToList(), asDivision: true);
		CUnit division = germany.Units[0];
		Assert.Equal(new long[] { 30_000, 15_000, 0 }, division.SubUnits.Select(brigade => brigade.Strength.Raw));
		Assert.Equal(new long[] { 0, 15_000, 30_000 }, division.SubUnits.Select(brigade => brigade.Equipment.Raw));
		Assert.Equal(CFixedPoint.Zero, germany.Manpower);
	}

	[Theory]
	[InlineData("50", "60", "0", "47.6")]
	[InlineData("1.2", "30", "30", "0")]
	[InlineData("0", "0", "60", "0")]
	public void A_ship_is_placed_at_the_strength_it_was_stored_with_as_far_as_the_pool_has_a_crew(string pool, string strength,
		string equipment, string left)
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit fleet = Unit(state, EUnitKind.Navy, Kiel, Carrier);
		fleet.SubUnits[0].Strength = CFixedPoint.FromInt(60);
		CUnitStockpile.Store(state, germany, fleet);
		germany.Manpower = CFixedPoint.Parse(pool);
		CUnitStockpile.TakeOut(state, germany, germany.StoredUnits.ToList(), asDivision: false);
		CUnit ship = germany.Units[0];
		Assert.Equal(CFixedPoint.Parse(strength), ship.SubUnits[0].Strength);
		Assert.Equal(CFixedPoint.Parse(equipment), ship.SubUnits[0].Equipment);
		Assert.Equal(CFixedPoint.Parse(left), germany.Manpower);
	}

	[Fact]
	public void Stored_again_half_manned_it_gives_back_only_the_men_it_has()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit unit = Redeployed(state, 30);
		CReinforcement.Run(state, germany, CFixedPoint.Zero, apply: true);
		CFixedPoint men = germany.Manpower;
		CFixedPoint held = CUnitStockpile.Men(unit.SubUnits[0]);
		CUnitStockpile.Store(state, germany, unit);
		Assert.Equal(men + held, germany.Manpower);
		Assert.Equal(CFixedPoint.FromInt(30), germany.StoredUnits[0].SubUnits[0].Strength);
		Assert.Equal(CFixedPoint.Zero, germany.StoredUnits[0].SubUnits[0].Equipment);
	}

	// ---- scripts

	[Fact]
	public void A_script_finds_a_stored_brigade_by_its_name_and_takes_it_out()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit division = Unit(state, EUnitKind.Division, Berlin, Infantry, Artillery);
		string infantry = division.SubUnits[0].Name;
		string artillery = division.SubUnits[1].Name;
		CUnitStockpile.Store(state, germany, division);
		Assert.True(CRemoveBrigade.Exists(germany, infantry));
		Assert.False(CRemoveBrigade.Exists(germany, "no such brigade"));

		CRemoveBrigade.Run(state, germany, infantry);
		Assert.False(CRemoveBrigade.Exists(germany, infantry));
		Assert.Equal(artillery, Assert.Single(germany.StoredUnits).SubUnits[0].Name);
	}

	// ---- the save

	[Fact]
	public void The_stockpile_and_what_is_left_of_a_brigades_equipment_are_saved_and_read_back()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		Redeployed(state, 20);
		CUnit division = Unit(state, EUnitKind.Division, Berlin, Infantry, Artillery);
		division.SubUnits[0].Experience = CFixedPoint.Parse("7.5");
		CUnitStockpile.Store(state, germany, division);
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Navy, Kiel, Carrier));
		CUnitStockpile.Store(state, germany, Unit(state, EUnitKind.Corps, Berlin, Infantry));
		string text = CSaveWriter.Write(state);
		Assert.Contains($"{CSaveUnitStockpile.Key}=\r\n{{\r\n\ttag=\"GER\"\r\n\tdivision=", text);
		Assert.Contains($"{CSaveUnitStockpile.EquipmentKey}=20.000", text);

		CGameState loaded = State();
		var report = new CSaveReport();
		var units = new CSaveUnitReader(loaded, new CSaveIds(), report);
		ClausewitzNode root = ClausewitzParser.Parse(text);
		loaded.UnitDepots.Clear();
		CSaveUnitDepots.Read(loaded, root.Get(CSaveUnitDepots.Key)!, report);
		Assert.Equal(state.UnitDepots, loaded.UnitDepots);
		CSaveUnitStockpile.Read(loaded, root.Get(CSaveUnitStockpile.Key)!, units, report);
		CCountry again = loaded.Country(Ger)!;
		CUnit onTheMap = units.Read(root.Get("GER")!.Get("division")!, EUnitKind.Division, again, parent: null, carriedBy: null)!;
		units.Finish();
		Assert.Empty(report.Lines());
		Assert.Equal(germany.StoredUnits.Select(unit => (unit.Kind, unit.SubUnits[0].Name, unit.SubUnits[0].Type.Key, unit.SubUnits[0].Strength,
				unit.SubUnits[0].Experience, unit.Location, unit.Name)),
			again.StoredUnits.Select(unit => (unit.Kind, unit.SubUnits[0].Name, unit.SubUnits[0].Type.Key, unit.SubUnits[0].Strength,
				unit.SubUnits[0].Experience, unit.Location, unit.Name)));
		Assert.Equal(CFixedPoint.FromInt(20), onTheMap.SubUnits[0].Equipment);
	}
}
