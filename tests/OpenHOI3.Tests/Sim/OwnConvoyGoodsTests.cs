using System;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// What a convoy with more ships than it wants loads, against <c>docs/mechanics/ownconvoys.md</c>, section 2: never more than
/// lies there, so that no convoy makes goods or loses any.
/// </summary>
public class OwnConvoyGoodsTests : COwnConvoyWorld
{
	public OwnConvoyGoodsTests()
	{
	}

	private OwnConvoyGoodsTests(int seas, bool chosen = true)
		: base(seas, chosen)
	{
	}

	private long Lies(int province, EGoods goods) => _state.Province(province).Pool[goods].Raw;

	private void Put(int province, EGoods goods, int amount) => _state.Province(province).Pool[goods] = CFixedPoint.FromInt(amount);

	/// <summary>Everything of a good in the world, which is all in the provinces: a stockpile is the capital's.</summary>
	private long InTheWorld(EGoods goods) => _provinces.Sum(province => province.Pool[goods].Raw);

	private void Sail(CConvoy convoy) => CConvoyDelivery.Run(_state, CSupplyNetworks.Refresh(_state), convoy);

	[Fact]
	public void A_run_for_resources_with_three_times_its_ships_brings_home_what_was_yielded_and_no_more()
	{
		_germany.AutoSupplyConvoys = false;
		_germany.Transports = 6;
		Yield(_inland, 10);
		CConvoy own = Own(_tsingtao, _kiel, supplies: false);
		Day();
		// With the sharing out switched off nobody takes the four too many off it.
		_germany.AutoMaintainConvoys = false;
		own.Transports = 6;
		Assert.Equal((6, 2), (own.Transports, CConvoyRules.DesiredTransports(_state, own)));

		for (int day = 2; day < 12; day++)
		{
			Day();
			Assert.Equal(10_000, own.Daily[EGoods.Metal].Raw);
			Assert.Equal(10_000, Lies(_tsingtao, EGoods.Metal));
			Assert.Equal((day - 1) * 10_000, Lies(_berlin, EGoods.Metal));
		}
	}

	[Theory]
	[InlineData(EGoods.Supplies)]
	[InlineData(EGoods.Fuel)]
	public void Supplies_and_fuel_out_of_a_small_stockpile_empty_it_and_go_no_further(EGoods goods)
	{
		CConvoy own = Own(_kiel, _tsingtao);
		own.Transports = 6;
		Put(_berlin, goods, 10);
		_state.Province(_tsingtao).SupplyDrawn[goods] = CFixedPoint.FromInt(100);

		Sail(own);

		Assert.Equal((0, 10_000, 10_000), (Lies(_berlin, goods), Lies(_tsingtao, goods), own.Daily[goods].Raw));
	}

	[Fact]
	public void A_raided_convoy_carries_by_the_ships_it_has_left_and_leaves_the_rest()
	{
		CConvoy own = Own(_tsingtao, _kiel, supplies: false);
		own.Transports = 6;
		Put(_tsingtao, EGoods.Metal, 10);

		// Three sunk of six: still more than the two it wants.
		CConvoyLosses.Lose(_state, own, transports: 3, escorts: 0);
		Sail(own);
		Assert.Equal((0, 10_000), (Lies(_tsingtao, EGoods.Metal), Lies(_berlin, EGoods.Metal)));

		// Two more, and it is at half strength.
		CConvoyLosses.Lose(_state, own, transports: 2, escorts: 0);
		Put(_tsingtao, EGoods.Metal, 10);
		Sail(own);
		Assert.Equal((5_000, 15_000), (Lies(_tsingtao, EGoods.Metal), Lies(_berlin, EGoods.Metal)));
	}

	[Fact]
	public void From_a_harbour_that_holds_less_than_nothing_nothing_is_loaded()
	{
		CConvoy own = Own(_tsingtao, _kiel, supplies: false);
		own.Transports = 6;
		Put(_tsingtao, EGoods.Metal, -5);
		Put(_berlin, EGoods.Metal, 50);

		Sail(own);

		Assert.Equal((-5_000, 50_000, 0), (Lies(_tsingtao, EGoods.Metal), Lies(_berlin, EGoods.Metal), own.Daily[EGoods.Metal].Raw));
	}

	[Theory]
	[InlineData(true, true, 10_000)]
	[InlineData(false, true, 10_000)]
	// Without the choice it is the original's, which holds the load to nothing (convoys.md, section 2).
	[InlineData(false, false, 90_000)]
	public void Where_the_number_wanted_falls_below_the_ships_on_it_no_more_is_loaded_than_lies_there(bool own, bool chosen, long loaded)
	{
		var world = new OwnConvoyGoodsTests(24, chosen);
		CConvoy convoy = world.Make(world._tsingtao, world._kiel, supplies: false, own);
		convoy.Transports = CConvoyRules.DesiredTransports(world._state, convoy);
		Assert.Equal(9, convoy.Transports);
		world.Put(world._tsingtao, EGoods.Metal, 10);

		// The harbour it ends in is bombed down to a level of its ten: one transport is wanted now.
		world._state.Province(world._kiel).SetBuildingLevel(NavalBase, CFixedPoint.FromInt(1));
		Assert.Equal(1, CConvoyRules.DesiredTransports(world._state, convoy));
		world.Sail(convoy);

		Assert.Equal(loaded, convoy.Daily[EGoods.Metal].Raw);
		Assert.Equal(10_000 - loaded, world.Lies(world._tsingtao, EGoods.Metal));
	}

	[Fact]
	public void One_given_back_to_automatic_with_its_ships_still_on_it_makes_nothing_either()
	{
		_germany.AutoSupplyConvoys = false;
		_germany.Transports = 6;
		Yield(_inland, 10);
		CConvoy own = Own(_tsingtao, _kiel, supplies: false);
		Day();
		own.Transports = 6;
		// With the sharing out switched off nobody takes the four too many off it.
		_germany.AutoMaintainConvoys = false;
		new CSetConvoyOwnCommand(Ger, own.Id, own: false).Execute(_state);

		for (int day = 2; day < 12; day++)
		{
			Day();
			Assert.Equal((6, 10_000L), (own.Transports, own.Daily[EGoods.Metal].Raw));
		}
	}

	[Fact]
	public void Over_many_days_of_every_kind_of_convoy_the_world_holds_what_it_held_and_what_it_yielded()
	{
		var goods = new[] { EGoods.Supplies, EGoods.Fuel, EGoods.Metal, EGoods.Energy };
		_germany.Transports = 30;
		_germany.Escorts = 10;
		Put(_berlin, EGoods.Supplies, 300);
		Put(_berlin, EGoods.Fuel, 40);
		Yield(_inland, 10);
		_state.Province(_second).CurrentProducing[EGoods.Energy] = CFixedPoint.FromInt(7);
		CConvoy supplies = Own(_kiel, _tsingtao);
		CConvoy resources = Own(_second, _hamburg, supplies: false);
		long[] held = goods.Select(InTheWorld).ToArray();
		int[] manned = { 8, 1, 0, 20, 2, 5 };

		for (int day = 0; day < 60; day++)
		{
			supplies.Transports = manned[day / 4 % manned.Length];
			resources.Transports = manned[day / 3 % manned.Length];
			Ask(day % 9);
			_state.Province(_hamburg).Controller = day % 20 < 3 ? Pol : Ger;
			Day();
			held[2] += 10_000;
			held[3] += 7_000;

			Assert.Equal(held, goods.Select(InTheWorld));
			Assert.All(_provinces, province => Assert.All(goods, each => Assert.True(province.Pool[each].Raw >= 0, $"{province.Name} {each} on day {day}")));
		}
		// And it did sail.
		Assert.True(Lies(_berlin, EGoods.Metal) > 300_000);
		Assert.True(Lies(_tsingtao, EGoods.Supplies) + Lies(_second, EGoods.Supplies) > 0);
	}
}
