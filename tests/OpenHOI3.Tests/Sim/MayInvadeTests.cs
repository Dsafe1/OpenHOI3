using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Whether the AI may invade an area at all, against <c>docs/mechanics/moving.md</c>, section 16, <i>May invade</i>, on
/// five pieces of land that touch only where said:
///
///     1 London (ENG)     2 Berlin --- 3 Hamburg (GER) --- 5 Paris (FRA)     812 Oslo (GER)     6 Rome (ITA)
///
/// Britain leads the faction keyed <c>allies</c> and France is in it; Germany, a great power, leads <c>axis</c>.
/// </summary>
public class MayInvadeTests
{
	private static readonly CCountryTag Eng = new("ENG");
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Fra = new("FRA");
	private static readonly CCountryTag Ita = new("ITA");

	private const int London = 1;
	private const int Berlin = 2;
	private const int Hamburg = 3;
	private const int Paris = 5;
	private const int Rome = 6;
	private const int Oslo = CInvasionPlanner.BrakedProvince;

	private const string Unlocking = "advanced_invasion_craft";

	private static CProvince Land(int id, CCountryTag owner, params int[] beside)
	{
		return new CProvince(id, id.ToString(), isSea: false)
		{
			Owner = owner, Controller = owner, SeaIndex = -1,
			Edges = beside.Select(to => new CProvinceEdge(to, EProvinceEdgeKind.Plain, 0, CFixedPoint.FromInt(10))).ToArray(),
		};
	}

	private static CSubUnitType AssaultShip(bool active, params string[] usableBy)
	{
		var type = new CSubUnitType(CInvasionPlanner.AssaultShip, EUnitBranch.Naval);
		type.Flags[CUnitAvailability.Active] = active;
		foreach (string tag in usableBy)
		{
			type.UsableBy.Add(tag);
		}
		return type;
	}

	/// <param name="osloHolder">Who holds Oslo.</param>
	/// <param name="atWar">France, Germany's neighbour, at war with Germany.</param>
	private static CGameState State(out CCountry britain, out CCountry germany, out CCountry france, CCountryTag? osloHolder = null,
		bool atWar = false, params CSubUnitType[] types)
	{
		britain = new CCountry { Tag = Eng, Name = "Britain", DefinitionFile = "", Capital = London, Faction = "allies", IsMajor = true, FactionSeat = 1 };
		france = new CCountry { Tag = Fra, Name = "France", DefinitionFile = "", Capital = Paris, Faction = "allies", FactionSeat = 2 };
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = Berlin, Faction = "axis", IsMajor = true };
		var italy = new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Capital = Rome, Faction = "axis" };
		var provinces = new CProvince[Oslo + 1];
		for (int id = 0; id < provinces.Length; id++)
		{
			provinces[id] = new CProvince(id, "", isSea: false) { SeaIndex = -1 };
		}
		provinces[London] = Land(London, Eng);
		provinces[Berlin] = Land(Berlin, Ger, Hamburg);
		provinces[Hamburg] = Land(Hamburg, Ger, Berlin, Paris);
		provinces[Paris] = Land(Paris, Fra, Hamburg);
		provinces[Rome] = Land(Rome, Ita);
		provinces[Oslo] = Land(Oslo, osloHolder ?? Ger);
		var wars = new List<CWar>();
		if (atWar)
		{
			var war = new CWar("war");
			war.Attackers.Add(Ger);
			war.Defenders.Add(Fra);
			wars.Add(war);
		}
		var craft = new CTechnology(Unlocking, 1, new CModifier("")) { ActivatesUnits = new[] { CInvasionPlanner.AssaultShip } };
		var state = new CGameState(new CDate(1941, 6, 1), provinces, new[] { britain, france, germany, italy },
			buildings: CTestRoads.With(), technologies: new[] { craft }, wars: wars)
		{
			MapWidth = 1000,
			MapHeight = 1000,
			SubUnitTypes = types.ToDictionary(type => type.Key, type => type, System.StringComparer.OrdinalIgnoreCase),
		};
		return state.Paved();
	}

	private static CSupplyArea AreaOf(CGameState state, int province) => CSupplyNetworks.Refresh(state).AreaOf(province)!;

	/// <summary>A fleet of one transport, which is what gives a country any lift.</summary>
	private static void Lift(CGameState state, CCountry country, int province)
	{
		var transport = new CSubUnitType("transport_ship", EUnitBranch.Naval);
		transport.Stats.Values.Set(CTransport.TransportCapability, CFixedPoint.FromInt(10));
		var fleet = new CUnit(EUnitKind.Navy, country.Tag) { Id = ++state.LastUnitId, Location = province, Base = province, Name = "fleet" };
		var ship = new CSubUnit(transport) { Id = ++state.LastUnitId, Unit = fleet, Strength = CFixedPoint.FromInt(100), Name = "ship" };
		ship.Stats.CopyFrom(transport.Stats);
		fleet.SubUnits.Add(ship);
		country.Units.Add(fleet);
		state.ForgetPositions();
	}

	[Fact]
	public void The_allies_are_kept_out_of_a_great_powers_capital_area_and_no_other_of_its_areas()
	{
		CGameState state = State(out CCountry britain, out _, out CCountry france, osloHolder: Ger);
		Assert.False(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Berlin)));
		// Hamburg is of Berlin's area: the brake is the area's, not the province's.
		Assert.Same(AreaOf(state, Berlin), AreaOf(state, Hamburg));
		// Italy is no great power, and its capital's area is open.
		Assert.True(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Rome)));
		// Oslo is no capital's area: France may land there.
		france.TotalIc = 60;
		Lift(state, france, Paris);
		Assert.True(CInvasionPlanner.MayInvade(state, france, AreaOf(state, Oslo)));
	}

	[Fact]
	public void Britain_is_kept_out_of_oslos_area_while_germany_holds_it()
	{
		CGameState state = State(out CCountry britain, out _, out _, osloHolder: Ger);
		Assert.False(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Oslo)));

		// Held by Italy, a country that is no great power, it is open like any other.
		CGameState other = State(out CCountry british, out _, out _, osloHolder: Ita);
		Assert.True(CInvasionPlanner.MayInvade(other, british, AreaOf(other, Oslo)));
	}

	[Fact]
	public void A_neighbour_at_war_with_the_holder_opens_both_braked_areas()
	{
		CGameState state = State(out CCountry britain, out _, out CCountry france, osloHolder: Ger, atWar: true);
		Assert.True(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Berlin)));
		Assert.True(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Oslo)));

		// A neighbour in exile opens nothing.
		france.InExile = true;
		Assert.False(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Berlin)));
	}

	[Fact]
	public void The_neighbours_own_war_does_not_open_the_area_for_itself()
	{
		CGameState state = State(out _, out _, out CCountry france, osloHolder: Ger, atWar: true);
		france.TotalIc = 60;
		Lift(state, france, Paris);
		// France is Germany's only neighbour at war with it, and it is the one asking.
		Assert.False(CInvasionPlanner.MayInvade(state, france, AreaOf(state, Berlin)));
	}

	[Fact]
	public void The_assault_ship_opens_both_braked_areas_once_the_country_has_the_use_of_it()
	{
		CGameState state = State(out CCountry britain, out _, out _, Ger, false, AssaultShip(active: false));
		// The type is there and held back: nothing yet.
		Assert.False(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Berlin)));
		Assert.False(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Oslo)));

		britain.TechnologyLevels[Unlocking] = 1;
		Assert.True(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Berlin)));
		Assert.True(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Oslo)));
	}

	[Fact]
	public void An_assault_ship_another_country_alone_may_use_opens_nothing()
	{
		CGameState state = State(out CCountry britain, out _, out _, Ger, false, AssaultShip(active: true, "USA"));
		Assert.False(CInvasionPlanner.MayInvade(state, britain, AreaOf(state, Berlin)));

		CGameState open = State(out CCountry british, out _, out _, Ger, false, AssaultShip(active: true, "USA", "ENG"));
		Assert.True(CInvasionPlanner.MayInvade(open, british, AreaOf(open, Berlin)));
	}

	[Fact]
	public void A_faction_member_is_asked_its_industry_only_where_the_ai_runs_its_units()
	{
		CGameState state = State(out _, out _, out CCountry france, osloHolder: Ger);
		Lift(state, france, Paris);
		france.TotalIc = 49;
		Assert.False(CInvasionPlanner.MayInvade(state, france, AreaOf(state, Oslo)));

		// The played country, ranking for a theatre it handed to the AI.
		france.UnitAi.RunsUnits = false;
		Assert.True(CInvasionPlanner.MayInvade(state, france, AreaOf(state, Oslo)));
	}

	[Fact]
	public void A_faction_member_with_no_lift_may_invade_nothing_whoever_runs_its_units()
	{
		CGameState state = State(out _, out _, out CCountry france, osloHolder: Ger);
		france.TotalIc = 60;
		france.UnitAi.RunsUnits = false;
		Assert.False(CInvasionPlanner.MayInvade(state, france, AreaOf(state, Oslo)));
	}
}
