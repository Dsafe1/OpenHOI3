using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The carrying of supplies and what units draw, against
/// <c>docs/mechanics/supply.md</c>, sections 11 to 17. Each test lays out a few
/// provinces of its own. A division here uses one unit of supplies a day and, where it
/// is said to have motors, two of fuel; a load loses 0.05 on arriving on a country's
/// own ground; a province holds fifteen days.
/// </summary>
public class SupplyPassTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Ita = new("ITA");
	private static readonly CCountryTag Pol = new("POL");

	private static readonly CBuilding Infra = new(0, "infra", 10, CSupplyFigures.Infrastructure, CFixedPoint.Parse("0.1"));
	private static readonly CBuilding NavalBase = new(1, CSupplyNetworks.NavalBase, 10, "", CFixedPoint.Zero);
	private static readonly CBuilding Industry = new(2, CSupplyNetworks.Industry, 10, "", CFixedPoint.Zero);

	private readonly List<CProvince> _provinces = new() { new CProvince(0, "", isSea: false) };
	private readonly Dictionary<int, List<CProvinceEdge>> _edges = new();
	private readonly List<CCountry> _countries = new();
	private readonly List<CWar> _wars = new();
	private int _lastUnit;

	private CCountry Country(CCountryTag tag, int capital, string faction = "")
	{
		var country = new CCountry { Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = capital, Faction = faction };
		_countries.Add(country);
		return country;
	}

	private int Land(CCountryTag? holder, int port = 0, int industry = 0)
	{
		int id = _provinces.Count;
		var province = new CProvince(id, $"P{id}", isSea: false)
		{
			Owner = holder,
			Controller = holder,
			Span = 10,
			PortSea = port > 0 ? 9999 : 0,
		};
		province.SetBuildingLevel(Infra, CFixedPoint.FromInt(10));
		province.SetBuildingLevel(NavalBase, CFixedPoint.FromInt(port));
		province.SetBuildingLevel(Industry, CFixedPoint.FromInt(industry));
		province.Modifier.Set(CSupplyFigures.Infrastructure, CFixedPoint.One);
		if (holder is { } core)
		{
			province.Cores.Add(core);
		}
		_provinces.Add(province);
		_edges[id] = new List<CProvinceEdge>();
		return id;
	}

	private void Join(params int[] chain)
	{
		for (int at = 0; at + 1 < chain.Length; at++)
		{
			_edges[chain[at]].Add(new CProvinceEdge(chain[at + 1], EProvinceEdgeKind.Plain, 0, CFixedPoint.One));
			_edges[chain[at + 1]].Add(new CProvinceEdge(chain[at], EProvinceEdgeKind.Plain, 0, CFixedPoint.One));
		}
	}

	private CGameState State()
	{
		foreach (CProvince province in _provinces)
		{
			if (_edges.TryGetValue(province.Id, out List<CProvinceEdge>? edges))
			{
				province.Edges = edges.ToArray();
			}
		}
		var defines = new CDefines();
		defines.Set(CSupplyFigures.Military, CSupplyFigures.ThroughputImpact, CFixedPoint.Parse("4"));
		defines.Set(CSupplyFigures.Military, CSupplyFigures.OwnedThroughputBonus, CFixedPoint.Parse("2"));
		defines.Set(CSupplyFigures.Military, CSupplyFigures.SupplyTax, CFixedPoint.Parse("0.1"));
		defines.Set(CSupplyFigures.Military, CSupplyFigures.PartisanTax, CFixedPoint.Parse("0.1"));
		defines.Set(CSupplyFigures.Military, CSupplyDay.PoolDays, CFixedPoint.FromInt(15));
		defines.Set(CSupplyFigures.WeatherSection, CSupplyFigures.MudTax, CFixedPoint.Parse("0.25"));
		return new CGameState(new CDate(1936, 1, 1), _provinces, _countries,
			new[] { Infra, NavalBase, Industry }, defines: defines, wars: _wars);
	}

	/// <summary>A division of one brigade in a province, using one of supplies a day and so much fuel.</summary>
	private CUnit Division(CCountry country, int province, string fuel = "0")
	{
		var type = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(30));
		type.Stats.Values.Set(CUnitSupply.SupplyStatistic, CFixedPoint.One);
		type.Stats.Values.Set(CUnitSupply.FuelStatistic, CFixedPoint.Parse(fuel));
		var unit = new CUnit(EUnitKind.Division, country.Tag) { Id = ++_lastUnit, Location = province };
		var brigade = new CSubUnit(type) { Unit = unit, Strength = CFixedPoint.FromInt(30), Highest = CFixedPoint.FromInt(30) };
		unit.SubUnits.Add(brigade);
		country.Units.Add(unit);
		return unit;
	}

	private static CFixedPoint Supplies(CGameState state, int province)
	{
		return state.Province(province).Pool[EGoods.Supplies];
	}

	// --- the order of a pass ---

	[Fact]
	public void The_furthest_province_comes_first_and_equals_come_as_the_originals_sort_leaves_them()
	{
		int berlin = Land(Ger, industry: 5);
		int near = Land(Ger);
		int farA = Land(Ger);
		int farB = Land(Ger);
		Join(berlin, near, farA);
		Join(near, farB);
		Country(Ger, berlin);

		int[] order = CSupplyOrder.FarthestFirst(CSupplyNetworks.Build(State()));

		// Province 0 and the capital are no way from a depot, the next is one province
		// out and the last two are two out - and of those two the later one comes first.
		Assert.Equal(new[] { farA, farB, near, berlin, 0 }, order);
	}

	// --- a day's pass ---

	[Fact]
	public void A_province_takes_from_the_one_nearer_the_depot_and_loses_a_little_on_the_way()
	{
		int berlin = Land(Ger, industry: 5);
		int near = Land(Ger);
		int far = Land(Ger);
		Join(berlin, near, far);
		CCountry germany = Country(Ger, berlin);
		Division(germany, far);
		CGameState state = State();
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);

		// The first day nothing moves: every province further out comes before the one it
		// would take from, and none has yet been seen to hold anything.
		CSupplyPass.RunDaily(state);
		Assert.Equal(CFixedPoint.Zero, Supplies(state, near));
		// What the far province wants is asked of the near one all the same: two days'
		// worth at the most, and what a load loses on top.
		Assert.Equal(CFixedPoint.Parse("2"), state.Province(far).SupplyDrawn[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Parse("2.05"), state.Province(near).SupplyDrawn[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Parse("2.1"), state.Province(berlin).SupplyDrawn[EGoods.Supplies]);

		// The second day it reaches the province beside the capital, less what is lost.
		CSupplyPass.RunDaily(state);
		Assert.Equal(CFixedPoint.Parse("2.05"), Supplies(state, near));
		Assert.Equal(CFixedPoint.Parse("97.9"), Supplies(state, berlin));
		// What is taken out of the capital is taken out of the stockpile, and booked as the country's usage.
		Assert.Equal(CFixedPoint.Parse("2.1"), germany.Usage[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Parse("2.1"), state.Province(berlin).SupplyThroughput[EGoods.Supplies]);

		// And the third day it reaches the division's province.
		CSupplyPass.RunDaily(state);
		Assert.Equal(CFixedPoint.Parse("2"), Supplies(state, far));
	}

	[Fact]
	public void The_usage_starts_from_nothing_at_the_head_of_the_day()
	{
		int berlin = Land(Ger, industry: 5);
		int near = Land(Ger);
		Join(berlin, near);
		CCountry germany = Country(Ger, berlin);
		CGameState state = State();
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);
		// Yesterday's industry and capital takes are gone before the pass: the original's ClearDailyPools.
		germany.Usage[EGoods.Metal] = CFixedPoint.FromInt(9);
		germany.Usage[EGoods.Supplies] = CFixedPoint.FromInt(9);

		CSupplyPass.RunDaily(state);

		Assert.Equal(CFixedPoint.Zero, germany.Usage[EGoods.Metal]);
		Assert.Equal(CFixedPoint.Zero, germany.Usage[EGoods.Supplies]);
	}

	[Fact]
	public void What_a_province_holds_beyond_its_days_goes_one_province_inward_a_day()
	{
		int berlin = Land(Ger, industry: 5);
		int near = Land(Ger);
		int far = Land(Ger);
		Join(berlin, near, far);
		CCountry germany = Country(Ger, berlin);
		CGameState state = State();
		state.Province(far).Pool[EGoods.Supplies] = CFixedPoint.FromInt(3);

		CSupplyPass.RunDaily(state);
		Assert.Equal(CFixedPoint.Zero, Supplies(state, far));
		Assert.Equal(CFixedPoint.FromInt(3), Supplies(state, near));
		Assert.Equal(CFixedPoint.Zero, germany.SentBack[EGoods.Supplies]);

		CSupplyPass.RunDaily(state);
		Assert.Equal(CFixedPoint.FromInt(3), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.FromInt(3), germany.SentBack[EGoods.Supplies]);
	}

	[Fact]
	public void A_province_with_units_keeps_its_fifteen_days_and_sends_back_only_the_rest()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		Join(berlin, far);
		CCountry germany = Country(Ger, berlin);
		Division(germany, far);
		CGameState state = State();
		state.Province(far).Pool[EGoods.Supplies] = CFixedPoint.FromInt(20);

		CSupplyPass.RunDaily(state);

		Assert.Equal(CFixedPoint.FromInt(15), Supplies(state, far));
		Assert.Equal(CFixedPoint.FromInt(5), Supplies(state, berlin));
	}

	[Fact]
	public void A_province_asked_for_more_than_it_can_pass_throws_the_difference_back_and_what_is_asked_is_kept()
	{
		// Berlin, the province beside it, and two beyond that: a road of one level, which passes 8 a day, and one of
		// two, which passes 32 - both a step of 3 (section 6), so equally far. Two provinces further out take from both,
		// the road first; the road and the other hold 100 to begin.
		int berlin = Land(Ger, industry: 5);
		int beside = Land(Ger);
		int road = Land(Ger);
		int wide = Land(Ger);
		int first = Land(Ger);
		int second = Land(Ger);
		Join(berlin, beside, road, first);
		Join(beside, wide, first);
		Join(road, second);
		Join(wide, second);
		CCountry germany = Country(Ger, berlin);
		// Which of the two the pass comes to first is the original's sort's (section 11); the first is given ten
		// divisions and the second one.
		_provinces[road].Modifier.Set(CSupplyFigures.Infrastructure, CFixedPoint.Parse("0.1"));
		_provinces[wide].Modifier.Set(CSupplyFigures.Infrastructure, CFixedPoint.Parse("0.2"));
		int[] order = CSupplyOrder.FarthestFirst(CSupplyNetworks.Build(State()));
		(int many, int one) = System.Array.IndexOf(order, first) < System.Array.IndexOf(order, second) ? (first, second) : (second, first);
		for (int i = 0; i < 10; i++)
		{
			Division(germany, many);
		}
		Division(germany, one);
		CGameState state = State();
		state.Province(road).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);
		state.Province(wide).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);

		CSupplyPass.RunDaily(state);

		// The first asks 20.05 - two days of ten, and the loss - in equal shares, each cut to the road's 8 and the cut
		// kept, and the rest of the road: 12.05 of it and 8 of the wide one. The second wants 2.05, but the road is
		// already asked 4.05 over what it can pass, and that is thrown back on the second, twice - once for the road and
		// once more for the wide one, the share staying cut - so it asks 10.15: 8 more of the road and 2.15 of the wide
		// one. 30.20 is asked where 22.10 is wanted (reversing/findings/FINDINGS-supplypass.md, section 3, sweep 2).
		Assert.Equal(CFixedPoint.Parse("20.05"), state.Province(road).SupplyDrawn[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Parse("10.15"), state.Province(wide).SupplyDrawn[EGoods.Supplies]);
		// And each keeps what it was asked and sends only the rest inward, so what is thrown back stays out on the road.
		Assert.Equal(CFixedPoint.Parse("20.05"), Supplies(state, road));
		Assert.Equal(CFixedPoint.Parse("10.15"), Supplies(state, wide));
		Assert.Equal(CFixedPoint.Parse("169.8"), Supplies(state, beside));
	}

	// --- what a unit draws ---

	[Fact]
	public void A_unit_draws_on_the_province_it_stands_in_and_not_on_the_stockpile()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		Join(berlin, far);
		CCountry germany = Country(Ger, berlin);
		CUnit division = Division(germany, far);
		CGameState state = State();
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);

		CSupplyDraw.Draw(state, germany, division);
		Assert.Equal(CFixedPoint.Zero, division.SuppliesReceived);
		Assert.Equal(CFixedPoint.FromInt(100), Supplies(state, berlin));

		state.Province(far).Pool[EGoods.Supplies] = CFixedPoint.FromInt(4);
		CSupplyDraw.Draw(state, germany, division);
		Assert.Equal(CFixedPoint.One, division.SuppliesReceived);
		Assert.Equal(CFixedPoint.FromInt(3), Supplies(state, far));
		// It is counted as asked for by the country that holds the ground.
		Assert.Equal(CFixedPoint.FromInt(2), germany.UnitDemand[EGoods.Supplies]);
	}

	[Fact]
	public void Carrying_out_to_a_held_province_with_a_unit_or_an_idle_harbour_adds_its_hops_times_its_loss_to_what_was_asked()
	{
		// After its units have drawn, each province a country holds with anybody's unit in it, or with a naval base and
		// nothing of supplies through it today, adds its hops to the depot times what a load loses crossing it - here
		// 0.05, its owner holding it (supply.md, section 11).
		int berlin = Land(Ger, industry: 5);
		int near = Land(Ger);
		int far = Land(Ger);
		int harbour = Land(Ger, port: 1);
		int empty = Land(Ger);
		Join(berlin, near, far);
		Join(near, harbour);
		Join(berlin, empty);
		CCountry germany = Country(Ger, berlin);
		CCountry italy = Country(Ita, 0);
		Division(germany, far);
		Division(italy, near);
		CGameState state = State();
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		Assert.Equal(2, network.HopsOf(far));
		Assert.Equal(1, network.HopsOf(near));
		Assert.Equal(2, network.HopsOf(harbour));

		new CSupplyCarriage(state).AddTo(germany);

		// far 2 x 0.05, near (Italy's unit) 1 x 0.05, the harbour 2 x 0.05; the empty province nothing.
		Assert.Equal(CFixedPoint.Parse("0.25"), germany.UnitDemand[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Zero, germany.UnitDemand[EGoods.Fuel]);
		Assert.Equal(CFixedPoint.Zero, italy.UnitDemand[EGoods.Supplies]);

		// A harbour supplies passed through today does not count.
		germany.UnitDemand.Clear();
		state.Province(harbour).SupplyThroughput[EGoods.Supplies] = CFixedPoint.One;
		new CSupplyCarriage(state).AddTo(germany);
		Assert.Equal(CFixedPoint.Parse("0.15"), germany.UnitDemand[EGoods.Supplies]);
	}

	[Fact]
	public void Units_in_a_province_that_holds_too_little_share_what_there_is()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		Join(berlin, far);
		CCountry germany = Country(Ger, berlin);
		CUnit first = Division(germany, far);
		CUnit second = Division(germany, far);
		CGameState state = State();
		CSupplyPass.RunDaily(state);                            // which counts what the province's units ask for
		state.Province(far).Pool[EGoods.Supplies] = CFixedPoint.One;

		CSupplyDraw.Draw(state, germany, first);

		// Two ask for one each and there is one: each has a half, whoever draws first.
		Assert.Equal(CFixedPoint.Parse("0.5"), first.SuppliesReceived);
		Assert.Equal(CFixedPoint.Parse("0.5"), Supplies(state, far));
		CSupplyDraw.Draw(state, germany, second);
		Assert.Equal(CFixedPoint.Parse("0.25"), second.SuppliesReceived);
	}

	[Fact]
	public void A_unit_in_a_capital_whose_pool_went_below_nought_gets_nearly_nothing_and_nothing_fails()
	{
		int berlin = Land(Ger, industry: 5);
		CCountry germany = Country(Ger, berlin);
		CUnit division = Division(germany, berlin);
		CGameState state = State();
		CSupplyPass.RunDaily(state);                            // a capital counts no need of its own
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.Parse("-2");

		CSupplyDraw.Draw(state, germany, division);

		// The share by a need of nought is -1 thousandth, the original's division by nought: -2 becomes 0.002.
		Assert.Equal(CFixedPoint.Parse("0.002"), division.SuppliesReceived);
		Assert.Equal(CFixedPoint.Parse("-2.002"), Supplies(state, berlin));
	}

	[Fact]
	public void Fuel_is_given_to_a_unit_standing_still_and_burnt_only_on_the_move()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		Join(berlin, far);
		CCountry germany = Country(Ger, berlin);
		CUnit tanks = Division(germany, far, fuel: "2");
		CGameState state = State();
		state.Province(far).Pool[EGoods.Supplies] = CFixedPoint.FromInt(10);
		state.Province(far).Pool[EGoods.Fuel] = CFixedPoint.FromInt(10);

		CSupplyDraw.Draw(state, germany, tanks);
		Assert.Equal(CFixedPoint.One, tanks.FuelReceived);
		Assert.Equal(CFixedPoint.FromInt(10), state.Province(far).Pool[EGoods.Fuel]);

		tanks.Path.Add(berlin);
		CSupplyDraw.Draw(state, germany, tanks);
		Assert.Equal(CFixedPoint.FromInt(8), state.Province(far).Pool[EGoods.Fuel]);
	}

	[Fact]
	public void On_a_friends_depot_a_units_country_pays_the_friend_for_what_it_asks()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		Join(berlin, far);
		int rome = Land(Ita, industry: 5);
		CCountry germany = Country(Ger, berlin, faction: "axis");
		CCountry italy = Country(Ita, rome, faction: "axis");
		CUnit division = Division(italy, far);
		CGameState state = State();
		state.Province(rome).Pool[EGoods.Supplies] = CFixedPoint.FromInt(50);
		state.Province(far).Pool[EGoods.Supplies] = CFixedPoint.FromInt(15);
		CSupplyPass.RunDaily(state);                            // the province now knows it is asked for one a day

		CSupplyDraw.Draw(state, italy, division);

		// The province holds its fifteen days, so the price is what was asked and no more.
		Assert.Equal(CFixedPoint.One, division.SuppliesReceived);
		Assert.Equal(CFixedPoint.FromInt(49), Supplies(state, rome));
		Assert.Equal(CFixedPoint.One, Supplies(state, berlin));
		Assert.Equal(CFixedPoint.One, italy.TradedAway[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.One, germany.TradedFor[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.One, germany.UnitDemand[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Zero, italy.UnitDemand[EGoods.Supplies]);
	}

	[Fact]
	public void A_government_in_exile_pays_a_friend_nothing_for_what_its_units_draw()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		Join(berlin, far);
		int rome = Land(Ita, industry: 5);
		CCountry germany = Country(Ger, berlin, faction: "axis");
		CCountry italy = Country(Ita, rome, faction: "axis");
		CUnit division = Division(italy, far);
		CGameState state = State();
		italy.InExile = true;
		italy.PoolInExile[EGoods.Supplies] = CFixedPoint.FromInt(50);
		state.Province(far).Pool[EGoods.Supplies] = CFixedPoint.FromInt(15);
		CSupplyPass.RunDaily(state);

		CSupplyDraw.Draw(state, italy, division);

		// Given what it asked, its own pool untouched and nothing booked as traded; the friend counts it as its units' own.
		Assert.Equal(CFixedPoint.One, division.SuppliesReceived);
		Assert.Equal(CFixedPoint.FromInt(50), italy.PoolInExile[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Zero, italy.TradedAway[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Zero, germany.TradedFor[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.One, germany.UnitDemand[EGoods.Supplies]);
	}

	[Fact]
	public void On_ground_drawing_on_nothing_a_country_with_no_overlord_pays_the_null_country_into_nowhere()
	{
		int berlin = Land(Ger, industry: 5);
		int island = Land(Ger);                                 // touching nothing, no port: no depot
		CCountry germany = Country(Ger, berlin);
		CUnit division = Division(germany, island);
		CGameState state = State();
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(50);
		state.Province(island).Pool[EGoods.Supplies] = CFixedPoint.FromInt(15);

		CSupplyDraw.Draw(state, germany, division);

		// Given what it asked out of the province, and the same paid out of the stockpile to nobody - counted as traded
		// away, which the supply share's need adds, and not as its units' own demand.
		Assert.Equal(CFixedPoint.One, division.SuppliesReceived);
		Assert.Equal(CFixedPoint.FromInt(14), Supplies(state, island));
		Assert.Equal(CFixedPoint.FromInt(49), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.One, germany.TradedAway[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Zero, germany.UnitDemand[EGoods.Supplies]);
	}

	[Fact]
	public void On_ground_drawing_on_nothing_a_puppet_pays_nobody()
	{
		int berlin = Land(Ger, industry: 5);
		int rome = Land(Ita, industry: 5);
		int island = Land(Ita);
		CCountry germany = Country(Ger, berlin);
		CCountry italy = Country(Ita, rome);
		italy.Overlord = germany.Tag;
		CUnit division = Division(italy, island);
		CGameState state = State();
		state.Province(rome).Pool[EGoods.Supplies] = CFixedPoint.FromInt(50);
		state.Province(island).Pool[EGoods.Supplies] = CFixedPoint.FromInt(15);

		CSupplyDraw.Draw(state, italy, division);

		Assert.Equal(CFixedPoint.One, division.SuppliesReceived);
		Assert.Equal(CFixedPoint.FromInt(50), Supplies(state, rome));
		Assert.Equal(CFixedPoint.Zero, italy.TradedAway[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.One, italy.UnitDemand[EGoods.Supplies]);
	}

	[Fact]
	public void On_a_depot_held_by_nobodys_friend_a_unit_is_given_nothing()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		Join(berlin, far);
		int warsaw = Land(Pol, industry: 5);
		CCountry germany = Country(Ger, berlin);
		CCountry poland = Country(Pol, warsaw);
		CUnit division = Division(poland, far);
		CGameState state = State();
		state.Province(far).Pool[EGoods.Supplies] = CFixedPoint.FromInt(15);

		CSupplyDraw.Draw(state, poland, division);

		Assert.Equal(CFixedPoint.Zero, division.SuppliesReceived);
		Assert.Equal(CFixedPoint.FromInt(15), Supplies(state, far));
		Assert.Equal(CFixedPoint.Zero, germany.UnitDemand[EGoods.Supplies]);
	}

	// --- what a unit brings ---

	[Fact]
	public void A_unit_takes_its_days_of_supplies_with_it_out_of_the_province_it_leaves()
	{
		int berlin = Land(Ger, industry: 5);
		int near = Land(Ger);
		int far = Land(Ger);
		Join(berlin, near, far);
		CCountry germany = Country(Ger, berlin);
		CUnit division = Division(germany, near);
		CGameState state = State();
		state.Province(near).Pool[EGoods.Supplies] = CFixedPoint.FromInt(20);

		CSupplyCarry.Bring(state, germany, division, from: near, into: far);

		Assert.Equal(CFixedPoint.FromInt(5), Supplies(state, near));
		Assert.Equal(CFixedPoint.FromInt(15), Supplies(state, far));
	}

	[Fact]
	public void A_unit_from_nowhere_brings_its_days_out_of_the_stockpile()
	{
		int berlin = Land(Ger, industry: 5);
		int near = Land(Ger);
		Join(berlin, near);
		CCountry germany = Country(Ger, berlin);
		CUnit division = Division(germany, near);
		CGameState state = State();
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(10);

		CSupplyCarry.Bring(state, germany, division, from: 0, into: near);

		// No more than there is.
		Assert.Equal(CFixedPoint.Zero, Supplies(state, berlin));
		Assert.Equal(CFixedPoint.FromInt(10), Supplies(state, near));
	}

	[Fact]
	public void A_unit_from_nowhere_in_a_running_game_on_ground_its_country_owns_brings_its_days_out_of_the_stockpile_whoever_holds_it()
	{
		int berlin = Land(Ger, industry: 5);
		int danzig = Land(Ger);
		int warsaw = Land(Pol, industry: 5);
		Join(berlin, danzig, warsaw);
		_provinces[danzig].Controller = Pol;
		CCountry germany = Country(Ger, berlin);
		Country(Pol, warsaw);
		CUnit division = Division(germany, danzig);
		CGameState state = State();
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);
		state.Province(warsaw).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);

		CSupplyCarry.Bring(state, germany, division, from: 0, into: danzig);

		Assert.Equal(CFixedPoint.FromInt(85), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.FromInt(100), Supplies(state, warsaw));
		Assert.Equal(CFixedPoint.FromInt(15), Supplies(state, danzig));
	}

	[Fact]
	public void A_unit_from_nowhere_in_a_running_game_on_ground_its_country_holds_and_another_owns_brings_its_days_out_of_the_depot()
	{
		int berlin = Land(Ger, industry: 5);
		int poznan = Land(Pol);
		Join(berlin, poznan);
		_provinces[poznan].Controller = Ger;
		CCountry germany = Country(Ger, berlin);
		CUnit division = Division(germany, poznan);
		CGameState state = State();
		int depot = CSupplyNetworks.Refresh(state).DepotOf(poznan);
		state.Province(depot).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);

		CSupplyCarry.Bring(state, germany, division, from: 0, into: poznan);

		Assert.Equal(berlin, depot);
		Assert.Equal(CFixedPoint.FromInt(15), Supplies(state, poznan));
		Assert.Equal(CFixedPoint.FromInt(85), Supplies(state, depot));
	}

	[Fact]
	public void A_unit_from_nowhere_in_a_running_game_on_ground_neither_its_country_owns_nor_holds_comes_with_nothing()
	{
		int berlin = Land(Ger, industry: 5);
		int warsaw = Land(Pol, industry: 5);
		Join(berlin, warsaw);
		CCountry germany = Country(Ger, berlin);
		Country(Pol, warsaw);
		CUnit division = Division(germany, warsaw);
		CGameState state = State();
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);
		state.Province(warsaw).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);

		CSupplyCarry.Bring(state, germany, division, from: 0, into: warsaw);
		Assert.Equal(CFixedPoint.FromInt(100), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.FromInt(100), Supplies(state, warsaw));

		// Before a game is under way the stockpile pays wherever it stands.
		CSupplyCarry.Bring(state, germany, division, from: 0, into: warsaw, beforeGame: true);
		Assert.Equal(CFixedPoint.FromInt(85), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.FromInt(115), Supplies(state, warsaw));
	}

	// --- where supplies are made ---

	[Fact]
	public void A_days_supplies_are_made_where_the_factories_are()
	{
		int berlin = Land(Ger, industry: 5);
		int essen = Land(Ger, industry: 1);
		Join(berlin, essen);
		CCountry germany = Country(Ger, berlin);
		CGameState state = State();
		state.Province(berlin).Modifier.Set(CIndustrialCapacity.ProvinceIc, CFixedPoint.FromInt(5));
		state.Province(essen).Modifier.Set(CIndustrialCapacity.ProvinceIc, CFixedPoint.FromInt(1));
		germany.CoreHomeIc = 6000;

		CSupplyMaking.ShareOut(state, germany, state.Stockpile(germany)!, EGoods.Supplies, CFixedPoint.FromInt(6));

		// A sixth is 0.166 once it is cut to the thousandth, and five sixths 0.833; the
		// six thousandths nobody got stay with the stockpile.
		Assert.Equal(CFixedPoint.Parse("0.996"), Supplies(state, essen));
		Assert.Equal(CFixedPoint.Parse("5.004"), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.Parse("0.996"), germany.SentTo[EGoods.Supplies]);
	}

	// The sea between a stockpile and a depot that is no capital is in ConvoyTests.

	// --- a new game ---

	[Fact]
	public void A_new_game_fills_the_provinces_and_leaves_the_stockpile_as_it_was()
	{
		int berlin = Land(Ger, industry: 5);
		int near = Land(Ger);
		int far = Land(Ger);
		Join(berlin, near, far);
		CCountry germany = Country(Ger, berlin);
		CUnit division = Division(germany, far);
		CGameState state = State();
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);

		CSupplyStart.Fill(state);

		// Two provinces out, so four passes: two before anything reaches the division,
		// and two of it taking two days' worth and eating one.
		Assert.Equal(CFixedPoint.One, division.SuppliesReceived);
		Assert.Equal(CFixedPoint.FromInt(2), Supplies(state, far));
		Assert.Equal(CFixedPoint.Parse("2.05"), Supplies(state, near));
		Assert.Equal(CFixedPoint.FromInt(100), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.Zero, germany.UnitDemand[EGoods.Supplies]);
	}

	[Fact]
	public void A_unit_the_filling_could_not_reach_is_given_its_days_out_of_the_stockpile()
	{
		int berlin = Land(Ger, industry: 5);
		int island = Land(Ger);                                 // no port, and joined to nothing
		CCountry germany = Country(Ger, berlin);
		CUnit division = Division(germany, island);
		CGameState state = State();
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);

		CSupplyStart.Fill(state);

		Assert.Equal(CFixedPoint.Zero, division.SuppliesReceived);
		Assert.Equal(CFixedPoint.FromInt(15), Supplies(state, island));
		Assert.Equal(CFixedPoint.FromInt(85), Supplies(state, berlin));
	}

	// --- the Arcade game mode (section 19) ---

	private static CGameState Arcade(CGameState state)
	{
		state.GamePlay.GameMode = OpenHOI3.Sim.Settings.CGamePlaySettings.ArcadeMode;
		return state;
	}

	[Fact]
	public void In_Arcade_a_unit_draws_on_its_countrys_stockpile_wherever_it_stands()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		int warsaw = Land(Pol);
		Join(berlin, far, warsaw);
		CCountry germany = Country(Ger, berlin);
		Country(Pol, warsaw);
		CUnit home = Division(germany, far);
		CUnit abroad = Division(germany, warsaw);
		CGameState state = Arcade(State());
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);
		state.Province(far).Pool[EGoods.Supplies] = CFixedPoint.FromInt(7);

		CSupplyDraw.Draw(state, germany, home);
		CSupplyDraw.Draw(state, germany, abroad);

		// Each took its one out of Berlin; the province it stands in is left alone, and so is whoever holds the ground.
		Assert.Equal(CFixedPoint.One, home.SuppliesReceived);
		Assert.Equal(CFixedPoint.One, abroad.SuppliesReceived);
		Assert.Equal(CFixedPoint.FromInt(98), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.FromInt(7), Supplies(state, far));
		Assert.Equal(CFixedPoint.FromInt(2), germany.UnitDemand[EGoods.Supplies]);
		// Nothing is booked as usage by the draw, nor paid to anybody.
		Assert.Equal(CFixedPoint.Zero, germany.Usage[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Zero, germany.TradedAway[EGoods.Supplies]);
	}

	[Fact]
	public void In_Arcade_a_stockpile_short_of_what_is_asked_gives_what_it_holds_and_the_unit_its_share()
	{
		int berlin = Land(Ger, industry: 5);
		CCountry germany = Country(Ger, berlin);
		CUnit first = Division(germany, berlin);
		CUnit second = Division(germany, berlin);
		CGameState state = Arcade(State());
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.Parse("1.25");

		CSupplyDraw.Draw(state, germany, first);
		CSupplyDraw.Draw(state, germany, second);

		// The first is given all it asked; the second the quarter that is left; what was asked is counted whole.
		Assert.Equal(CFixedPoint.One, first.SuppliesReceived);
		Assert.Equal(CFixedPoint.Parse("0.25"), second.SuppliesReceived);
		Assert.Equal(CFixedPoint.Zero, Supplies(state, berlin));
		Assert.Equal(CFixedPoint.FromInt(2), germany.UnitDemand[EGoods.Supplies]);
	}

	[Fact]
	public void In_Arcade_fuel_is_asked_for_only_on_the_move_and_a_unit_standing_still_keeps_its_figure()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		Join(berlin, far);
		CCountry germany = Country(Ger, berlin);
		CUnit tanks = Division(germany, far, fuel: "2");
		CGameState state = Arcade(State());
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(10);
		state.Province(berlin).Pool[EGoods.Fuel] = CFixedPoint.FromInt(3);
		tanks.FuelReceived = CFixedPoint.Parse("0.4");

		// Standing still: nothing is asked, nothing is counted, and the figure it had stays.
		CSupplyDraw.Draw(state, germany, tanks);
		Assert.Equal(CFixedPoint.Parse("0.4"), tanks.FuelReceived);
		Assert.Equal(CFixedPoint.FromInt(3), state.Province(berlin).Pool[EGoods.Fuel]);
		Assert.Equal(CFixedPoint.Zero, germany.UnitDemand[EGoods.Fuel]);

		// On the move it takes its two, and the day after there is one left of the two it asks.
		tanks.Path.Add(berlin);
		CSupplyDraw.Draw(state, germany, tanks);
		Assert.Equal(CFixedPoint.One, tanks.FuelReceived);
		Assert.Equal(CFixedPoint.One, state.Province(berlin).Pool[EGoods.Fuel]);
		CSupplyDraw.Draw(state, germany, tanks);
		Assert.Equal(CFixedPoint.Parse("0.5"), tanks.FuelReceived);
		Assert.Equal(CFixedPoint.Zero, state.Province(berlin).Pool[EGoods.Fuel]);
		Assert.Equal(CFixedPoint.FromInt(4), germany.UnitDemand[EGoods.Fuel]);
	}

	[Fact]
	public void In_Arcade_a_lent_unit_draws_on_its_lenders_stockpile()
	{
		int berlin = Land(Ger, industry: 5);
		int rome = Land(Ita, industry: 5);
		Join(berlin, rome);
		CCountry germany = Country(Ger, berlin);
		CCountry italy = Country(Ita, rome);
		CUnit lent = Division(germany, berlin);
		lent.Lender = Ita;
		CGameState state = Arcade(State());
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(10);
		state.Province(rome).Pool[EGoods.Supplies] = CFixedPoint.FromInt(10);

		CSupplyDraw.Draw(state, germany, lent);

		Assert.Equal(CFixedPoint.FromInt(10), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.FromInt(9), Supplies(state, rome));
		Assert.Equal(CFixedPoint.One, italy.UnitDemand[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Zero, germany.UnitDemand[EGoods.Supplies]);
	}

	[Fact]
	public void In_Arcade_a_days_supplies_all_go_to_the_stockpile()
	{
		int berlin = Land(Ger, industry: 5);
		int essen = Land(Ger, industry: 1);
		Join(berlin, essen);
		CCountry germany = Country(Ger, berlin);
		CGameState state = Arcade(State());
		state.Province(berlin).Modifier.Set(CIndustrialCapacity.ProvinceIc, CFixedPoint.FromInt(5));
		state.Province(essen).Modifier.Set(CIndustrialCapacity.ProvinceIc, CFixedPoint.FromInt(1));
		germany.CoreHomeIc = 6000;

		CSupplyMaking.ShareOut(state, germany, state.Stockpile(germany)!, EGoods.Supplies, CFixedPoint.FromInt(6));

		Assert.Equal(CFixedPoint.Zero, Supplies(state, essen));
		Assert.Equal(CFixedPoint.FromInt(6), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.Zero, germany.SentTo[EGoods.Supplies]);
	}

	[Fact]
	public void In_Arcade_the_days_pass_carries_nothing_and_leaves_every_province_as_it_was()
	{
		int berlin = Land(Ger, industry: 5);
		int near = Land(Ger);
		int far = Land(Ger);
		Join(berlin, near, far);
		CCountry germany = Country(Ger, berlin);
		Division(germany, far);
		CGameState state = Arcade(State());
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);
		state.Province(near).Pool[EGoods.Supplies] = CFixedPoint.FromInt(40);
		state.Province(far).SupplyNeed[EGoods.Supplies] = CFixedPoint.FromInt(3);
		germany.UnitDemand[EGoods.Supplies] = CFixedPoint.FromInt(9);

		CSupplyPass.RunDaily(state);

		// The day's counts start from nothing as on any day; nothing moves, and no province's day is begun.
		Assert.Equal(CFixedPoint.Zero, germany.UnitDemand[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.FromInt(100), Supplies(state, berlin));
		Assert.Equal(CFixedPoint.FromInt(40), Supplies(state, near));
		Assert.Equal(CFixedPoint.Zero, Supplies(state, far));
		Assert.Equal(CFixedPoint.FromInt(3), state.Province(far).SupplyNeed[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Zero, state.Province(far).SupplyDrawn[EGoods.Supplies]);
	}

	[Fact]
	public void In_Arcade_a_countrys_usage_is_what_its_units_use_and_nothing_else()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		Join(berlin, far);
		CCountry germany = Country(Ger, berlin);
		Division(germany, berlin);
		Division(germany, far, fuel: "2");                      // standing still: its fuel is counted all the same
		CGameState normal = State();
		germany.Usage[EGoods.Metal] = CFixedPoint.FromInt(5);

		CArcadeUsage.Count(normal, germany);
		Assert.Equal(CFixedPoint.FromInt(5), germany.Usage[EGoods.Metal]);
		Assert.Equal(CFixedPoint.Zero, germany.Usage[EGoods.Supplies]);

		CGameState state = Arcade(normal);
		CArcadeUsage.Count(state, germany);
		Assert.Equal(CFixedPoint.FromInt(2), germany.Usage[EGoods.Supplies]);
		Assert.Equal(CFixedPoint.FromInt(2), germany.Usage[EGoods.Fuel]);
		// What industry had counted as used is gone with the rest: the count starts every good from nothing.
		Assert.Equal(CFixedPoint.Zero, germany.Usage[EGoods.Metal]);

		// And it is the same however often it is made.
		CArcadeUsage.Count(state, germany);
		Assert.Equal(CFixedPoint.FromInt(2), germany.Usage[EGoods.Supplies]);
	}

	[Fact]
	public void In_Arcade_a_new_games_filling_is_one_round_of_eating_out_of_the_stockpile_which_is_put_back()
	{
		int berlin = Land(Ger, industry: 5);
		int near = Land(Ger);
		int far = Land(Ger);
		Join(berlin, near, far);
		CCountry germany = Country(Ger, berlin);
		CUnit division = Division(germany, far);
		CGameState state = Arcade(State());
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);

		CSupplyStart.Fill(state);

		// Nothing was carried out along the way, the unit ate, and the stockpile is as it was.
		Assert.Equal(CFixedPoint.One, division.SuppliesReceived);
		Assert.Equal(CFixedPoint.Zero, Supplies(state, far));
		Assert.Equal(CFixedPoint.Zero, Supplies(state, near));
		Assert.Equal(CFixedPoint.FromInt(100), Supplies(state, berlin));
	}

	[Fact]
	public void In_Arcade_a_unit_the_filling_gave_nothing_is_still_given_its_days_out_of_the_stockpile_that_was_put_back()
	{
		int berlin = Land(Ger, industry: 5);
		int far = Land(Ger);
		Join(berlin, far);
		CCountry germany = Country(Ger, berlin);
		CUnit first = Division(germany, far);
		CUnit second = Division(germany, far);
		CGameState state = Arcade(State());
		state.Province(berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(1);

		CSupplyStart.Fill(state);

		// The first ate the one there was; the second got nothing; the one was put back, and then went out to the province
		// the second stands in, where in Arcade nobody will ever draw it.
		Assert.Equal(CFixedPoint.One, first.SuppliesReceived);
		Assert.Equal(CFixedPoint.Zero, second.SuppliesReceived);
		Assert.Equal(CFixedPoint.Zero, Supplies(state, berlin));
		Assert.Equal(CFixedPoint.One, Supplies(state, far));
	}
}
