using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Who draws supplies from where, against <c>docs/mechanics/supply.md</c>, sections 2 to
/// 8. Each test lays out a few provinces of its own. The defines are the base game's.
/// </summary>
public class SupplyNetworkTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Ita = new("ITA");
	private static readonly CCountryTag Man = new("MAN");
	private static readonly CCountryTag Pol = new("POL");

	private static readonly CBuilding Infra = new(0, "infra", 10, CSupplyFigures.Infrastructure, CFixedPoint.Parse("0.1"));
	private static readonly CBuilding NavalBase = new(1, CSupplyNetworks.NavalBase, 10, "", CFixedPoint.Zero);
	private static readonly CBuilding Industry = new(2, CSupplyNetworks.Industry, 10, "", CFixedPoint.Zero);

	private readonly List<CProvince> _provinces = new() { new CProvince(0, "", isSea: false) };
	private readonly Dictionary<int, List<CProvinceEdge>> _edges = new();
	private readonly List<CCountry> _countries = new();
	private readonly List<CWar> _wars = new();

	private CCountry Country(CCountryTag tag, int capital, CCountryTag? overlord = null, string faction = "")
	{
		var country = new CCountry { Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = capital, Overlord = overlord, Faction = faction };
		_countries.Add(country);
		return country;
	}

	/// <summary>A land province, numbered in the order they are made.</summary>
	private int Land(CCountryTag? holder, int infra = 10, int port = 0, int industry = 0, int span = 10,
		CCountryTag? owner = null)
	{
		int id = _provinces.Count;
		var province = new CProvince(id, $"P{id}", isSea: false)
		{
			Owner = owner ?? holder,
			Controller = holder,
			Span = span,
			// A sea to open onto, which is what makes a naval base a port.
			PortSea = port > 0 ? 9999 : 0,
		};
		province.SetBuildingLevel(Infra, CFixedPoint.FromInt(infra));
		province.SetBuildingLevel(NavalBase, CFixedPoint.FromInt(port));
		province.SetBuildingLevel(Industry, CFixedPoint.FromInt(industry));
		province.Modifier.Set(CSupplyFigures.Infrastructure, new CFixedPoint(infra * 100));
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
		defines.Set(CSupplyFigures.WeatherSection, CSupplyFigures.MudTax, CFixedPoint.Parse("0.25"));
		return new CGameState(new CDate(1936, 1, 1), _provinces, _countries,
			new[] { Infra, NavalBase, Industry }, defines: defines, wars: _wars);
	}

	// --- areas and who is in none ---

	[Fact]
	public void Land_with_industry_around_the_capital_draws_on_the_capital()
	{
		int berlin = Land(Ger, industry: 5);
		int potsdam = Land(Ger);
		int stettin = Land(Ger);
		Join(berlin, potsdam, stettin);
		Country(Ger, berlin);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Equal(berlin, network.DepotOf(berlin));
		Assert.Equal(berlin, network.DepotOf(potsdam));
		Assert.Equal(berlin, network.DepotOf(stettin));
		Assert.True(network.IsDepot(berlin));
		Assert.False(network.IsDepot(potsdam));
		Assert.Single(network.Areas);
		Assert.Equal(new[] { berlin, potsdam, stettin }, network.Areas[0].Provinces);
	}

	[Fact]
	public void A_province_with_one_level_of_infrastructure_or_less_is_in_no_area()
	{
		int berlin = Land(Ger, industry: 5);
		int marsh = Land(Ger, infra: 1);
		int beyond = Land(Ger, infra: 2);
		Join(berlin, marsh, beyond);
		Country(Ger, berlin);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Null(network.AreaOf(marsh));
		Assert.Equal(0, network.DepotOf(marsh));
		// And what lies behind it is cut off from the capital: an area of its own, with
		// no port to be supplied through.
		Assert.NotSame(network.AreaOf(berlin), network.AreaOf(beyond));
		Assert.Equal(0, network.DepotOf(beyond));
	}

	[Fact]
	public void Land_nobody_holds_draws_on_nothing()
	{
		int berlin = Land(Ger, industry: 5);
		int empty = Land(null);
		Join(berlin, empty);
		Country(Ger, berlin);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Null(network.AreaOf(empty));
		Assert.Equal(0, network.DepotOf(empty));
		Assert.Equal(0, network.DistanceOf(empty));
	}

	[Fact]
	public void The_capitals_land_draws_on_the_capital_even_with_no_industry_and_no_port()
	{
		int capital = Land(Ger);
		int other = Land(Ger);
		Join(capital, other);
		Country(Ger, capital);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.False(network.Areas[0].MayHoldDepot);
		Assert.Equal(capital, network.DepotOf(other));
	}

	[Fact]
	public void The_area_around_a_province_is_what_its_holder_controls_as_far_as_the_roads_go()
	{
		int berlin = Land(Ger);
		int near = Land(Ger);
		int marsh = Land(Ger, infra: 1);
		int beyond = Land(Ger);
		int taken = Land(Ger, owner: Pol);
		int posen = Land(Pol);
		Join(berlin, near, marsh, beyond);
		Join(near, taken, posen);
		Country(Ger, berlin);
		Country(Pol, posen);

		CGameState state = State();
		List<int> area = CSupplyNetworks.AreaAround(state, berlin);
		area.Sort();

		// Land taken from another counts, being held; land behind a marsh does not.
		Assert.Equal(new[] { berlin, near, taken }, area);
		Assert.Empty(CSupplyNetworks.AreaAround(state, marsh));
		Assert.Equal(new[] { beyond }, CSupplyNetworks.AreaAround(state, beyond));
		// It is the same cut the whole network makes.
		CSupplyNetwork network = CSupplyNetworks.Build(state);
		List<int> whole = new(network.AreaOf(berlin)!.Provinces);
		whole.Sort();
		Assert.Equal(area, whole);
	}

	// --- land away from the capital ---

	[Fact]
	public void Land_across_the_sea_with_a_port_has_a_depot_of_its_own()
	{
		int roma = Land(Ita, industry: 5);
		int inland = Land(Ita, infra: 4);
		int tripoli = Land(Ita, infra: 4, port: 3);
		Join(inland, tripoli);
		Country(Ita, roma);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Equal(roma, network.DepotOf(roma));
		Assert.Equal(tripoli, network.DepotOf(tripoli));
		Assert.Equal(tripoli, network.DepotOf(inland));
		Assert.False(network.AreaOf(tripoli)!.IsLandlocked);
		Assert.True(network.AreaOf(tripoli)!.MayHoldDepot);
	}

	[Fact]
	public void Land_across_the_sea_with_no_port_draws_on_nothing()
	{
		int roma = Land(Ita, industry: 5);
		int oasis = Land(Ita, infra: 4);
		int next = Land(Ita, infra: 4);
		Join(oasis, next);
		Country(Ita, roma);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.True(network.AreaOf(oasis)!.IsLandlocked);
		Assert.Equal(0, network.DepotOf(oasis));
		Assert.Equal(0, network.DepotOf(next));
	}

	[Fact]
	public void A_naval_base_with_no_sea_to_open_onto_is_no_port()
	{
		int roma = Land(Ita, industry: 5);
		int lake = Land(Ita, infra: 4, port: 3);
		_provinces[lake] = Copy(_provinces[lake], portSea: 0);
		Country(Ita, roma);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.True(network.AreaOf(lake)!.IsLandlocked);
		Assert.Equal(0, network.DepotOf(lake));
	}

	private static CProvince Copy(CProvince from, int portSea)
	{
		var province = new CProvince(from.Id, from.Name, from.IsSea)
		{
			Owner = from.Owner, Controller = from.Controller, Span = from.Span, PortSea = portSea,
		};
		province.SetBuildingLevel(Infra, from.BuildingLevel(Infra));
		province.SetBuildingLevel(NavalBase, from.BuildingLevel(NavalBase));
		province.SetBuildingLevel(Industry, from.BuildingLevel(Industry));
		province.Modifier.Set(CSupplyFigures.Infrastructure, from.Modifier[CSupplyFigures.Infrastructure]);
		return province;
	}

	[Fact]
	public void The_depot_across_the_sea_is_the_province_with_the_larger_port()
	{
		int roma = Land(Ita, industry: 5);
		int small = Land(Ita, infra: 6, port: 1);
		int middle = Land(Ita, infra: 6);
		int large = Land(Ita, infra: 4, port: 4);
		Join(small, middle, large);
		Country(Ita, roma);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Equal(large, network.DepotOf(small));
		Assert.Equal(large, network.DepotOf(middle));
	}

	// --- puppets, friends and strangers ---

	[Fact]
	public void A_puppet_beside_its_master_draws_on_the_masters_capital()
	{
		int tokyo = Land(new CCountryTag("JAP"), industry: 5);
		int korea = Land(new CCountryTag("JAP"));
		int hsinking = Land(Man, industry: 2);
		int harbin = Land(Man);
		Join(tokyo, korea, hsinking, harbin);
		Country(new CCountryTag("JAP"), tokyo);
		Country(Man, hsinking, overlord: new CCountryTag("JAP"));

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Single(network.Groups);
		Assert.Equal(2, network.Groups[0].Areas.Count);
		Assert.Equal(tokyo, network.DepotOf(hsinking));
		Assert.Equal(tokyo, network.DepotOf(harbin));
		Assert.Equal(tokyo, network.DepotOf(korea));
	}

	/// <summary>
	/// Korea as it was watched in the original on 2026-10-09: the master's land
	/// with a port, beside a puppet whose own port is the larger.
	/// </summary>
	private (int Pusan, int Pyongyang, int Hamhung) Korea(int pusanPort)
	{
		var jap = new CCountryTag("JAP");
		var prk = new CCountryTag("PRK");
		int tokyo = Land(jap, industry: 5);
		int pusan = Land(jap, infra: 6, port: pusanPort);
		int taegu = Land(jap, infra: 6);
		int pyongyang = Land(prk, infra: 6, industry: 2);
		int hamhung = Land(prk, infra: 6, port: 6);
		Join(pusan, taegu, pyongyang, hamhung);
		Country(jap, tokyo);
		Country(prk, pyongyang, overlord: jap);
		return (pusan, pyongyang, hamhung);
	}

	[Fact]
	public void A_port_in_a_countrys_own_home_counts_for_nothing_and_its_masters_port_beside_it_is_the_depot()
	{
		(int pusan, int pyongyang, int hamhung) = Korea(pusanPort: 4);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		// The puppet's port is the larger, and it is at home; its capital is worth two
		// levels of port; the master's four levels, away from the master's home, win.
		Assert.Equal(pusan, network.DepotOf(pyongyang));
		Assert.Equal(pusan, network.DepotOf(hamhung));
		Assert.Equal(pusan, network.DepotOf(pusan));
	}

	[Fact]
	public void With_no_port_of_the_masters_to_beat_it_a_puppets_capital_is_the_depot()
	{
		(int pusan, int pyongyang, int hamhung) = Korea(pusanPort: 0);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Equal(pyongyang, network.DepotOf(pusan));
		Assert.Equal(pyongyang, network.DepotOf(hamhung));
	}

	[Fact]
	public void A_capital_is_worth_two_thousand_a_free_ones_a_million_more_and_a_faction_leaders_ten_million_more_again()
	{
		CCountry germany = Country(Ger, Land(Ger), faction: "axis");
		CCountry italy = Country(Ita, Land(Ita), faction: "axis");
		CCountry manchukuo = Country(Man, Land(Man), overlord: Ger);
		CCountry poland = Country(Pol, Land(Pol), overlord: Ger, faction: "comintern");
		CGameState state = State();

		Assert.Equal(11002000, CSupplyNetworks.CapitalTerm(state, germany));   // the axis's first member
		Assert.Equal(1002000, CSupplyNetworks.CapitalTerm(state, italy));      // a member, not the first
		Assert.Equal(2000, CSupplyNetworks.CapitalTerm(state, manchukuo));      // a puppet
		// The faction's test is asked beside the puppet's, not inside it: a puppet first in a faction has the ten million.
		Assert.Equal(10002000, CSupplyNetworks.CapitalTerm(state, poland));
	}

	[Fact]
	public void A_puppet_its_master_does_not_touch_draws_on_its_own_capital()
	{
		int tokyo = Land(new CCountryTag("JAP"), industry: 5);
		int hsinking = Land(Man, industry: 2);
		int harbin = Land(Man);
		Join(hsinking, harbin);
		Country(new CCountryTag("JAP"), tokyo);
		Country(Man, hsinking, overlord: new CCountryTag("JAP"));

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Equal(2, network.Groups.Count);
		Assert.Equal(hsinking, network.DepotOf(harbin));
	}

	[Fact]
	public void Two_countries_of_one_faction_keep_a_depot_each()
	{
		int berlin = Land(Ger, industry: 5);
		int munich = Land(Ger);
		int milano = Land(Ita);
		int roma = Land(Ita, industry: 5);
		Join(berlin, munich, milano, roma);
		Country(Ger, berlin, faction: "axis");
		Country(Ita, roma, faction: "axis");

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Equal(2, network.Groups.Count);
		Assert.Equal(berlin, network.DepotOf(munich));
		Assert.Equal(roma, network.DepotOf(milano));
	}

	[Fact]
	public void Land_with_no_port_beside_a_friends_draws_on_the_friends_depot()
	{
		int berlin = Land(Ger, industry: 5);
		int roma = Land(Ita, industry: 5);
		int milano = Land(Ita);
		int pocket = Land(Ger, infra: 5);
		Join(roma, milano, pocket);
		Country(Ger, berlin, faction: "axis");
		Country(Ita, roma, faction: "axis");

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Equal(roma, network.DepotOf(pocket));
		Assert.Equal(roma, network.DepotOf(milano));
	}

	[Fact]
	public void Land_with_no_port_beside_a_strangers_draws_on_nothing()
	{
		int berlin = Land(Ger, industry: 5);
		int warsaw = Land(Pol, industry: 5);
		int pocket = Land(Ger, infra: 5);
		Join(warsaw, pocket);
		Country(Ger, berlin);
		Country(Pol, warsaw);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Equal(0, network.DepotOf(pocket));
		Assert.Equal(warsaw, network.DepotOf(warsaw));
	}

	// --- how far ---

	[Fact]
	public void A_province_is_its_own_step_further_than_the_nearest_beside_it()
	{
		int berlin = Land(Ger, industry: 5);
		int good = Land(Ger, infra: 10, span: 10);          // good roads, small: 1
		int poor = Land(Ger, infra: 5, span: 45);           // poor roads, middling: 2 x 2
		int bad = Land(Ger, infra: 2, span: 95);            // bad roads, large: 3 x 4
		Join(berlin, good, poor, bad);
		Country(Ger, berlin);

		CGameState state = State();
		CSupplyNetwork network = CSupplyNetworks.Build(state);

		Assert.Equal(1, CSupplyFigures.Step(state.Province(good)));
		Assert.Equal(4, CSupplyFigures.Step(state.Province(poor)));
		Assert.Equal(12, CSupplyFigures.Step(state.Province(bad)));
		Assert.Equal(0, network.DistanceOf(berlin));
		Assert.Equal(1, network.DistanceOf(good));
		Assert.Equal(5, network.DistanceOf(poor));
		Assert.Equal(17, network.DistanceOf(bad));
		Assert.Equal(3, network.HopsOf(bad));
	}

	[Fact]
	public void The_distance_is_by_the_cheapest_way_and_not_by_the_fewest_provinces()
	{
		int berlin = Land(Ger, industry: 5);
		int swamp = Land(Ger, infra: 2, span: 95);          // 12
		int roadOne = Land(Ger);
		int roadTwo = Land(Ger);
		int far = Land(Ger);
		Join(berlin, swamp, far);
		Join(berlin, roadOne, roadTwo, far);
		Country(Ger, berlin);

		CSupplyNetwork network = CSupplyNetworks.Build(State());

		Assert.Equal(3, network.DistanceOf(far));
		Assert.Equal(3, network.HopsOf(far));
	}

	[Theory]
	[InlineData(29, 1)]
	[InlineData(30, 2)]
	[InlineData(59, 2)]
	[InlineData(60, 3)]
	[InlineData(89, 3)]
	[InlineData(90, 4)]
	public void A_province_is_one_of_four_sizes_by_its_box_on_the_map(int span, int size)
	{
		int id = Land(Ger, span: span);

		Assert.Equal(size, CSupplyFigures.SizeClass(_provinces[id]));
	}

	// --- what a province can pass and what it takes ---

	[Fact]
	public void What_a_province_can_pass_goes_by_the_square_of_its_infrastructure()
	{
		int berlin = Land(Ger, industry: 5);
		int beside = Land(Ger);
		int full = Land(Ger, infra: 10);
		int half = Land(Ger, infra: 5);
		int held = Land(Ger, infra: 5, owner: Pol);
		Join(berlin, beside, full, half, held);
		Country(Ger, berlin);
		Country(Pol, 0);

		CGameState state = State();

		// 10 levels squared is 100, four times that and doubled for its own ground.
		Assert.Equal(CFixedPoint.Parse("800"), CSupplyFigures.Capacity(state, state.Province(full)));
		Assert.Equal(CFixedPoint.Parse("200"), CSupplyFigures.Capacity(state, state.Province(half)));
		Assert.Equal(CFixedPoint.Parse("100"), CSupplyFigures.Capacity(state, state.Province(held)));
		// The capital and what touches it pass without limit.
		Assert.Equal(CSupplyFigures.Unlimited, CSupplyFigures.Capacity(state, state.Province(berlin)));
		Assert.Equal(CSupplyFigures.Unlimited, CSupplyFigures.Capacity(state, state.Province(beside)));
		Assert.True(CSupplyFigures.IsBesideCapital(state, state.Province(beside)));
		Assert.False(CSupplyFigures.IsBesideCapital(state, state.Province(full)));
	}

	[Fact]
	public void Technology_and_the_countrys_modifier_raise_what_a_province_can_pass()
	{
		int berlin = Land(Ger, industry: 5);
		int beside = Land(Ger);
		int full = Land(Ger, infra: 10);
		Join(berlin, beside, full);
		CCountry germany = Country(Ger, berlin);
		germany.Technology.Set(CSupplyFigures.Throughput, CFixedPoint.Parse("0.05"));
		germany.Modifier.Set(CSupplyFigures.Throughput, CFixedPoint.Parse("0.1"));

		CGameState state = State();

		Assert.Equal(CFixedPoint.Parse("920"), CSupplyFigures.Capacity(state, state.Province(full)));
	}

	[Fact]
	public void A_load_loses_half_as_much_on_a_countrys_own_ground()
	{
		int berlin = Land(Ger, industry: 5);
		int own = Land(Ger);
		int held = Land(Ger, owner: Pol);
		Join(berlin, own, held);
		CCountry germany = Country(Ger, berlin);
		Country(Pol, 0);

		CGameState state = State();

		Assert.Equal(CFixedPoint.Parse("0.05"), CSupplyFigures.Loss(state, state.Province(own)));
		Assert.Equal(CFixedPoint.Parse("0.1"), CSupplyFigures.Loss(state, state.Province(held)));

		germany.Technology.Set(CSupplyFigures.TransferCost, CFixedPoint.Parse("-0.01"));
		Assert.Equal(CFixedPoint.Parse("0.04"), CSupplyFigures.Loss(state, state.Province(own)));
		germany.Technology.Set(CSupplyFigures.TransferCost, CFixedPoint.Parse("-1"));
		Assert.Equal(CFixedPoint.Zero, CSupplyFigures.Loss(state, state.Province(own)));
	}

	[Fact]
	public void Mud_and_partisans_take_more()
	{
		int berlin = Land(Ger, industry: 5);
		int muddy = Land(Ger);
		int frozen = Land(Ger);
		int taken = Land(Ger, owner: Pol);
		Join(berlin, muddy, frozen, taken);
		Country(Ger, berlin);
		Country(Pol, 0);
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		_wars.Add(war);

		CGameState state = State();
		state.Province(muddy).Weather.Muddyness = CFixedPoint.Parse("0.8");
		state.Province(frozen).Weather.Muddyness = CFixedPoint.Parse("0.8");
		state.Province(frozen).Weather.Frozen = CFixedPoint.One;
		state.Province(taken).Modifier.Set(CSupplyFigures.PartisanSupport, CFixedPoint.Parse("0.5"));

		// 0.05 x (1 + 0.8 x 0.25), and the mud of frozen ground counts for nothing.
		Assert.Equal(CFixedPoint.Parse("0.06"), CSupplyFigures.Loss(state, state.Province(muddy)));
		Assert.Equal(CFixedPoint.Parse("0.05"), CSupplyFigures.Loss(state, state.Province(frozen)));
		// 0.1 x (1 + 0.1 x 0.5) on ground taken from an enemy.
		Assert.Equal(CFixedPoint.Parse("0.105"), CSupplyFigures.Loss(state, state.Province(taken)));
	}

	[Fact]
	public void Suppression_takes_its_share_off_the_partisans_held_between_nothing_and_one()
	{
		int berlin = Land(Ger, industry: 5);
		int taken = Land(Ger, owner: Pol);
		int own = Land(Ger);
		Join(berlin, taken, own);
		Country(Ger, berlin);
		Country(Pol, 0);
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		_wars.Add(war);

		CGameState state = State();
		CProvince province = state.Province(taken);
		province.Modifier.Set(CSupplyFigures.PartisanSupport, CFixedPoint.Parse("3"));

		// 0.1 x (1 + 0.1 x 3 x (1 - 0.4)): the partisans' 0.3 cut to 0.18.
		province.Suppression = CFixedPoint.Parse("0.4");
		Assert.Equal(CFixedPoint.Parse("0.118"), CSupplyFigures.Loss(state, province));
		// Each product truncated in turn: 0.3 x 0.667 is 0.2001, kept as 0.200.
		province.Suppression = CFixedPoint.Parse("0.333");
		Assert.Equal(CFixedPoint.Parse("0.12"), CSupplyFigures.Loss(state, province));
		// More than one takes it all, and less than nothing none.
		province.Suppression = CFixedPoint.Parse("1.7");
		Assert.Equal(CFixedPoint.Parse("0.1"), CSupplyFigures.Loss(state, province));
		province.Suppression = CFixedPoint.Parse("-0.5");
		Assert.Equal(CFixedPoint.Parse("0.13"), CSupplyFigures.Loss(state, province));
		// Without a war with its owner neither the partisans nor the suppression are asked.
		state.Province(own).Suppression = CFixedPoint.Parse("0.4");
		Assert.Equal(CFixedPoint.Parse("0.05"), CSupplyFigures.Loss(state, state.Province(own)));
	}

	// --- keeping it ---

	[Fact]
	public void The_network_is_made_again_when_a_province_changes_hands()
	{
		int berlin = Land(Ger, industry: 5);
		int posen = Land(Pol);
		int warsaw = Land(Pol, industry: 5);
		Join(berlin, posen, warsaw);
		Country(Ger, berlin);
		Country(Pol, warsaw);

		CGameState state = State();
		CSupplyNetwork first = CSupplyNetworks.Refresh(state);
		Assert.Same(first, CSupplyNetworks.Refresh(state));
		Assert.Equal(warsaw, first.DepotOf(posen));

		state.Province(posen).Controller = Ger;
		CSupplyNetwork second = CSupplyNetworks.Refresh(state);

		Assert.NotSame(first, second);
		Assert.Equal(berlin, second.DepotOf(posen));
		Assert.NotSame(second, CSupplyNetworks.Refresh(state, force: true));
	}

	[Fact]
	public void A_holders_areas_are_found_in_the_order_it_took_its_land_and_not_by_the_provinces_numbers()
	{
		int berlin = Land(Ger, industry: 5);
		int gap = Land(null);
		int danzig = Land(Ger);
		Join(berlin, gap, danzig);
		Country(Ger, berlin);
		CGameState state = State();
		state.Province(berlin).ControlOrder = 5;
		state.Province(danzig).ControlOrder = 2;

		CSupplyNetwork network = CSupplyNetworks.Build(state);

		Assert.Equal(new[] { danzig }, network.Areas[0].Provinces);
		Assert.Equal(new[] { berlin }, network.Areas[1].Provinces);
		Assert.Equal(new[] { 0, 1 }, new[] { network.Areas[0].Number, network.Areas[1].Number });
	}

	/// <summary>
	/// A world of two sides, puppets, ports and pockets, made in a fresh fixture: what the making with the kept arrays is
	/// set beside.
	/// </summary>
	private static (CGameState State, int Posen, int Kiel) Mixed()
	{
		var world = new SupplyNetworkTests();
		int berlin = world.Land(Ger, industry: 5);
		int kiel = world.Land(Ger, port: 3);
		int posen = world.Land(Pol);
		int warsaw = world.Land(Pol, industry: 5);
		int gdynia = world.Land(Pol, port: 2);
		int gap = world.Land(null);
		int pocket = world.Land(Pol, infra: 4);
		int hsinking = world.Land(Man, port: 1);
		int harbin = world.Land(Man);
		int roma = world.Land(Ita, industry: 2);
		int napoli = world.Land(Ita, port: 5, span: 70);
		world.Join(berlin, kiel, posen, warsaw, gdynia, gap, pocket, hsinking);
		world.Join(hsinking, harbin, roma, napoli);
		world.Join(berlin, posen);
		world.Country(Ger, berlin);
		world.Country(Pol, warsaw);
		world.Country(Man, hsinking, overlord: Ita);
		world.Country(Ita, roma, faction: "axis");
		CGameState state = world.State();
		state.Province(kiel).ControlOrder = CProvince.InGameControlOrder;
		state.CheckKept = true;                              // every kept step and shortcut set beside the whole work
		return (state, posen, kiel);
	}

	/// <summary>Everything a making gives, written out: each province's depot and distance, each area and group in order.</summary>
	private static string Written(CSupplyNetwork network)
	{
		var text = new System.Text.StringBuilder();
		for (int id = 0; id < network.ProvinceCount; id++)
		{
			text.Append($"{id}:{network.DepotOf(id)}/{network.DistanceOf(id)}/{network.HopsOf(id)}/{network.AreaOf(id)?.Number} ");
		}
		foreach (CSupplyArea area in network.Areas)
		{
			text.Append($"| {area.Number} {area.Controller} [{string.Join(",", area.Provinces)}] ports [{string.Join(",", area.Ports)}] ");
			text.Append($"beside [{string.Join(",", area.Neighbours.ConvertAll(other => other.Number))}] {area.IsLandlocked} {area.MayHoldDepot} ");
			text.Append($"group {network.Groups.IndexOf(area.Group!)} region {area.RegionGroup?.Order}");
		}
		foreach (CSupplyGroup group in network.Groups)
		{
			text.Append($"| depot {group.Depot} [{string.Join(",", group.Areas.ConvertAll(area => area.Number))}]");
		}
		return text.ToString();
	}

	[Fact]
	public void A_theatres_areas_are_in_the_networks_order_whatever_order_its_provinces_are_in()
	{
		(CGameState state, int posen, int kiel) = Mixed();
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		var theatre = new OpenHOI3.Sim.Theatres.CTheatre(1, Pol);
		for (int id = state.Provinces.Count - 1; id > 0; id--)
		{
			theatre.AllProvinces.Add(id);
		}

		OpenHOI3.Sim.Theatres.CTheatreProvinces.RebuildAreas(state, theatre);

		var expected = network.Areas.FindAll(area => area.Provinces.Exists(theatre.AllProvinces.Contains));
		Assert.Equal(expected, theatre.Areas);
		Assert.True(theatre.Areas.Count > 3);
		Assert.Contains(network.AreaOf(posen), theatre.Areas);
		Assert.Contains(network.AreaOf(kiel), theatre.Areas);
	}

	[Fact]
	public void A_making_with_the_arrays_kept_from_the_last_gives_what_a_making_with_new_ones_gives()
	{
		// One game makes its network, then a province changes hands and it makes it again in the arrays it kept; another
		// game, the same with the change already made, makes its first. Each change of the kind a war makes, one after
		// another.
		(CGameState kept, int posen, int kiel) = Mixed();
		CSupplyNetworks.Build(kept);
		var changes = new System.Action<CGameState>[]
		{
			state => state.Province(posen).Controller = Ger,
			state => state.Province(kiel).Controller = Pol,
			state => state.Province(posen).Controller = Pol,
			state => state.Country(Ger)!.ActingCapital = kiel,
			// What is built, with nothing changing hands: the most infrastructure and the largest port are worked out again.
			state => state.Province(kiel).SetBuildingLevel(NavalBase, CFixedPoint.FromInt(6)),
			state => state.Province(posen).SetBuildingLevel(Infra, CFixedPoint.FromInt(1)),
			state => state.Province(posen).SetBuildingLevel(Infra, CFixedPoint.FromInt(10)),
			// Owned and not held: a depot's worth and its asking read the owner.
			state => state.Province(posen).Owner = Ger,
			// Roads worn, with nothing changing hands: a step kept from the last making is worked out again.
			state => state.Province(posen).Modifier.Set(CSupplyFigures.Infrastructure, new CFixedPoint(250)),
			state => state.Province(kiel).Modifier.Set(CSupplyFigures.Infrastructure, new CFixedPoint(400)),
		};
		var distances = new List<string>();
		for (int made = 0; made < changes.Length; made++)
		{
			changes[made](kept);
			(CGameState fresh, _, _) = Mixed();
			for (int at = 0; at <= made; at++)
			{
				changes[at](fresh);
			}
			string written = Written(CSupplyNetworks.Build(kept));
			Assert.Equal(Written(CSupplyNetworks.Build(fresh)), written);
			distances.Add(written);
		}
		Assert.NotEqual(distances[^2], distances[^1]);           // the roads moved the distances
		Assert.NotEqual(distances[^3], distances[^2]);
	}

	/// <summary>
	/// Germany holds a block of Poland's across the sea, a group no capital decides, scored province by province; Poland
	/// and Italy elsewhere. What a making with what the last one worked out is set beside.
	/// </summary>
	private static (CGameState State, int[] Block, int Border) Occupied()
	{
		var world = new SupplyNetworkTests();
		int berlin = world.Land(Ger, industry: 5);
		int one = world.Land(Ger, infra: 6, port: 2, owner: Pol);
		int two = world.Land(Ger, infra: 6, port: 3, owner: Pol);
		int three = world.Land(Ger, infra: 10, owner: Pol);
		int warsaw = world.Land(Pol, industry: 5);
		int border = world.Land(Pol);
		int roma = world.Land(Ita, industry: 2);
		world.Join(one, two, three);
		world.Join(warsaw, border, roma);
		world.Country(Ger, berlin);
		world.Country(Pol, warsaw);
		world.Country(Ita, roma);
		CGameState state = world.State();
		state.CheckKept = true;                              // every making set beside one from nothing
		return (state, new[] { one, two, three }, border);
	}

	[Fact]
	public void A_depot_scored_whole_is_taken_again_only_while_nothing_its_scoring_reads_has_moved()
	{
		(CGameState kept, int[] block, int border) = Occupied();
		CSupplyNetwork first = CSupplyNetworks.Build(kept);
		Assert.Equal(block[1], first.DepotOf(block[2]));     // the larger port, worth its level near every province
		var changes = new System.Action<CGameState>[]
		{
			// Elsewhere: Germany's areas are taken again, and with them the block's depot.
			state => state.Province(border).Controller = Ita,
			// The block made its owner's home: no port of it counts, and the most infrastructure decides.
			state => state.Country(Pol)!.ActingCapital = block[1],
			state => state.Province(border).Controller = Pol,
			// Its owner changed, and with it whose home it is.
			state => state.Province(block[0]).Owner = Ita,
			state => state.Province(block[1]).Owner = Ita,
			state => state.Province(block[2]).Owner = Ita,
		};
		var depots = new List<int>();
		for (int made = 0; made < changes.Length; made++)
		{
			changes[made](kept);
			(CGameState fresh, _, _) = Occupied();
			for (int at = 0; at <= made; at++)
			{
				changes[at](fresh);
			}
			CSupplyNetwork network = CSupplyNetworks.Build(kept);
			Assert.Equal(Written(CSupplyNetworks.Build(fresh)), Written(network));
			depots.Add(network.DepotOf(block[2]));
		}
		// The home's ports count for nothing; a province owned by another again, its port counts near it.
		Assert.Equal(new[] { block[1], block[2], block[2], block[1], block[1], block[1] }, depots);
	}

	[Fact]
	public void Two_makings_that_agree_digest_alike_and_where_two_part_is_told()
	{
		(CGameState state, int posen, _) = Mixed();
		CSupplyNetwork one = CSupplyNetworks.Build(state);
		CSupplyNetwork two = CSupplyNetworks.Build(state);
		Assert.Null(CSupplyDigest.Difference(one, two));
		Assert.Equal(CSupplyDigest.Of(one), CSupplyDigest.Of(two));

		state.Province(posen).Controller = Ger;
		CSupplyNetwork three = CSupplyNetworks.Build(state);

		Assert.NotEqual(CSupplyDigest.Of(one), CSupplyDigest.Of(three));
		Assert.StartsWith("provinces", CSupplyDigest.Difference(one, three));
	}

	// --- days out of supply (supply.md, section 18) ---

	[Fact]
	public void A_day_drawing_on_no_depot_counts_one_more_and_a_day_drawing_on_one_sets_it_to_nought()
	{
		int roma = Land(Ita, industry: 5);
		int oasis = Land(Ita, infra: 4);
		Country(Ita, roma);
		CGameState state = State();

		COutOfSupplyDays.RunDaily(state, state.Province(oasis));
		COutOfSupplyDays.RunDaily(state, state.Province(oasis));
		COutOfSupplyDays.RunDaily(state, state.Province(roma));

		Assert.Equal(2, state.Province(oasis).OutOfSupplyDays);
		Assert.Equal(0, state.Province(roma).OutOfSupplyDays);
	}

	[Fact]
	public void The_first_day_out_in_an_area_with_no_port_draws_for_on_encirclement_and_a_later_day_does_not()
	{
		int roma = Land(Ita, industry: 5);
		int oasis = Land(Ita, infra: 4);
		Country(Ita, roma);
		CGameState state = State();

		long before = state.Random.Draws;
		COutOfSupplyDays.RunDaily(state, state.Province(oasis));
		Assert.Equal(before + 1, state.Random.Draws);
		COutOfSupplyDays.RunDaily(state, state.Province(oasis));
		Assert.Equal(before + 1, state.Random.Draws);
	}

	[Fact]
	public void Land_taken_out_of_supply_is_counted_at_the_hours_end_so_its_first_day_is_past_one()
	{
		int berlin = Land(Ger, industry: 5);
		int posen = Land(Pol, infra: 4);
		int warsaw = Land(Pol, industry: 5);
		Join(posen, warsaw);
		Country(Ger, berlin);
		Country(Pol, warsaw);
		CGameState state = State();
		CProvince taken = state.Province(posen);
		COutOfSupplyDays.Enter(state);
		Assert.Equal(0, taken.OutOfSupplyDays);                        // Poland's, beside its capital

		// Taken by a country with no land beside it: a pocket, counted at the hour's end.
		taken.Controller = Ger;
		Assert.True(taken.ControllerChanged);
		COutOfSupplyDays.CountChangesOfHands(state);
		Assert.Equal(1, taken.OutOfSupplyDays);
		Assert.False(taken.ControllerChanged);

		// So its day makes it two, and fires nothing.
		long before = state.Random.Draws;
		COutOfSupplyDays.RunDaily(state, taken);
		Assert.Equal(2, taken.OutOfSupplyDays);
		Assert.Equal(before, state.Random.Draws);
	}

	[Fact]
	public void Entering_counts_every_province_once_more_on_what_the_history_counted()
	{
		int roma = Land(Ita, industry: 5);
		int oasis = Land(Ita, infra: 4);
		int nobody = Land(null, infra: 4);
		Country(Ita, roma);
		CGameState state = State();
		// The history's replay counted one for each change of controller it made (the loader's; supply.md, section 18).
		state.Province(oasis).OutOfSupplyDays = 2;
		state.Province(roma).OutOfSupplyDays = 1;

		COutOfSupplyDays.Enter(state);

		Assert.Equal(3, state.Province(oasis).OutOfSupplyDays);
		Assert.Equal(1, state.Province(nobody).OutOfSupplyDays);
		Assert.Equal(0, state.Province(roma).OutOfSupplyDays);
	}
}
