using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Events;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Units;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>What the stockpile's window lists and orders, and what the button that sends units to it says (<c>docs/mechanics/unitstockpile.md</c>, section 10).</summary>
public class StockpileScreenTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static readonly Dictionary<string, string> Texts = new()
	{
		["tank"] = "Infantry Tank",
		["gun"] = "Medium Artillery",
		["submarine"] = "Submarine",
		["OPENHOI_STOCKPILE_LAND"] = "Ground units ($NUM$)",
		["OPENHOI_STOCKPILE_UNIT"] = "$NAME$, $TYPE$: $STRENGTH$, $EXPERIENCE$",
		["OPENHOI_STOCKPILE_ADD_TIP"] = "Click to add it.",
		["OPENHOI_STOCKPILE_AS_DIVISION_TIP"] = "2 to $MAX$",
		["OPENHOI_STOCKPILE_NOT_TYPE"] = "Not with $BRIGADE$.",
		["OPENHOI_STOCKPILE_NOT_PLACE"] = "Go to $DEPOTS$.",
		["OPENHOI_STOCKPILE_LOSS"] = "$STRENGTH$% and $EXPERIENCE$",
		["ground_depot"] = "The ground depot",
		["OPENHOI_STOCKPILE_DEPOT_OF"] = "$DEPOT$\nof $COUNTRY$",
		["OPENHOI_STOCKPILE_DEPOT_COUNT"] = "$NUM$ here",
		["OPENHOI_STOCKPILE_DEPOT_LINE"] = "$DEPOT$: $NUM$",
		["OPENHOI_STOCKPILE_DEPOT_LOST"] = "$DEPOT$ held by $COUNTRY$",
		["GUIDE"] = "Depots: $OPENHOI_STOCKPILE_DEPOTS$; $OPENHOI_STOCKPILE_LOSS$",
		["RAIDED"] = "Hit:\n$OPENHOI_STOCKPILE_RAID$",
		["OPENHOI_STOCKPILE_RAID_PLACE"] = "$DEPOT$ by $COUNTRY$:",
		["OPENHOI_STOCKPILE_RAID_SHIP"] = "$NAME$ ($TYPE$) $BEFORE$ to $AFTER$",
		["OPENHOI_STOCKPILE_RAID_SUNK"] = "$NAME$ ($TYPE$) $BEFORE$, sunk",
		["OPENHOI_STOCKPILE_RAID_MORE"] = "and $NUM$ more",
		["OPENHOI_STOCKPILE_SEND_ALL"] = "Send $NUM$ of $ALL$.",
	};

	private static readonly CSubUnitType Tank = Type("tank", EUnitBranch.Land);
	private static readonly CSubUnitType Gun = Type("gun", EUnitBranch.Land);
	private static readonly CSubUnitType Submarine = Type("submarine", EUnitBranch.Naval);

	private static readonly CBuilding Depot = new(3, "ground_depot", 1, "", CFixedPoint.Zero) { Stores = EUnitBranch.Land, Refuses = { "leader_brigade" } };
	private static readonly CBuilding Docks = new(4, "naval_depot", 1, "", CFixedPoint.Zero) { Stores = EUnitBranch.Naval };

	private static string Localise(string key) => Texts.GetValueOrDefault(key, key);

	private static CSubUnitType Type(string key, EUnitBranch branch)
	{
		var type = new CSubUnitType(key, branch);
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(30));
		return type;
	}

	private static CGameState State(int brigades = 3)
	{
		var berlin = new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger };
		var kiel = new CProvince(2, "Kiel", isSea: false) { Owner = Ger, Controller = Ger };
		var posen = new CProvince(3, "Posen", isSea: false) { Owner = Ger, Controller = Ger };
		TestRoads.Pave(new[] { berlin, kiel, posen });
		var defines = new CDefines();
		defines.Set(CManpower.MilitarySection, CUnitAvailability.BrigadesInDivision, CFixedPoint.FromInt(brigades));
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), berlin, kiel, posen },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } }, buildings: new[] { TestRoads.Infra, Depot, Docks }, defines: defines)
		{
			SubUnitTypes = new[] { Tank, Gun, Submarine }.ToDictionary(type => type.Key),
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		berlin.SetBuildingLevel(Depot, CFixedPoint.One);
		kiel.SetBuildingLevel(Depot, CFixedPoint.One);
		kiel.SetBuildingLevel(Docks, CFixedPoint.One);
		CUnitDepots.Enter(state);
		return state;
	}

	private static CUnit Stored(CGameState state, CSubUnitType type, string strength = "30", int depot = 0)
	{
		EUnitKind kind = type.Branch == EUnitBranch.Naval ? EUnitKind.Navy : EUnitKind.Division;
		var unit = new CUnit(kind, Ger) { Id = ++state.LastUnitId, Location = depot != 0 ? depot : kind == EUnitKind.Navy ? 2 : 1 };
		unit.AddSubUnit(new CSubUnit(type) { Id = ++state.LastUnitId, Unit = unit, Name = $"{type.Key} {unit.Id}", Strength = CFixedPoint.Parse(strength) });
		state.Country(Ger)!.StoredUnits.Add(unit);
		return unit;
	}

	[Fact]
	public void The_lists_go_by_category_and_what_is_chosen_moves_to_the_right()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit gun = Stored(state, Gun), tank = Stored(state, Tank), other = Stored(state, Gun);
		Stored(state, Submarine);
		var design = new CStockpileDesign(Localise, state, germany);

		Assert.Equal(new[] { (Tank, 1), (Gun, 2) }, design.Categories());
		Assert.Equal("2 Medium Artillery", CStockpileText.Category(Localise, Gun, 2));
		Assert.Equal("Ground units (3)", CStockpileText.Tab(Localise, "OPENHOI_STOCKPILE_LAND", design.Count(EUnitKind.Division)));
		Assert.Equal(new[] { tank, gun, other }, design.Available());

		design.Choose(Gun);
		Assert.Equal(new[] { gun, other }, design.Available());
		design.Add(other);
		design.Add(other);
		Assert.Equal(new[] { gun }, design.Available());
		Assert.Equal(new[] { other }, design.Chosen());
		Assert.Equal(new[] { (Tank, 1), (Gun, 1) }, design.Categories());
		Assert.Equal("1/3", CStockpileText.Chosen(design));
		design.Choose(Gun);
		Assert.Equal(new[] { tank, gun }, design.Available());

		// Each service has its own choice, and one gone from the stockpile is chosen no longer.
		design.Kind = EUnitKind.Navy;
		Assert.Empty(design.Chosen());
		Assert.Equal("0", CStockpileText.Chosen(design));
		design.Kind = EUnitKind.Division;
		design.Remove(other);
		Assert.Empty(design.Chosen());
		design.Add(gun);
		string before = design.Signature();
		germany.StoredUnits.Remove(gun);
		Assert.NotEqual(before, design.Signature());
		Assert.Empty(design.Chosen());
		Assert.Null(design.Order());
	}

	[Fact]
	public void Each_depot_has_its_own_lists_and_its_own_choice()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit inBerlin = Stored(state, Gun), inKiel = Stored(state, Gun, depot: 2);
		var design = new CStockpileDesign(Localise, state, germany);
		Assert.Equal(new[] { 1, 2 }, design.Depots());
		Assert.Equal(1, design.Depot);
		Assert.Equal("The ground depot\nof Germany\n1 here",
			CStockpileText.DepotSign(Localise, state, germany, state.Province(1), EUnitBranch.Land).Text);
		Assert.Same(CTooltip.Empty, CStockpileText.DepotSign(Localise, state, germany, state.Province(1), EUnitBranch.Naval));
		Assert.Equal("Berlin (1)", CStockpileText.Depot(Localise, state, 1, design.CountIn(1)));
		Assert.Equal(new[] { inBerlin }, design.Available());
		design.Add(inBerlin);
		design.Depot = 2;
		Assert.Equal(new[] { inKiel }, design.Available());
		Assert.Empty(design.Chosen());
		Assert.False(design.MayDeploy);
		design.Depot = 1;
		Assert.Equal(new[] { inBerlin }, design.Chosen());

		// The one with no depot of the country's is listed last, and gives nothing out.
		inKiel.Location = 3;
		design.Depot = 3;
		Assert.Equal(new[] { 1, 2, 3 }, design.Depots());
		design.Add(inKiel);
		Assert.False(design.MayDeploy);
		Assert.EndsWith(CStockpileText.DeployNotKey, CStockpileText.DeployTooltip(Localise, state, design).Text);
		design.Kind = EUnitKind.Air;
		Assert.Empty(design.Depots());
		Assert.Equal(0, design.Depot);
	}

	[Fact]
	public void The_first_depot_with_units_is_shown_until_one_is_pressed_and_stays_when_it_is_emptied()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		var design = new CStockpileDesign(Localise, state, germany);
		Assert.Equal(1, design.Depot);
		CUnit gun = Stored(state, Gun, depot: 2);
		Assert.Equal(2, design.Depot);
		germany.StoredUnits.Remove(gun);
		Stored(state, Gun);
		Assert.Equal(2, design.Depot);
		design.Depot = 1;
		Assert.Equal(1, design.Depot);
	}

	[Fact]
	public void An_events_text_lists_the_depots_and_what_the_months_take()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		Stored(state, Gun);
		state.Province(2).Controller = new CCountryTag("REB");
		string Text() => CEventText.Localise(Localise, state, "GUIDE", CEventScope.Start(Ger));
		Assert.Equal("Depots: OPENHOI_STOCKPILE_DEPOTS_LAND\nBerlin: 1\nKiel held by \n\nOPENHOI_STOCKPILE_DEPOTS_AIR\nOPENHOI_STOCKPILE_DEPOTS_NONE\n\n"
			+ "OPENHOI_STOCKPILE_DEPOTS_NAVAL\nKiel held by ; 4% and 2", Text());
		germany.Variables[CUnitStockpile.StrengthVariable] = CFixedPoint.Zero;
		germany.Variables[CUnitStockpile.ExperienceVariable] = CFixedPoint.Zero;
		Assert.EndsWith("; " + CStockpileText.NoLossKey, Text());
	}

	[Fact]
	public void An_events_text_lists_the_stored_ships_a_port_strike_hit_the_sunk_first_and_then_the_worst()
	{
		CGameState state = State();
		var raid = new CDepotRaid(Ger, 2) { Attackers = { Ger, new CCountryTag("ENG") } };
		CDepotRaidHit Hit(string name, string before, string after)
		{
			CSubUnit ship = Stored(state, Submarine, before).SubUnits[0];
			ship.Name = name;
			var hit = new CDepotRaidHit(ship, ship.Strength) { After = CFixedPoint.Parse(after) };
			raid.Hits.Add(hit);
			return hit;
		}
		string Text() => CEventText.Localise(Localise, state, "RAIDED", CEventScope.Start(Ger));
		Hit("U-1", "30", "29.7");
		Hit("U-2", "15", "10");
		Hit("U-3", "3", "0.05");
		state.DepotRaids.Add(raid);
		// Nothing is told while it goes on.
		Assert.Equal("Hit:\n", Text());
		raid.IsOver = true;
		Assert.Equal("Hit:\nKiel by Germany, ENG:\nU-3 (Submarine) 10.0%, sunk\nU-2 (Submarine) 50.0% to 33.3%\nU-1 (Submarine) 100.0% to 99.0%", Text());
		for (int more = 0; more < CStockpileText.MostShipsNamed; more++)
		{
			Hit("V", "30", "29.9");
		}
		Assert.EndsWith("V (Submarine) 100.0% to 99.6%\nand 3 more", Text());
	}

	[Fact]
	public void Brigades_are_one_division_only_where_wanted_and_no_more_than_it_may_hold()
	{
		CGameState state = State(brigades: 2);
		CCountry germany = state.Country(Ger)!;
		var design = new CStockpileDesign(Localise, state, germany);
		CUnit[] guns = { Stored(state, Gun), Stored(state, Gun), Stored(state, Gun) };

		design.Add(guns[0]);
		Assert.False(design.AsDivision);
		design.Add(guns[1]);
		Assert.True(design.AsDivision);
		design.WantsDivision = false;
		Assert.False(design.AsDivision);
		design.WantsDivision = true;
		design.Add(guns[2]);
		Assert.False(design.MayFormDivision);
		Assert.Equal("2 to 2", CStockpileText.DivisionTooltip(Localise, design).Text);

		Assert.True(design.MayDeploy);
		design.Order()!.Execute(state);
		Assert.Empty(germany.StoredUnits);
		Assert.Equal(new[] { 1, 1, 1 }, germany.Units.Select(unit => unit.Location));
	}

	[Fact]
	public void A_unit_tells_its_strength_and_experience_and_what_a_press_does()
	{
		CGameState state = State();
		CSubUnit gun = Stored(state, Gun, "15.9").SubUnits[0];
		gun.Experience = CFixedPoint.Parse("12.5");
		Assert.Equal("53%", CStockpileText.Strength(gun));
		CTooltip tooltip = CStockpileText.Unit(Localise, _ => null, state, state.Country(Ger)!, gun, CStockpileText.AddTipKey);
		Assert.StartsWith($"{gun.Name}, Medium Artillery: 53%, 12.5", tooltip.Text);
		Assert.EndsWith("\n\nClick to add it.", tooltip.Text);
	}

	[Fact]
	public void The_button_says_why_a_unit_stays_and_how_many_of_several_go()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit division = OnTheMap(state, EUnitKind.Division), theatre = OnTheMap(state, EUnitKind.Theatre);
		var button = new CStockpileSendButton(Localise, state, germany);

		Assert.Equal(new[] { division }, button.Sendable(new[] { theatre, division }));
		Assert.Equal(CStockpileSendButton.SingleTipKey, button.Tooltip(division).Text);
		CUnit fleet = OnTheMap(state, EUnitKind.Navy);
		fleet.Passengers.Add(division);
		Assert.EndsWith("\n\nOPENHOI_STOCKPILE_NOT_CARRYING", button.Tooltip(fleet).Text);
		Assert.Equal(CStockpileSendButton.SingleTipKey + "\n\nOPENHOI_STOCKPILE_NOT_THEATRE", button.Tooltip(theatre).Text);
		CUnit led = OnTheMap(state, EUnitKind.Division);
		led.AddSubUnit(new CSubUnit(new CSubUnitType("leader_brigade", EUnitBranch.Land)) { Id = ++state.LastUnitId, Unit = led, Name = "King George V" });
		Assert.EndsWith("\n\nNot with King George V.", button.Tooltip(led).Text);
		CUnit away = OnTheMap(state, EUnitKind.Division, 3);
		Assert.Equal(CStockpileSendButton.SingleTipKey + "\n\nGo to Berlin, Kiel.", button.Tooltip(away).Text);
		Assert.Equal(CStockpileSendButton.SingleTipKey + "\n\n" + CStockpileSendButton.NoDepotKey, button.Tooltip(OnTheMap(state, EUnitKind.Air)).Text);
		Assert.Equal("Send 1 of 2.\n\n" + CStockpileSendButton.RulesKey, button.Tooltip(new[] { theatre, division }).Text);
		Assert.Equal("Send 1 of 1.", button.Tooltip(new[] { division }).Text);
	}

	[Fact]
	public void A_headquarters_is_listed_with_the_ground_units_by_its_own_name()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit corps = OnTheMap(state, EUnitKind.Corps);
		corps.Name = "East Anglia Area";
		CUnitStockpile.Store(state, germany, corps);
		var design = new CStockpileDesign(Localise, state, germany);
		CUnit stored = Assert.Single(design.Available());
		Assert.Equal("East Anglia Area", CStockpileText.Name(stored.SubUnits[0]));
		Assert.Equal(1, design.CountIn(1));
		Assert.Contains("1 ", CStockpileText.Tab(_ => "$NUM$ ", "", design.Count(EUnitKind.Division)));
	}

	private static CUnit OnTheMap(CGameState state, EUnitKind kind, int province = 1)
	{
		var unit = new CUnit(kind, Ger) { Id = ++state.LastUnitId, Location = province, Base = province };
		unit.AddSubUnit(new CSubUnit(Gun) { Id = ++state.LastUnitId, Unit = unit, Strength = CFixedPoint.FromInt(30) });
		state.Country(Ger)!.Units.Add(unit);
		state.ForgetPositions();
		return unit;
	}
}
