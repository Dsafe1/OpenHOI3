using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Multiplayer;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The commands for a country's own convoys, against <c>docs/mechanics/ownconvoys.md</c>, section 5: what each does, every
/// refusal by its reason, and that they come out the same from a recording and over the wire.
/// </summary>
public class OwnConvoyCommandTests : COwnConvoyWorld
{
	public OwnConvoyCommandTests()
	{
	}

	private OwnConvoyCommandTests(bool chosen)
		: base(4, chosen)
	{
	}

	private CConvoy Run(COwnConvoyCommand command)
	{
		Assert.Equal(EOwnConvoyRefusal.None, command.Refusal(_state));
		Assert.True(command.MayExecute(_state));
		command.Execute(_state);
		return _germany.Convoys.Last(convoy => convoy.IsOwn);
	}

	private EOwnConvoyRefusal Supplies(int from, int to, int transports = -1, int escorts = -1)
	{
		var command = new COwnConvoyCommand(Ger, from, to, supply: true, transports, escorts);
		Assert.Equal(command.Refusal(_state) == EOwnConvoyRefusal.None, command.MayExecute(_state));
		return command.Refusal(_state);
	}

	private EOwnConvoyRefusal Resources(int from, int to) => new COwnConvoyCommand(Ger, from, to, supply: false).Refusal(_state);

	// --- making one ---

	[Fact]
	public void One_drawn_where_there_is_none_starts_empty_and_is_filled_at_midnight()
	{
		_germany.Transports = 5;
		_germany.Escorts = 5;
		CConvoy own = Run(new COwnConvoyCommand(Ger, _kiel, _tsingtao, supply: true, transports: 3, escorts: 2));

		Assert.Equal((Ger, _kiel, _tsingtao, true), (own.Owner, own.Start, own.End, own.IsSupply));
		Assert.Equal((0, 0), (own.Transports, own.Escorts));
		Day();
		Assert.Equal((3, 2), (own.Transports, own.Escorts));
	}

	[Fact]
	public void An_automatic_one_between_the_same_two_harbours_becomes_it()
	{
		CConvoy automatic = Make(_kiel, _tsingtao, supplies: true);
		automatic.Transports = 2;
		int changes = _germany.ConvoyChanges;

		CConvoy own = Run(new COwnConvoyCommand(Ger, _kiel, _tsingtao, supply: true, transports: 4));

		Assert.Same(automatic, own);
		Assert.Single(_germany.Convoys);
		Assert.Equal((2, 4, CConvoy.AsNeeded), (own.Transports, own.KeepTransports, own.KeepEscorts));
		Assert.True(_germany.ConvoyChanges > changes);
	}

	[Fact]
	public void One_to_the_same_harbour_goes_and_its_ships_come_over()
	{
		CConvoy automatic = Make(_kiel, _tsingtao, supplies: true);
		automatic.Transports = 2;
		automatic.Escorts = 1;
		CConvoy other = Make(_kiel, _second, supplies: true);

		CConvoy own = Run(new COwnConvoyCommand(Ger, _hamburg, _tsingtao, supply: true));

		Assert.Equal(new[] { other, own }, _germany.Convoys);
		Assert.Equal((2, 1), (own.Transports, own.Escorts));
		Assert.Equal((0, 0), (_germany.Transports, _germany.Escorts));
	}

	[Fact]
	public void One_out_of_the_same_block_of_land_goes_for_resources_and_trade_is_left_alone()
	{
		CConvoy automatic = Make(_tsingtao, _kiel, supplies: false);
		automatic.Transports = 2;
		CConvoy trade = CConvoyMaker.CreateTrade(_state, _germany, _tsingtao, _kiel, new bool[CGoodsPool.Count]);

		CConvoy own = Run(new COwnConvoyCommand(Ger, _second, _hamburg, supply: false));

		Assert.Equal(new[] { trade, own }, _germany.Convoys);
		Assert.Equal(2, own.Transports);
	}

	[Fact]
	public void One_no_way_leads_to_is_made_and_the_automatic_one_stays_beside_it()
	{
		CConvoy automatic = Make(_kiel, _tsingtao, supplies: true);
		automatic.Transports = 2;
		_state.Province(_seas[1]).Edges = Array.Empty<CProvinceEdge>();

		CConvoy own = Run(new COwnConvoyCommand(Ger, _hamburg, _tsingtao, supply: true));

		Assert.Empty(own.Path);
		Assert.Equal(new[] { automatic, own }, _germany.Convoys);
		Assert.Equal((2, 0), (automatic.Transports, own.Transports));
	}

	// --- what is refused, each by its reason ---

	[Fact]
	public void Every_refusal_about_the_start_has_its_reason()
	{
		Assert.Equal(EOwnConvoyRefusal.None, Supplies(_kiel, _tsingtao));
		Assert.Equal(EOwnConvoyRefusal.StartNoHarbour, Supplies(_berlin, _tsingtao));
		Assert.Equal(EOwnConvoyRefusal.StartNoHarbour, Supplies(0, _tsingtao));
		Assert.Equal(EOwnConvoyRefusal.StartNoHarbour, Supplies(_seas[0], _tsingtao));
		Assert.Equal(EOwnConvoyRefusal.StartNotHome, Supplies(_second, _tsingtao));
		Assert.Equal(EOwnConvoyRefusal.StartAtHome, Resources(_kiel, _hamburg));

		_state.Province(_kiel).Controller = Pol;
		Assert.Equal(EOwnConvoyRefusal.StartNotOurs, Supplies(_kiel, _tsingtao));
		_state.Country(Pol)!.Overlord = Ger;
		Assert.Equal(EOwnConvoyRefusal.StartNotOurs, Supplies(_kiel, _tsingtao));
	}

	[Fact]
	public void Every_refusal_about_the_end_has_its_reason()
	{
		_state.Defines.Set("military", "SUPPLY_SAME_AREA_DIST_CUTOFF", CFixedPoint.FromInt(1));
		Assert.Equal(EOwnConvoyRefusal.EndNoHarbour, Supplies(_kiel, _inland));
		Assert.Equal(EOwnConvoyRefusal.EndIsStart, Supplies(_kiel, _kiel));
		Assert.Equal(EOwnConvoyRefusal.EndTooNearHome, Supplies(_kiel, _hamburg));
		Assert.Equal(EOwnConvoyRefusal.EndNotHome, Resources(_tsingtao, _second));
		Assert.Equal(EOwnConvoyRefusal.None, Resources(_tsingtao, _kiel));

		// More steps from its depot than the define says, a harbour at home may be fed along the coast.
		_state.Defines.Set("military", "SUPPLY_SAME_AREA_DIST_CUTOFF", CFixedPoint.Zero);
		Assert.Equal(EOwnConvoyRefusal.None, Supplies(_kiel, _hamburg));

		_state.Province(_tsingtao).Controller = Pol;
		Assert.Equal(EOwnConvoyRefusal.EndNotOurs, Supplies(_kiel, _tsingtao));
	}

	[Fact]
	public void A_second_to_one_harbour_or_out_of_one_block_is_refused_even_while_the_first_cannot_sail()
	{
		Run(new COwnConvoyCommand(Ger, _kiel, _tsingtao, supply: true));
		Run(new COwnConvoyCommand(Ger, _tsingtao, _kiel, supply: false));

		Assert.Equal(EOwnConvoyRefusal.HarbourHasOne, Supplies(_kiel, _tsingtao));
		Assert.Equal(EOwnConvoyRefusal.HarbourHasOne, Supplies(_hamburg, _tsingtao));
		Assert.Equal(EOwnConvoyRefusal.BlockHasOne, Resources(_second, _kiel));
		Assert.Equal(EOwnConvoyRefusal.BlockHasOne, COwnConvoyOrders.RefuseStart(_state, Ger, _second, supplies: false));
		Assert.Equal(EOwnConvoyRefusal.None, Supplies(_kiel, _second));

		_germany.Convoys.ForEach(convoy => convoy.Path.Clear());
		Assert.Equal(EOwnConvoyRefusal.HarbourHasOne, Supplies(_hamburg, _tsingtao));
		Assert.Equal(EOwnConvoyRefusal.BlockHasOne, Resources(_second, _kiel));
	}

	[Fact]
	public void Numbers_outside_their_bounds_are_refused()
	{
		Assert.Equal(EOwnConvoyRefusal.None, Supplies(_kiel, _tsingtao, 999, 999));
		Assert.Equal(EOwnConvoyRefusal.None, Supplies(_kiel, _tsingtao, 0, 0));
		Assert.Equal(EOwnConvoyRefusal.Number, Supplies(_kiel, _tsingtao, 1000, 0));
		Assert.Equal(EOwnConvoyRefusal.Number, Supplies(_kiel, _tsingtao, 0, 1000));
		Assert.Equal(EOwnConvoyRefusal.Number, Supplies(_kiel, _tsingtao, -2, 0));
		Assert.Equal(EOwnConvoyRefusal.Number, Supplies(_kiel, _tsingtao, 0, -2));

		CConvoy own = Own(_kiel, _tsingtao);
		Assert.Equal(EOwnConvoyRefusal.Number, new CKeepConvoyShipsCommand(Ger, own.Id, 1000, 0).Refusal(_state));
		Assert.Equal(EOwnConvoyRefusal.Number, new CKeepConvoyShipsCommand(Ger, own.Id, 0, -2).Refusal(_state));
	}

	[Fact]
	public void Arcade_has_no_own_supply_convoy_and_may_have_one_for_resources()
	{
		CConvoy supplies = Make(_kiel, _second, supplies: true);
		_state.GamePlay.GameMode = OpenHOI3.Sim.Settings.CGamePlaySettings.ArcadeMode;

		Assert.Equal(EOwnConvoyRefusal.Arcade, Supplies(_kiel, _tsingtao));
		Assert.Equal(EOwnConvoyRefusal.Arcade, new CSetConvoyOwnCommand(Ger, supplies.Id, own: true).Refusal(_state));
		Assert.Equal(EOwnConvoyRefusal.None, Resources(_tsingtao, _kiel));
	}

	[Fact]
	public void Without_the_choice_or_the_country_nothing_is_taken()
	{
		var world = new OwnConvoyCommandTests(chosen: false);
		CConvoy convoy = world.Own(world._kiel, world._tsingtao);

		Assert.Equal(EOwnConvoyRefusal.NotInThisGame, world.Supplies(world._kiel, world._second));
		Assert.Equal(EOwnConvoyRefusal.NotInThisGame, new CSetConvoyOwnCommand(Ger, convoy.Id, own: false).Refusal(world._state));
		Assert.Equal(EOwnConvoyRefusal.NotInThisGame, new CKeepConvoyShipsCommand(Ger, convoy.Id, 1, 1).Refusal(world._state));
		Assert.Equal(EOwnConvoyRefusal.NotInThisGame,
			new COwnConvoyCommand(new CCountryTag("XXX"), _kiel, _tsingtao, supply: true).Refusal(_state));
	}

	// --- the mark and the numbers ---

	[Fact]
	public void A_convoy_is_marked_and_given_back_with_its_numbers_gone()
	{
		CConvoy convoy = Make(_kiel, _tsingtao, supplies: true);
		new CSetConvoyOwnCommand(Ger, convoy.Id, own: true).Execute(_state);
		Assert.True(COwnConvoys.IsOwn(_state, convoy));

		new CKeepConvoyShipsCommand(Ger, convoy.Id, 7, 3).Execute(_state);
		Assert.Equal((7, 3), (convoy.KeepTransports, convoy.KeepEscorts));
		_germany.Transports = 7;
		_germany.Escorts = 3;
		Share();
		Assert.Equal((7, 3), (convoy.Transports, convoy.Escorts));

		Assert.True(new CSetConvoyOwnCommand(Ger, convoy.Id, own: false).MayExecute(_state));
		new CSetConvoyOwnCommand(Ger, convoy.Id, own: false).Execute(_state);
		Assert.False(convoy.IsOwn);
		Assert.Equal((CConvoy.AsNeeded, CConvoy.AsNeeded), (convoy.KeepTransports, convoy.KeepEscorts));
		Share();
		Assert.Equal((2, 0), (convoy.Transports, convoy.Escorts));
	}

	[Fact]
	public void Every_refusal_about_the_mark_and_the_numbers_has_its_reason()
	{
		EOwnConvoyRefusal Mark(CCountryTag country, int id, bool own = true) => new CSetConvoyOwnCommand(country, id, own).Refusal(_state);
		EOwnConvoyRefusal Keep(CCountryTag country, int id) => new CKeepConvoyShipsCommand(country, id, 1, 1).Refusal(_state);

		CConvoy trade = CConvoyMaker.CreateTrade(_state, _germany, _tsingtao, _kiel, new bool[CGoodsPool.Count]);
		CConvoy aid = CConvoyMaker.CreateLendLease(_state, _germany, Pol, _tsingtao, _kiel);
		Assert.Equal(EOwnConvoyRefusal.ServesAnother, Mark(Ger, trade.Id));
		Assert.Equal(EOwnConvoyRefusal.ServesAnother, Mark(Ger, aid.Id));
		Assert.Equal(EOwnConvoyRefusal.NoSuchConvoy, Mark(Ger, 999));
		Assert.Equal(EOwnConvoyRefusal.NoSuchConvoy, Keep(Ger, 999));

		CConvoy plain = Make(_kiel, _tsingtao, supplies: true);
		Assert.Equal(EOwnConvoyRefusal.NotOwn, Keep(Ger, plain.Id));
		// Somebody else's is as good as not there.
		Assert.Equal(EOwnConvoyRefusal.NoSuchConvoy, Mark(Pol, plain.Id));
		Assert.Equal(EOwnConvoyRefusal.NoSuchConvoy, Keep(Pol, plain.Id));

		CConvoy own = Own(_hamburg, _tsingtao);
		Assert.Equal(EOwnConvoyRefusal.None, Keep(Ger, own.Id));
		Assert.Equal(EOwnConvoyRefusal.HarbourHasOne, Mark(Ger, plain.Id));
		Assert.Equal(EOwnConvoyRefusal.None, Mark(Ger, plain.Id, own: false));
		// The one that has the mark is not in its own way.
		Assert.Equal(EOwnConvoyRefusal.None, Mark(Ger, own.Id));

		CConvoy resources = Make(_tsingtao, _kiel, supplies: false);
		Assert.Equal(EOwnConvoyRefusal.None, Mark(Ger, resources.Id));
		Own(_second, _kiel, supplies: false);
		Assert.Equal(EOwnConvoyRefusal.BlockHasOne, Mark(Ger, resources.Id));
	}

	[Fact]
	public void Cancelling_ends_an_own_convoy_and_gives_its_ships_back()
	{
		CConvoy own = Own(_kiel, _tsingtao, transports: 5, escorts: 2);
		own.Transports = 5;
		own.Escorts = 2;

		var cancel = new CCancelConvoyCommand(Ger, own.Id);
		Assert.True(cancel.MayExecute(_state));
		cancel.Execute(_state);

		Assert.Empty(_germany.Convoys);
		Assert.Equal((5, 2), (_germany.Transports, _germany.Escorts));
	}

	[Fact]
	public void A_convoy_is_cancelled_only_for_the_country_that_has_it()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		var pol = new CCountryTag("POL");

		var anothers = new CCancelConvoyCommand(pol, own.Id);
		Assert.False(anothers.MayExecute(_state));
		anothers.Execute(_state);
		Assert.Single(_germany.Convoys);

		// The host lets through its own country's, and not one that says it is for the convoy's owner.
		var cancel = new CCancelConvoyCommand(Ger, own.Id);
		Assert.True(COrderCheck.MayGive(cancel, Ger));
		Assert.False(COrderCheck.MayGive(cancel, pol));
	}

	[Fact]
	public void A_cancelling_recorded_without_its_country_still_plays_and_no_client_may_send_one()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		string named = CWire.Write(new CCancelConvoyCommand(Ger, own.Id));
		string unnamed = System.Text.RegularExpressions.Regex.Replace(named, "\"_country\":(\"[^\"]*\"|\\{[^}]*\\}),?", "");
		Assert.DoesNotContain("_country", unnamed);

		CCommand old = CWire.Read(unnamed, _state);
		Assert.False(COrderCheck.MayGive(old, Ger));
		Assert.True(old.MayExecute(_state));
		old.Execute(_state);
		Assert.Empty(_germany.Convoys);
	}

	// --- recorded, and on another machine ---

	private CCommand[] Orders(int plain) => new CCommand[]
	{
		new COwnConvoyCommand(Ger, _hamburg, _tsingtao, supply: true, transports: 4, escorts: 2),
		new COwnConvoyCommand(Ger, _second, _kiel, supply: false),
		new CSetConvoyOwnCommand(Ger, plain, own: true),
		new CKeepConvoyShipsCommand(Ger, plain, 1, 1),
		// Refused on every machine alike: the harbour has one.
		new COwnConvoyCommand(Ger, _kiel, _tsingtao, supply: true),
	};

	private int Prepare()
	{
		_state.Played.Add(Ger);
		_germany.Transports = 9;
		_germany.Escorts = 9;
		Yield(_inland, 3);
		Make(_kiel, _tsingtao, supplies: true).Transports = 2;
		return Make(_kiel, _second, supplies: true).Id;
	}

	private string Told() => string.Join("; ", _germany.Convoys.Select(convoy =>
		$"{convoy.Id} {convoy} {convoy.Escorts} own {convoy.IsOwn} {convoy.KeepTransports} {convoy.KeepEscorts} by {string.Join(" ", convoy.Path)}"))
		+ $" | {_germany.Transports} {_germany.Escorts} {_state.LastConvoyId}";

	private static void Same(OwnConvoyCommandTests one, OwnConvoyCommandTests other)
	{
		Assert.Equal(3, one._germany.Convoys.Count(convoy => convoy.IsOwn));
		Assert.Equal(one.Told(), other.Told());
		for (int day = 0; day < 10; day++)
		{
			one.Day();
			other.Day();
			Assert.Equal(one.Told(), other.Told());
		}
	}

	[Fact]
	public void Recorded_to_a_file_and_played_back_they_do_the_same()
	{
		var played = new OwnConvoyCommandTests();
		var playedBack = new OwnConvoyCommandTests();
		int plain = played.Prepare();
		playedBack.Prepare();
		string path = Path.Combine(Path.GetTempPath(), $"openhoi3-ownconvoys-{Guid.NewGuid():N}.gz");
		try
		{
			using (CReplayFile file = CReplayFile.Create(path, new CReplayHeader(new[] { Ger }, played._state.Seed)))
			{
				var simulation = new CSimulation(played._state);
				played._state.Replay = CReplay.Recording(file.Write);
				foreach (CCommand order in played.Orders(plain))
				{
					Assert.True(simulation.Post(order));
				}
				simulation.Advance(0);
			}
			using (CReplayFile file = CReplayFile.Open(path, playedBack._state))
			{
				var simulation = new CSimulation(playedBack._state);
				playedBack._state.Replay = CReplay.Replaying(file);
				Assert.True(simulation.Follow());
			}
		}
		finally
		{
			File.Delete(path);
		}
		played._state.Replay = null;
		playedBack._state.Replay = null;
		Same(played, playedBack);
	}

	[Fact]
	public void Sent_by_a_client_they_run_on_the_host_and_on_the_client_alike()
	{
		var onHost = new OwnConvoyCommandTests();
		var onClient = new OwnConvoyCommandTests();
		int plain = onHost.Prepare();
		onClient.Prepare();
		var hostRun = new CSimulation(onHost._state);
		var clientRun = new CSimulation(onClient._state);
		var host = new CHostSession(hostRun);
		var toClient = new Queue<string>();
		var toHost = new Queue<string>();
		var client = new CClientSession(clientRun, toHost.Enqueue);
		CHostPeer peer = host.Add("A", toClient.Enqueue);
		peer.Country = Ger;

		foreach (CCommand order in onClient.Orders(plain))
		{
			Assert.True(clientRun.Post(order));
		}
		Assert.DoesNotContain(onClient._germany.Convoys, convoy => convoy.IsOwn);
		while (toHost.Count > 0)
		{
			host.Receive(peer, toHost.Dequeue());
		}
		hostRun.Advance(0);
		while (toClient.Count > 0)
		{
			client.Receive(toClient.Dequeue());
		}
		client.Step(mostHours: 100);

		Assert.Equal(0, host.OrdersDropped);
		onHost._state.Replay = null;
		onClient._state.Replay = null;
		Same(onHost, onClient);
	}

	[Fact]
	public void The_host_drops_each_of_them_for_somebody_elses_country()
	{
		foreach (CCommand order in Orders(1))
		{
			Assert.True(COrderCheck.MayGive(order, Ger));
			Assert.False(COrderCheck.MayGive(order, Pol));
			Assert.False(COrderCheck.MayGive(order, null));
		}
	}
}
