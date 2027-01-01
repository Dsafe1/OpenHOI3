using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>A country's own convoys in the day, against <c>docs/mechanics/ownconvoys.md</c>, section 2.</summary>
public class OwnConvoyTests : COwnConvoyWorld
{
	public OwnConvoyTests()
	{
	}

	private OwnConvoyTests(int seas, bool chosen = true)
		: base(seas, chosen)
	{
	}

	// --- what automatic may not do, and what it still does ---

	[Fact]
	public void An_own_convoy_nothing_is_asked_of_stays_where_an_automatic_one_goes()
	{
		War();
		CConvoy own = Own(_kiel, _tsingtao);
		CConvoy automatic = Make(_kiel, _second, supplies: true);

		for (int day = 0; day < 10; day++)
		{
			Day();
		}

		Assert.Equal(new[] { own }, _germany.Convoys);
		Assert.DoesNotContain(automatic, _germany.Convoys);
	}

	[Fact]
	public void An_own_convoy_meets_a_blocks_need_only_as_far_as_it_is_manned()
	{
		var world = new OwnConvoyTests(24);
		world.War();
		world.Ask(50);
		CConvoy own = world.Own(world._kiel, world._tsingtao);
		Assert.Equal(9, CConvoyRules.DesiredTransports(world._state, own));

		// Three ships of nine meet twenty of the fifty, so automatic sends to the other harbour too.
		own.Transports = 3;
		world.MaintainSupplies();
		Assert.Equal(new[] { world._tsingtao, world._second }, world._germany.Convoys.Select(convoy => convoy.End));
	}

	[Theory]
	[InlineData(9, 1)]
	[InlineData(3, 2)]
	public void One_just_made_is_counted_by_the_ships_the_same_nights_sharing_gives_it(int free, int convoys)
	{
		var world = new OwnConvoyTests(24);
		world.War();
		world.Ask(50);
		world.Own(world._kiel, world._tsingtao);
		world._germany.Transports = free;

		world.MaintainSupplies();

		Assert.Equal(convoys, world._germany.Convoys.Count);
	}

	[Fact]
	public void One_fully_manned_or_more_meets_what_its_harbour_lands_and_no_more()
	{
		War();
		Ask(50);
		CConvoy own = Own(_kiel, _tsingtao);
		own.Transports = 2;
		MaintainSupplies();
		Assert.Single(_germany.Convoys);

		// Twenty ships do not make the harbour land more than sixty.
		own.Transports = 20;
		Ask(70);
		MaintainSupplies();
		Assert.Equal(2, _germany.Convoys.Count);
	}

	[Fact]
	public void An_automatic_convoy_is_counted_whole_though_empty_as_the_original_does()
	{
		War();
		Ask(50);
		Make(_kiel, _tsingtao, supplies: true);

		MaintainSupplies();

		Assert.Single(_germany.Convoys);
	}

	[Fact]
	public void Of_two_convoys_to_one_harbour_the_automatic_goes_at_once_and_its_ships_come_over()
	{
		War();
		Ask(50);
		CConvoy automatic = Make(_kiel, _tsingtao, supplies: true);
		_germany.Transports = 2;
		Day();
		Assert.Equal(2, automatic.Transports);

		CConvoy own = Own(_hamburg, _tsingtao);
		Day();

		Assert.Equal(new[] { own }, _germany.Convoys);
		Assert.Equal((2, 0), (own.Transports, _germany.Transports));

		// And at peace, where with nothing asked every harbour gets one, that harbour gets no second.
		_state.Wars.Clear();
		Ask(0);
		Day();
		Assert.Equal(new[] { _tsingtao, _second }, _germany.Convoys.Select(convoy => convoy.End));
	}

	[Fact]
	public void Automatic_feeds_the_harbour_while_the_own_convoy_cannot_sail_and_gives_way_again()
	{
		War();
		Ask(50);
		CConvoy own = Own(_hamburg, _tsingtao);
		_germany.Transports = 2;
		Day();
		Assert.Equal(2, own.Transports);

		_state.Province(_hamburg).Controller = Pol;
		Day();
		CConvoy automatic = Assert.Single(_germany.Convoys, convoy => convoy != own);
		Assert.Equal((_kiel, _tsingtao), (automatic.Start, automatic.End));
		Assert.Equal((0, 2), (own.Transports, automatic.Transports));

		_state.Province(_hamburg).Controller = Ger;
		Day();
		Assert.Equal(new[] { own }, _germany.Convoys);
		Assert.Equal(2, own.Transports);
	}

	[Fact]
	public void With_automatic_switched_off_and_on_again_the_own_convoy_is_the_one_that_stays()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		_germany.Transports = 10;
		_germany.AutoSupplyConvoys = false;
		_germany.AutoResourceConvoys = false;

		// Off: nothing is made or ended, one made by hand beside the own one neither, and the ships are still shared out.
		CConvoy byHand = Make(_hamburg, _tsingtao, supplies: true);
		Day();
		Assert.Equal(new[] { own, byHand }, _germany.Convoys);
		Assert.Equal((2, 2), (own.Transports, byHand.Transports));

		// On: the one made by hand gives way, the other harbour gets its own, and the own convoy stands.
		_germany.AutoSupplyConvoys = true;
		Day();
		Assert.Equal(2, _germany.Convoys.Count);
		Assert.Same(own, _germany.Convoys[0]);
		Assert.Equal(_second, _germany.Convoys[1].End);

		// With the sharing out off nobody's ships are moved, an own one's neither: the player gives and takes them.
		_germany.AutoMaintainConvoys = false;
		(own.Transports, _germany.Convoys[1].Transports) = (1, 1);
		own.Escorts = 3;
		Day();
		Assert.Equal((1, 3, 1), (own.Transports, own.Escorts, _germany.Convoys[1].Transports));
	}

	// --- ships ---

	[Fact]
	public void An_own_convoy_is_filled_first_and_left_short_keeps_what_it_has()
	{
		var world = new OwnConvoyTests(24);
		CConvoy own = world.Own(world._kiel, world._tsingtao);
		CConvoy automatic = world.Make(world._kiel, world._second, supplies: true);
		world._germany.Transports = 3;

		world.Share();
		Assert.Equal((3, 0, 0), (own.Transports, automatic.Transports, world._germany.Transports));
		Assert.Equal(9 + automatic.TransportsWanted, world._germany.TransportsNeeded);

		// One more day, one more ship: it goes to the own convoy, which was never emptied.
		world._germany.Transports = 1;
		world.Share();
		Assert.Equal((4, 0), (own.Transports, world._germany.Transports));

		world._germany.Transports = 50;
		world.Share();
		Assert.Equal((9, automatic.TransportsWanted), (own.Transports, automatic.Transports));
	}

	[Fact]
	public void Own_convoys_are_served_in_the_order_of_the_list()
	{
		CConvoy first = Own(_kiel, _tsingtao);
		CConvoy second = Own(_kiel, _second);
		_germany.Transports = 3;

		Share();

		Assert.Equal((2, 1), (first.Transports, second.Transports));
	}

	[Fact]
	public void One_over_what_it_wants_gives_the_rest_back()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		own.Transports = 7;
		Share();
		Assert.Equal((2, 5), (own.Transports, _germany.Transports));
	}

	[Theory]
	[InlineData(4, false)]
	[InlineData(24, false)]
	[InlineData(24, true)]
	public void An_own_convoy_is_given_what_an_automatic_one_on_the_same_way_is(int seas, bool war)
	{
		(int, int, int, int) Given(bool own)
		{
			var world = new OwnConvoyTests(seas);
			CConvoy convoy = world.Make(world._kiel, world._tsingtao, supplies: true, own);
			convoy.LastAttackHour = world._state.TotalHours;
			world._germany.Transports = 50;
			world._germany.Escorts = 50;
			if (war)
			{
				world.War();
			}
			world.Share();
			world.Share();
			return (convoy.Transports, convoy.TransportsWanted, convoy.Escorts, convoy.EscortsWanted);
		}

		Assert.Equal(Given(own: false), Given(own: true));
	}

	[Fact]
	public void The_poorest_run_for_resources_gives_its_ships_up_for_an_own_convoy_that_is_short()
	{
		Yield(_inland, 3);
		CConvoy resources = Make(_tsingtao, _kiel, supplies: false);
		resources.Transports = 2;
		CConvoy own = Own(_kiel, _tsingtao);

		Share();

		Assert.Equal((2, 0), (own.Transports, resources.Transports));
	}

	[Fact]
	public void A_run_for_resources_with_nothing_to_load_is_idle()
	{
		CConvoy own = Own(_tsingtao, _kiel, supplies: false);
		own.Transports = 3;
		Share();
		Assert.Equal((0, 3), (own.Transports, _germany.Transports));
	}





	// --- when things go wrong ---

	[Fact]
	public void A_lost_port_leaves_an_own_convoy_standing_without_ships_until_it_is_won_back()
	{
		_state.Province(_berlin).Pool[EGoods.Supplies] = CFixedPoint.FromInt(1000);
		Ask(5);
		CWar war = War();
		CConvoy own = Own(_kiel, _tsingtao);
		_germany.Transports = 2;
		Day();
		Day();
		Assert.True(own.Daily[EGoods.Supplies] > CFixedPoint.Zero);

		_state.Province(_tsingtao).Controller = Pol;
		for (int day = 0; day < 10; day++)
		{
			Day();
		}
		Assert.Contains(own, _germany.Convoys);
		Assert.Equal((0, 2), (own.Transports, AllTransports));

		// Won back: manned again the same night, and the next day it sails.
		_state.Province(_tsingtao).Controller = Ger;
		_state.Province(_tsingtao).Pool[EGoods.Supplies] = CFixedPoint.Zero;
		Ask(5);
		Day();
		Assert.Equal(2, own.Transports);
		Day();
		Assert.True(own.Daily[EGoods.Supplies] > CFixedPoint.Zero);

		// Peace changes nothing of it.
		_state.Wars.Remove(war);
		Day();
		Assert.Contains(own, _germany.Convoys);
		Assert.Equal(2, own.Transports);
	}

	[Fact]
	public void An_automatic_convoy_goes_with_its_port()
	{
		War();
		Make(_kiel, _tsingtao, supplies: true);
		_state.Province(_tsingtao).Controller = Pol;

		Day();

		Assert.Empty(_germany.Convoys);
	}

	[Fact]
	public void A_harbour_handed_to_a_puppet_is_no_end_for_an_own_supply_convoy()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		CSupplyNetwork network = CSupplyNetworks.Refresh(_state);
		Assert.True(COwnConvoys.CanSail(_state, network, own));

		_state.Country(Pol)!.Overlord = Ger;
		_state.Province(_tsingtao).Controller = Pol;

		Assert.False(COwnConvoys.CanSail(_state, CSupplyNetworks.Refresh(_state), own));
	}

	[Fact]
	public void An_own_resource_convoy_may_fetch_from_a_puppet_and_stands_still_once_the_puppet_is_free()
	{
		CCountry puppet = _state.Country(Pol)!;
		puppet.Overlord = Ger;
		foreach (int id in new[] { _tsingtao, _inland, _second })
		{
			_state.Province(id).Controller = Pol;
		}
		Yield(_inland, 3);
		_germany.AutoSupplyConvoys = false;
		_germany.Transports = 1;
		CConvoy own = Own(_tsingtao, _kiel, supplies: false);
		Day();
		Assert.Equal(1, own.Transports);

		puppet.Overlord = null;
		Day();
		Assert.Equal(new[] { own }, _germany.Convoys);
		Assert.Equal((0, 1), (own.Transports, _germany.Transports));
	}

	[Fact]
	public void With_the_capital_moved_neither_kind_sails_the_wrong_way_about()
	{
		Yield(_inland, 3);
		CConvoy supplies = Own(_kiel, _tsingtao);
		CConvoy resources = Own(_tsingtao, _kiel, supplies: false);
		_germany.Transports = 4;
		Share();
		Assert.Equal((2, 2), (supplies.Transports, resources.Transports));

		_germany.Capital = _tsingtao;
		CSupplyNetwork network = CSupplyNetworks.Refresh(_state);
		Assert.False(COwnConvoys.CanSail(_state, network, supplies));
		Assert.False(COwnConvoys.CanSail(_state, network, resources));
		Share();
		Assert.Equal((0, 0, 4), (supplies.Transports, resources.Transports, _germany.Transports));

		_germany.Capital = _berlin;
		Share();
		Assert.Equal((2, 2, 0), (supplies.Transports, resources.Transports, _germany.Transports));
	}

	[Fact]
	public void A_convoy_with_no_way_is_looked_at_again_on_one_day_in_seven()
	{
		CProvinceEdge[] open = _state.Province(_seas[1]).Edges.ToArray();
		_state.Province(_seas[1]).Edges = Array.Empty<CProvinceEdge>();
		CConvoy own = Own(_kiel, _tsingtao);
		CConvoy automatic = Make(_kiel, _second, supplies: true);
		Assert.Empty(own.Path);
		_state.Province(_seas[1]).Edges = open;

		int days = 0;
		while (own.Path.Count == 0 && days < 20)
		{
			_state.SetClock(_state.TotalHours + CGameState.HoursPerDay);
			CConvoyDay.Sail(_state);
			days++;
		}

		Assert.InRange(days, 1, 7);
		Assert.Equal(6, own.Path.Count);
		// The original never looks again for one that had none.
		Assert.Empty(automatic.Path);
	}

	[Fact]
	public void A_country_with_no_land_left_loses_its_own_convoys_too()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		own.Transports = 2;
		foreach (CProvince province in _provinces.Where(province => province.Controller == Ger && province.Id != _inland))
		{
			province.Controller = Pol;
		}
		CConvoyDay.Sail(_state);
		Assert.Single(_germany.Convoys);

		_state.Province(_inland).Controller = Pol;
		CConvoyDay.Sail(_state);
		Assert.Empty(_germany.Convoys);
		Assert.Equal(2, _germany.Transports);
	}

	[Fact]
	public void In_Arcade_an_own_supply_convoy_goes_as_the_others_do()
	{
		Own(_kiel, _tsingtao);
		_state.GamePlay.GameMode = OpenHOI3.Sim.Settings.CGamePlaySettings.ArcadeMode;
		MaintainSupplies();
		Assert.Single(_germany.Convoys);

		_state.SetClock(_state.TotalHours + 4 * CGameState.HoursPerDay);
		MaintainSupplies();

		Assert.Empty(_germany.Convoys);
	}

	// --- resources ---

	[Fact]
	public void A_blocks_yield_is_gathered_where_the_own_convoy_loads_and_the_automatic_one_goes()
	{
		_germany.AutoSupplyConvoys = false;
		_germany.Transports = 10;
		Yield(_inland, 3);
		Day();
		CConvoy automatic = Assert.Single(_germany.Convoys);
		Assert.Equal(_tsingtao, automatic.Start);
		Assert.Equal(CFixedPoint.FromInt(3), _state.Province(_tsingtao).Pool[EGoods.Metal]);

		// The own one loads in the other harbour of the block. What waited in the first is moved with the day's gathering.
		CConvoy own = Own(_second, _kiel, supplies: false);
		CResources.GatherCutOff(_state);
		CConvoyDay.Maintain(_state);
		Assert.Equal(new[] { own }, _germany.Convoys);
		Assert.Equal(CFixedPoint.Zero, _state.Province(_tsingtao).Pool[EGoods.Metal]);
		Assert.Equal(CFixedPoint.FromInt(6), _state.Province(_second).Pool[EGoods.Metal]);
		Assert.Equal(own.TransportsWanted, own.Transports);

		// And it brings it home.
		long carried = 6000 * CConvoyRules.Efficiency(_state, own) / CFixedPoint.Scale;
		CConvoyDay.Sail(_state);
		Assert.Equal(carried, _state.Province(_berlin).Pool[EGoods.Metal].Raw);
	}

	[Fact]
	public void While_an_own_resource_convoy_cannot_sail_its_block_is_served_as_if_it_were_not_there()
	{
		_germany.AutoSupplyConvoys = false;
		_germany.Transports = 10;
		Yield(_inland, 3);
		CConvoy own = Own(_second, _hamburg, supplies: false);
		_state.Province(_hamburg).Controller = Pol;

		Day();

		CConvoy automatic = Assert.Single(_germany.Convoys, convoy => convoy != own);
		Assert.Equal((_tsingtao, _kiel), (automatic.Start, automatic.End));
		Assert.Equal(CFixedPoint.FromInt(3), _state.Province(_tsingtao).Pool[EGoods.Metal]);

		_state.Province(_hamburg).Controller = Ger;
		Day();
		Assert.Equal(new[] { own }, _germany.Convoys);
		Assert.True(_state.Province(_second).Pool[EGoods.Metal] > CFixedPoint.Zero);
		Assert.Equal(CFixedPoint.Zero, _state.Province(_tsingtao).Pool[EGoods.Metal]);
	}

	// --- the choice ---

	[Fact]
	public void Without_the_choice_the_mark_is_not_read()
	{
		var marked = new OwnConvoyTests(4, chosen: false);
		var plain = new OwnConvoyTests(4, chosen: false);
		foreach (OwnConvoyTests world in new[] { marked, plain })
		{
			bool own = world == marked;
			world.War();
			world.Yield(world._inland, 3);
			world._germany.Transports = 5;
			world._germany.Escorts = 5;
			world.Make(world._kiel, world._tsingtao, supplies: true, own);
			world.Make(world._second, world._hamburg, supplies: false, own);
			for (int day = 0; day < 10; day++)
			{
				world.Ask(day < 5 ? 50 : 0);
				world.Day();
			}
		}

		Assert.Equal(Told(plain), Told(marked));
		// The supply convoy, asked for nothing any more, went like any other.
		Assert.DoesNotContain(marked._germany.Convoys, convoy => convoy.IsSupply);

		static string Told(OwnConvoyTests world) => string.Join("; ", world._germany.Convoys.Select(convoy =>
			$"{convoy} {convoy.Escorts}/{convoy.EscortsWanted}")) + $" | {world._germany.Transports} {world._germany.Escorts} {world._germany.TransportsNeeded}"
			+ string.Concat(world._provinces.Select(province => " " + province.Pool[EGoods.Metal].Raw));
	}

	[Fact]
	public void A_trade_convoy_is_never_an_own_one()
	{
		var carries = new bool[CGoodsPool.Count];
		carries[(int)EGoods.Metal] = true;
		CConvoy trade = CConvoyMaker.CreateTrade(_state, _germany, _tsingtao, _kiel, carries);
		trade.IsOwn = true;

		Assert.False(COwnConvoys.IsOwn(_state, trade));
	}
}
