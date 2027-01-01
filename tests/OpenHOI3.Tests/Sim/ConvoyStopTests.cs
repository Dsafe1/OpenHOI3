using System;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Tests.Sim;

/// <summary>Why a convoy does not sail, a test a reason, against the rules the day goes by (<c>docs/mechanics/ownconvoys.md</c>, section 7).</summary>
public class ConvoyStopTests : COwnConvoyWorld
{
	public ConvoyStopTests()
	{
		_state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), new[] { EChoice.OwnConvoys, EChoice.ConvoySeaMarks }));
		_germany.Transports = 9;
	}

	private CConvoyStop Of(CConvoy convoy) => CConvoyStop.Of(_state, CSupplyNetworks.Refresh(_state), convoy);

	private CConvoy Manned(CConvoy convoy)
	{
		convoy.Transports = 2;
		return convoy;
	}

	/// <summary>What it says agrees with what the day does.</summary>
	private void StandsStill(CConvoy convoy) =>
		Assert.False(convoy.Transports > 0 && COwnConvoys.CanSail(_state, CSupplyNetworks.Refresh(_state), convoy));

	private void Mark(ESeaMark mark, params int[] seas) => new CMarkSeasCommand(Ger, seas, mark).Execute(_state);

	[Fact]
	public void One_that_sails_has_no_reason()
	{
		Assert.Equal(EConvoyStop.None, Of(Manned(Own(_kiel, _tsingtao))).Reason);
		Assert.Equal(EConvoyStop.None, Of(Manned(Make(_tsingtao, _kiel, supplies: false))).Reason);
	}

	[Fact]
	public void A_harbour_lost_is_named_with_who_holds_it()
	{
		CConvoy own = Manned(Own(_kiel, _tsingtao));
		_state.Province(_tsingtao).Controller = Pol;
		CConvoyStop stop = Of(own);
		Assert.Equal((EConvoyStop.PortLost, Pol), (stop.Reason, stop.Holder));
		Assert.Equal(new[] { _tsingtao }, stop.Provinces);
		War();
		Assert.Equal(EConvoyStop.PortEnemys, Of(own).Reason);
		_state.Province(_tsingtao).Controller = null;
		Assert.Equal(EConvoyStop.PortNobodys, Of(own).Reason);
		StandsStill(own);
	}

	[Fact]
	public void A_trades_harbour_may_be_anothers_and_not_an_enemys()
	{
		CConvoy trade = Manned(Make(_kiel, _tsingtao, supplies: false));
		trade.IsTrade = true;
		_state.Province(_tsingtao).Controller = Pol;
		Assert.Equal(EConvoyStop.None, Of(trade).Reason);
		War();
		Assert.Equal(EConvoyStop.PortEnemys, Of(trade).Reason);
		StandsStill(trade);
	}

	[Fact]
	public void Harbours_on_one_land_need_no_ship()
	{
		CConvoy convoy = Manned(Make(_hamburg, _kiel, supplies: false));
		Assert.Equal(EConvoyStop.SameLand, Of(convoy).Reason);
		StandsStill(convoy);
		// An own one asks for an end on the capital's land and one off it.
		Assert.Equal(EConvoyStop.Ends, Of(Manned(Own(_hamburg, _kiel, supplies: false))).Reason);
	}

	[Fact]
	public void The_seas_marked_never_are_named_and_whether_other_harbours_were_asked()
	{
		CConvoy own = Manned(Own(_kiel, _tsingtao));
		CConvoy automatic = Manned(Make(_kiel, _second, supplies: true));
		Mark(ESeaMark.Avoid, _seas[0]);
		Assert.Equal(EConvoyStop.None, Of(own).Reason);
		Mark(ESeaMark.Never, _seas[1], _seas[2]);
		CConvoyStop stop = Of(own);
		Assert.Equal((EConvoyStop.Never, false), (stop.Reason, stop.MayMove));
		Assert.Equal(new[] { _seas[1], _seas[2] }, stop.Provinces);
		_germany.AutoSupplyConvoys = true;
		Assert.Equal((EConvoyStop.Never, true), (Of(automatic).Reason, Of(automatic).MayMove));
		_germany.AutoSupplyConvoys = false;
		Assert.False(Of(automatic).MayMove);
		StandsStill(own);
		StandsStill(automatic);
	}

	[Fact]
	public void Water_an_enemy_closes_is_named_with_the_land_that_closes_it()
	{
		CConvoy own = Manned(Own(_kiel, _tsingtao));
		_state.Defines.Set(CMovementRules.MapSection, "BALTIC", CFixedPoint.FromInt(_seas[1]));
		_state.Defines.Set(CMovementRules.MapSection, "BALTIC_BLOCKER", CFixedPoint.FromInt(_warsaw));
		War();
		own.Path.Clear();
		CConvoyStop stop = Of(own);
		Assert.Equal((EConvoyStop.ClosedWater, _warsaw, Pol), (stop.Reason, stop.ClosedFrom, stop.Holder));
		Assert.Equal(new[] { _seas[1] }, stop.Provinces);
	}

	[Fact]
	public void Harbours_no_sea_joins_have_no_way()
	{
		CConvoy own = Manned(Own(_kiel, _tsingtao));
		own.Path.Clear();
		_state.Province(_seas[1]).Edges = Array.Empty<OpenHOI3.Sim.Provinces.CProvinceEdge>();
		Assert.Equal(EConvoyStop.NoWay, Of(own).Reason);
	}

	[Fact]
	public void A_way_open_again_is_taken_on_the_day_it_says()
	{
		CConvoy own = Manned(Own(_kiel, _tsingtao));
		own.Path.Clear();
		CConvoyStop stop = Of(own);
		Assert.Equal(EConvoyStop.WayOpenAgain, stop.Reason);
		Assert.InRange(stop.Days, 1, 7);
		for (int day = 1; day <= stop.Days; day++)
		{
			Assert.Empty(own.Path);
			Day();
		}
		Assert.NotEmpty(own.Path);
	}

	[Fact]
	public void One_without_ships_says_whose_part_it_is_to_give_it_some()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		own.Transports = 0;
		Assert.Equal(EConvoyStop.ShipsToCome, Of(own).Reason);
		_germany.Transports = 0;
		Assert.Equal(EConvoyStop.NoShipsFree, Of(own).Reason);
		// The switch is the automatic ones': an own one goes on getting its ships at midnight.
		_germany.AutoMaintainConvoys = false;
		Assert.Equal(EConvoyStop.NoShipsFree, Of(own).Reason);
		CConvoy byHand = Make(_kiel, _second, supplies: true);
		byHand.Transports = 0;
		Assert.Equal(EConvoyStop.ShipsByHand, Of(byHand).Reason);
		own.KeepTransports = 0;
		Assert.Equal(EConvoyStop.KeepsNone, Of(own).Reason);
	}

	[Fact]
	public void A_run_for_resources_from_a_land_that_yields_none_gets_no_ships()
	{
		CConvoy home = Make(_tsingtao, _kiel, supplies: false);
		home.Transports = 0;
		Assert.Equal(EConvoyStop.NothingToLoad, Of(home).Reason);
		Share();
		Assert.Equal(0, home.Transports);
		Yield(_inland, 3);
		Assert.Equal(EConvoyStop.ShipsToCome, Of(home).Reason);
		Share();
		Assert.True(home.Transports > 0);
	}

	[Fact]
	public void A_trade_called_off_takes_its_convoy_with_it()
	{
		CConvoy convoy = Manned(Make(_kiel, _tsingtao, supplies: false));
		convoy.Carries[(int)EGoods.Money] = true;
		Assert.Equal(EConvoyStop.TradeOver, Of(convoy).Reason);
		Day();
		Assert.DoesNotContain(convoy, _germany.Convoys);
	}
}
