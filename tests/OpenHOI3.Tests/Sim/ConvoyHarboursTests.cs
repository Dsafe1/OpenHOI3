using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Aid;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Trade;
using static OpenHOI3.Tests.Sim.ConvoySeaWorld;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The harbours a trade and a lend-lease convoy take by their owner's marks, against <c>docs/mechanics/ownconvoys.md</c>,
/// section 3. Britain has London on the Channel and Liverpool on the Irish Sea, America New York and Boston, each on a
/// water of its own; the ocean joins all four, and London and New York are what the trade's own rule takes.
/// </summary>
public class ConvoyHarboursTests
{
	private readonly int _channel, _irish, _ocean, _hudson, _bay, _london, _liverpool, _newYork, _boston;
	private readonly CGameState _state;
	private readonly CCountry _britain, _america;

	public ConvoyHarboursTests()
		: this(EChoice.ConvoySeaMarks, EChoice.OwnConvoys)
	{
	}

	private ConvoyHarboursTests(params EChoice[] choices)
	{
		var world = new ConvoySeaWorld();
		_channel = world.Sea(450);
		_irish = world.Sea(470, 200);
		_ocean = world.Sea(300);
		_hudson = world.Sea(100);
		_bay = world.Sea(90, 200);
		world.Join(_channel, _ocean);
		world.Join(_irish, _ocean, 30);
		world.Join(_ocean, _hudson);
		world.Join(_ocean, _bay, 30);
		_london = world.Port(Eng, _channel, 10);
		_liverpool = world.Port(Eng, _irish, 5);
		world.Join(_london, _liverpool);
		world.Capital(_london);
		_newYork = world.Port(Usa, _hudson, 10);
		_boston = world.Port(Usa, _bay, 5);
		world.Join(_newYork, _boston);
		world.Capital(_newYork);
		_state = world.State(choices);
		_britain = _state.Country(Eng)!;
		_america = _state.Country(Usa)!;
	}

	/// <summary>Britain buys America's metal: a route and its convoy, with ships on it.</summary>
	private CTradeRoute Trade()
	{
		CTradeTerms terms = CTradeTerms.None.With(fromBlock: true, EGoods.Money, 1000).With(fromBlock: false, EGoods.Metal, 5000);
		var route = CTradeRoutes.Make(_state, new CTradeDeal(Eng, Usa, terms), _state.TotalHours)!;
		route.Convoy!.Transports = 4;
		route.Convoy.Escorts = 1;
		route.Convoy.Daily[EGoods.Metal] = CFixedPoint.FromInt(5);
		return route;
	}

	private CConvoy LendLease()
	{
		CConvoy convoy = CConvoyMaker.CreateLendLease(_state, _britain, Usa, _newYork, _london);
		(convoy.Transports, convoy.LendLeaseEfficiency) = (3, 640);
		return convoy;
	}

	private void Mark(ESeaMark mark, params int[] seas) => new CMarkSeasCommand(Eng, seas, mark).Execute(_state);

	private (int, int) Ends => (_britain.Convoys[0].Start, _britain.Convoys[0].End);

	[Fact]
	public void A_trade_convoy_shut_in_sails_from_another_harbour_of_its_owners_and_stays_its_routes()
	{
		CTradeRoute route = Trade();
		CConvoy before = route.Convoy!;
		Assert.Equal((_london, _newYork), Ends);

		Mark(ESeaMark.Never, _channel);

		CConvoy after = Assert.Single(_britain.Convoys);
		Assert.Equal((_liverpool, _newYork), Ends);
		Assert.Equal(new[] { _liverpool, _irish, _ocean, _hudson, _newYork }, after.Path);
		Assert.Same(after, route.Convoy);
		Assert.Equal((before.Id, 4, 1, true, before.StartHour), (after.Id, after.Transports, after.Escorts, after.IsTrade, after.StartHour));
		Assert.Equal(before.Carries, after.Carries);
		Assert.Equal(CFixedPoint.FromInt(5), after.Daily[EGoods.Metal]);

		// The day's look at trade convoys finds it at its work, and the route is not ended for want of one.
		CConvoyDay.LookAtTradeConvoys(_state, _britain);
		CTradeRoutes.RunDaily(_state);
		Assert.Same(after, Assert.Single(_britain.Convoys));
		Assert.Same(route, Assert.Single(_state.TradeRoutes));

		Mark(ESeaMark.None, _channel);
		Assert.Equal((_london, _newYork), Ends);
		Assert.Same(_britain.Convoys[0], route.Convoy);
	}

	[Fact]
	public void Where_none_of_ours_has_a_way_it_goes_to_another_harbour_of_the_partners()
	{
		CTradeRoute route = Trade();

		Mark(ESeaMark.Never, _hudson);
		Assert.Equal((_london, _boston), Ends);

		Mark(ESeaMark.Never, _channel);
		Assert.Equal((_liverpool, _boston), Ends);
		Assert.Same(_britain.Convoys[0], route.Convoy);

		Mark(ESeaMark.Never, _ocean);
		Assert.Empty(_britain.Convoys[0].Path);                       // no harbour left: it stands, and its route with it
		Assert.Single(_state.TradeRoutes);

		Mark(ESeaMark.None, _channel, _hudson, _ocean);
		Assert.Equal((_london, _newYork), Ends);
	}

	[Fact]
	public void A_clear_way_from_another_harbour_comes_before_an_avoided_sea()
	{
		Trade();
		Mark(ESeaMark.Avoid, _channel);
		Assert.Equal((_liverpool, _newYork), Ends);

		// With no clear way from anywhere, the fewest avoided seas from ours to where it goes.
		Mark(ESeaMark.Avoid, _ocean);
		Assert.Equal((_liverpool, _newYork), Ends);
		Assert.Contains(_ocean, _britain.Convoys[0].Path);
	}

	[Fact]
	public void A_lend_lease_convoy_does_the_same_from_its_giver()
	{
		CConvoy before = LendLease();
		Mark(ESeaMark.Never, _channel);

		CConvoy after = Assert.Single(_britain.Convoys);
		Assert.Equal((_newYork, _liverpool), Ends);
		Assert.Equal(new[] { _newYork, _hudson, _ocean, _irish, _liverpool }, after.Path);
		Assert.Equal((before.Id, true, Usa, 640L, 3), (after.Id, after.IsLendLease, after.LendLeaseFrom!.Value, after.LendLeaseEfficiency, after.Transports));

		Mark(ESeaMark.Never, _hudson);
		Assert.Equal((_boston, _liverpool), Ends);
		Mark(ESeaMark.None, _channel, _hudson);
		Assert.Equal((_newYork, _london), Ends);
	}

	[Fact]
	public void One_agreed_on_while_seas_are_marked_starts_where_a_way_is()
	{
		Mark(ESeaMark.Never, _channel);

		CTradeRoute route = Trade();

		Assert.Equal((_liverpool, _newYork), Ends);
		Assert.Same(_britain.Convoys[0], route.Convoy);
		Assert.NotEmpty(route.Convoy!.Path);
	}

	[Fact]
	public void A_convoy_of_the_partners_and_one_that_sails_elsewhere_are_left_alone()
	{
		CTradeRoute route = Trade();
		new CMarkSeasCommand(Usa, new[] { _channel, _hudson }, ESeaMark.Never).Execute(_state);      // the seller's marks
		Mark(ESeaMark.Never, _irish);                                                                // and a sea it does not use
		Assert.Equal((_london, _newYork), Ends);
		Assert.Contains(_channel, route.Convoy!.Path);

		var without = new ConvoyHarboursTests(EChoice.OwnConvoys);
		CTradeRoute old = without.Trade();
		without._britain.SeaMarks[without._channel] = ESeaMark.Never;
		CConvoyLookAgain.One(without._state, CSupplyNetworks.Refresh(without._state), without._britain, old.Convoy!);
		Assert.Equal((without._london, without._newYork), without.Ends);
		Assert.Contains(without._channel, old.Convoy!.Path);
	}

	[Fact]
	public void One_that_stood_finds_another_harbour_at_its_weekly_look()
	{
		CTradeRoute route = Trade();
		Mark(ESeaMark.Never, _channel, _irish);
		Assert.Empty(route.Convoy!.Path);

		_britain.SeaMarks.Remove(_irish);                              // opened behind its back, as a strait or a harbour is
		for (int day = 0; day < 7; day++)
		{
			_state.SetClock(_state.TotalHours + CGameState.HoursPerDay);
			CConvoyDay.Sail(_state, CSupplyNetworks.Refresh(_state), _britain);
		}

		Assert.Equal((_liverpool, _newYork), Ends);
		Assert.Same(_britain.Convoys[0], route.Convoy);
	}

	[Fact]
	public void A_convoy_turned_to_other_harbours_keeps_what_it_was_told()
	{
		var convoy = new CConvoy { Id = 4, Owner = Eng, Start = _london, End = _newYork, IsOwn = true, IsByHand = true, KeepTransports = 9, KeepEscorts = 2 };

		CConvoy moved = CConvoyMaker.BetweenOthers(convoy, _liverpool, _newYork);

		Assert.Equal((_liverpool, true, true, 9, 2), (moved.Start, moved.IsOwn, moved.IsByHand, moved.KeepTransports, moved.KeepEscorts));
	}

	// --- the question before ---

	[Fact]
	public void The_day_it_is_turned_to_another_harbour_is_a_day_of_its_as_any_other()
	{
		_state.Defines.Set("economy", CConvoyDay.LendLeaseRegain, CFixedPoint.Parse("0.01"));
		LendLease().Path.Clear();
		_britain.SeaMarks[_channel] = ESeaMark.Never;

		// A hundredth of its own efficiency regained a day, on the day of its weekly look too.
		for (int day = 1; day <= 8; day++)
		{
			_state.SetClock(_state.TotalHours + CGameState.HoursPerDay);
			CConvoyDay.Sail(_state);
			Assert.Equal(640 + 10 * day, Assert.Single(_britain.Convoys).LendLeaseEfficiency);
		}
		Assert.Equal((_newYork, _liverpool), Ends);
	}

	[Fact]
	public void Only_what_finds_no_way_from_any_harbour_is_said_to_stop()
	{
		CTradeRoute route = Trade();
		CConvoy supply = CConvoyMaker.Create(_state, _britain, _london, _liverpool, forSupplies: true);
		_britain.Convoys.Remove(supply);
		CConvoy own = CConvoyMaker.CreateLendLease(_state, _britain, Usa, _newYork, _london);
		own.Transports = 1;

		(List<CConvoy> stopped, List<CConvoy> elsewhere) = CSeaMarkLook.Of(_state, _britain, new[] { _channel });
		Assert.Empty(stopped);
		Assert.Equal(new[] { route.Convoy!, own }, elsewhere);
		Assert.Empty(_britain.SeaMarks);
		Assert.Equal((_london, _newYork), Ends);

		(stopped, elsewhere) = CSeaMarkLook.Of(_state, _britain, new[] { _channel, _irish });
		Assert.Equal(new[] { route.Convoy!, own }, stopped);
		Assert.Empty(elsewhere);
	}

	[Theory]
	[InlineData(3)]
	[InlineData(8)]
	[InlineData(21)]
	public void What_is_said_before_is_what_the_mark_does(int seed)
	{
		(ConvoySeaWorld world, List<int> seas, List<int> ports) = WholeMap(20, 12, seed);
		for (int at = 1; at < 5; at++)
		{
			world.Join(ports[0], ports[at]);
		}
		world.Capital(ports[0]);
		int[] american = { world.Port(Usa, seas[5]), world.Port(Usa, seas[90]), world.Port(Usa, seas[200]) };
		world.Join(american[0], american[1]);
		world.Join(american[1], american[2]);
		world.Capital(american[0]);
		CGameState state = world.State(EChoice.ConvoySeaMarks, EChoice.OwnConvoys);
		CCountry britain = state.Country(Eng)!;
		for (int at = 5; at < 10; at++)
		{
			CConvoyMaker.Create(state, britain, ports[at % 5], ports[at], forSupplies: true);
			CConvoyMaker.Create(state, britain, ports[at], ports[at % 5], forSupplies: false);
		}
		CTradeRoutes.Make(state, new CTradeDeal(Eng, Usa, CTradeTerms.None.With(true, EGoods.Money, 1000).With(false, EGoods.Metal, 5000)), 0);
		britain.Convoys[1].IsOwn = true;
		foreach (CConvoy convoy in britain.Convoys)
		{
			convoy.Transports = 1;
		}
		var random = new Random(seed);
		int stops = 0;
		int moves = 0;
		for (int turn = 0; turn < 40; turn++)
		{
			int[] box = seas.Where(_ => random.Next(12) == 0).ToArray();
			CSupplyNetwork network = CSupplyNetworks.Refresh(state);
			Dictionary<int, (int, int)> before = britain.Convoys.ToDictionary(convoy => convoy.Id, convoy => (convoy.Start, convoy.End));
			HashSet<int> sailing = britain.Convoys.Where(convoy => COwnConvoys.CanSail(state, network, convoy)).Select(convoy => convoy.Id).ToHashSet();
			(List<CConvoy> stopped, List<CConvoy> elsewhere) = CSeaMarkLook.Of(state, britain, box);

			new CMarkSeasCommand(Eng, box, ESeaMark.Never).Execute(state);

			Assert.Equal(stopped.Select(convoy => convoy.Id), britain.Convoys.Where(convoy => sailing.Contains(convoy.Id) && convoy.Path.Count == 0).Select(convoy => convoy.Id));
			Assert.Equal(elsewhere.Select(convoy => convoy.Id), britain.Convoys.Where(convoy => sailing.Contains(convoy.Id) && convoy.Path.Count != 0
				&& before[convoy.Id] != (convoy.Start, convoy.End)).Select(convoy => convoy.Id));
			Assert.All(state.TradeRoutes, route => Assert.Contains(route.Convoy!, britain.Convoys));
			stops += stopped.Count;
			moves += elsewhere.Count;
			new CMarkSeasCommand(Eng, seas.Where(_ => random.Next(3) != 0), turn % 3 == 0 ? ESeaMark.Avoid : ESeaMark.None).Execute(state);
		}
		Assert.True(stops > 0 && moves > 0, $"{stops} stopped, {moves} sent elsewhere");
	}
}
