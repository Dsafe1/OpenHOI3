using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Multiplayer;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Wars;
using static OpenHOI3.Tests.Sim.ConvoySeaWorld;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// When a country's convoys look for their ways again, and the command that marks seas, against
/// <c>docs/mechanics/ownconvoys.md</c>, sections 3 to 5. London on the Channel and Liverpool on the Irish Sea are the home
/// block, the larger London the nearer; New York lies across two seas, which a longer way north goes round.
/// </summary>
public class ConvoyLookAgainTests
{
	private readonly int _channel, _irish, _ocean, _middle, _north, _west, _london, _liverpool, _newYork, _brest;
	private readonly CGameState _state;
	private readonly CCountry _britain;
	private readonly CConvoy _supply, _resource;

	public ConvoyLookAgainTests()
		: this(EChoice.ConvoySeaMarks, EChoice.OwnConvoys)
	{
	}

	private ConvoyLookAgainTests(params EChoice[] choices)
	{
		var world = new ConvoySeaWorld();
		_channel = world.Sea(450);
		_irish = world.Sea(470, 30);
		_ocean = world.Sea(300);
		_middle = world.Sea(200);
		_north = world.Sea(300, 20);
		_west = world.Sea(100);
		world.Join(_channel, _ocean);
		world.Join(_irish, _ocean, 50);
		world.Join(_ocean, _middle, 40);
		world.Join(_middle, _west);
		world.Join(_channel, _north, 40);
		world.Join(_irish, _north, 50);
		world.Join(_north, _west, 30);
		_london = world.Port(Eng, _channel, 10);
		_liverpool = world.Port(Eng, _irish, 5);
		world.Join(_london, _liverpool);
		world.Capital(_london);
		_newYork = world.Port(Eng, _west, 10);
		_brest = world.Port(Ger, _ocean, 5);
		_state = world.State(choices);
		_britain = _state.Country(Eng)!;
		_supply = CConvoyMaker.Create(_state, _britain, _london, _newYork, forSupplies: true);
		_resource = CConvoyMaker.Create(_state, _britain, _newYork, _london, forSupplies: false);
		foreach (CConvoy convoy in _britain.Convoys)
		{
			(convoy.Transports, convoy.Escorts) = (7, 2);
		}
	}

	private void Mark(ESeaMark mark, params int[] seas) => new CMarkSeasCommand(Eng, seas, mark).Execute(_state);

	private int[] Way(CConvoy convoy) => _britain.Convoys.Single(one => one.Id == convoy.Id).Path.ToArray();

	private void Day()
	{
		_state.SetClock(_state.TotalHours + CGameState.HoursPerDay);
		CConvoyDay.Sail(_state, CSupplyNetworks.Refresh(_state), _britain);
	}

	private void Declare()
	{
		var war = new CWar("war");
		_state.Wars.Add(war);
		CWarSides.Join(_state, war, Ger, attacking: true);
		CWarSides.Join(_state, war, Eng, attacking: false);
	}

	// --- a mark ---

	[Fact]
	public void A_mark_turns_every_way_at_once()
	{
		Assert.Equal(new[] { _london, _channel, _ocean, _middle, _west, _newYork }, Way(_supply));
		int changes = _britain.ConvoyChanges;

		Mark(ESeaMark.Avoid, _ocean);

		Assert.Equal(new[] { _london, _channel, _north, _west, _newYork }, Way(_supply));
		Assert.Equal(new[] { _newYork, _west, _north, _channel, _london }, Way(_resource));
		Assert.Equal(changes + 1, _britain.ConvoyChanges);

		// The same again changes nothing, and so nothing is looked for.
		Mark(ESeaMark.Avoid, _ocean);
		Assert.Equal(changes + 1, _britain.ConvoyChanges);

		Mark(ESeaMark.None, _ocean);
		Assert.Equal(new[] { _london, _channel, _ocean, _middle, _west, _newYork }, Way(_supply));
	}

	[Theory]
	[InlineData(ESeaMark.Avoid)]
	[InlineData(ESeaMark.Never)]
	public void An_automatic_convoy_is_turned_to_another_home_harbour_and_back(ESeaMark mark)
	{
		_supply.LastAttackHour = 5;

		Mark(mark, _channel);

		CConvoy supply = _britain.Convoys[0], resource = _britain.Convoys[1];
		Assert.Equal((_supply.Id, _liverpool, _newYork, 7, 2, _supply.StartHour, 5L),
			(supply.Id, supply.Start, supply.End, supply.Transports, supply.Escorts, supply.StartHour, supply.LastAttackHour));
		Assert.True(supply.IsSupply);
		Assert.Equal((_resource.Id, _newYork, _liverpool, 7), (resource.Id, resource.Start, resource.End, resource.Transports));
		Assert.Equal(_resource.Carries, resource.Carries);
		Assert.Equal(new[] { _liverpool, _irish, _ocean, _middle, _west, _newYork }, supply.Path);

		Mark(ESeaMark.None, _channel);

		Assert.Equal((_london, _london), (_britain.Convoys[0].Start, _britain.Convoys[1].End));
	}

	[Fact]
	public void An_own_convoy_and_one_made_by_hand_keep_their_harbours()
	{
		_supply.IsOwn = true;
		_britain.AutoResourceConvoys = false;

		Mark(ESeaMark.Avoid, _channel);

		Assert.Equal(new[] { _london, _channel, _ocean, _middle, _west, _newYork }, Way(_supply));
		Assert.Equal(_london, _britain.Convoys[1].End);
	}

	[Fact]
	public void What_a_country_buys_sails_by_its_marks_and_what_it_sells_by_the_buyers()
	{
		CConvoy bought = CConvoyMaker.CreateTrade(_state, _britain, _london, _newYork, new bool[CGoodsPool.Count]);
		CConvoy sold = CConvoyMaker.CreateTrade(_state, _state.Country(Ger)!, _london, _newYork, new bool[CGoodsPool.Count]);

		Mark(ESeaMark.Never, _ocean);
		CConvoyMaker.FindPath(_state, sold);

		Assert.Contains(_north, Way(bought));
		Assert.Contains(_ocean, sold.Path);
	}

	[Fact]
	public void The_upkeep_makes_its_convoys_from_the_harbour_the_marks_leave()
	{
		_britain.Convoys.Clear();
		Mark(ESeaMark.Never, _channel);
		CSupplyNetwork network = CSupplyNetworks.Refresh(_state);
		_state.Province(_newYork).Pool[EGoods.Metal] = CFixedPoint.One;

		CSupplyConvoys.Maintain(_state, network, _britain);
		CResourceConvoys.Maintain(_state, network, _britain);

		Assert.Equal(new[] { (_liverpool, _newYork), (_newYork, _liverpool) }, _britain.Convoys.Select(convoy => (convoy.Start, convoy.End)));
		Assert.All(_britain.Convoys, convoy => Assert.DoesNotContain(_channel, convoy.Path));
	}

	[Fact]
	public void A_way_through_a_sea_never_to_be_used_is_broken_and_through_one_avoided_is_not()
	{
		_britain.SeaMarks[_ocean] = ESeaMark.Avoid;
		Assert.False(CConvoyRules.IsPathBroken(_state, _supply));

		_britain.SeaMarks[_ocean] = ESeaMark.Never;
		Assert.True(CConvoyRules.IsPathBroken(_state, _supply));

		_state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>()));
		Assert.False(CConvoyRules.IsPathBroken(_state, _supply));
	}

	// --- a war ---

	[Fact]
	public void As_a_war_begins_and_as_it_ends_every_way_is_looked_for_once_at_the_next_sailing()
	{
		_state.SetClock(_state.TotalHours + 5);
		Declare();
		Assert.Equal(_state.TotalHours, _britain.LastWarChangeHour);
		Assert.Contains(_ocean, Way(_supply));                            // not at once
		int changes = _britain.ConvoyChanges;

		_state.SetClock(_state.TotalHours - 5);
		Day();
		// Brest is the enemy's now, and the ocean off it eight times as dear.
		Assert.Contains(_north, Way(_supply));
		Assert.Equal(_london, _britain.Convoys[0].Start);                  // with no mark no harbour is moved
		Assert.Equal(changes + 1, _britain.ConvoyChanges);

		Day();
		Day();
		Assert.Equal(changes + 1, _britain.ConvoyChanges);

		CWarSides.Leave(_state, _state.Wars[0], Ger);
		Day();
		Assert.Contains(_ocean, Way(_supply));
		Assert.Equal(changes + 2, _britain.ConvoyChanges);
	}

	[Fact]
	public void A_war_begun_in_the_hour_of_the_sailing_is_met_by_the_next_days()
	{
		Declare();
		CConvoyDay.Sail(_state, CSupplyNetworks.Refresh(_state), _britain);
		Assert.Contains(_ocean, Way(_supply));

		Day();

		Assert.Contains(_north, Way(_supply));
	}

	[Fact]
	public void Without_the_choice_a_war_turns_no_way_and_leaves_no_mark()
	{
		var faithful = new ConvoyLookAgainTests(EChoice.OwnConvoys);
		faithful.Declare();
		faithful.Day();

		Assert.Contains(faithful._ocean, faithful.Way(faithful._supply));
		Assert.Equal(CCountry.NoWarChange, faithful._britain.LastWarChangeHour);
	}

	[Fact]
	public void Entering_a_game_ends_no_war_for_this()
	{
		Declare();
		_state.Country(Ger)!.LastWarChangeHour = _britain.LastWarChangeHour = CCountry.NoWarChange;

		CWarSides.Leave(_state, _state.Wars[0], Ger, diplomacyChanged: false, entering: true);

		Assert.Equal(CCountry.NoWarChange, _britain.LastWarChangeHour);
	}

	// --- no way at all ---

	[Theory]
	[InlineData(false, true)]
	[InlineData(true, true)]
	[InlineData(false, false)]
	public void One_with_no_way_is_looked_at_on_one_day_in_seven(bool own, bool chosen)
	{
		ConvoyLookAgainTests world = chosen ? this : new ConvoyLookAgainTests(EChoice.OwnConvoys);
		world._supply.IsOwn = own;
		world._supply.Path.Clear();
		var found = new List<int>();
		for (int day = 0; day < 14; day++)
		{
			world.Day();
			if (world.Way(world._supply).Length != 0)
			{
				found.Add(day % 7);
				world._supply.Path.Clear();
			}
		}

		// Never, as the original has it, for an automatic one without the choice.
		Assert.Equal(chosen || own ? 2 : 0, found.Count);
		Assert.Single(found.Distinct().Append(found.FirstOrDefault()).Distinct());
	}

	// --- the command ---

	[Fact]
	public void The_command_is_refused_where_it_makes_no_sense_and_passes_over_what_is_no_sea()
	{
		Assert.False(new CMarkSeasCommand(Eng, System.Array.Empty<int>(), ESeaMark.Avoid).MayExecute(_state));
		Assert.False(new CMarkSeasCommand(Eng, new[] { _london, 0, -4, 9999 }, ESeaMark.Avoid).MayExecute(_state));
		Assert.False(new CMarkSeasCommand(new CCountryTag("XXX"), new[] { _ocean }, ESeaMark.Avoid).MayExecute(_state));
		Assert.False(new CMarkSeasCommand(Eng, new[] { _ocean }, (ESeaMark)7).MayExecute(_state));

		var box = new CMarkSeasCommand(Eng, new[] { _london, _ocean, 9999, _north, _ocean }, ESeaMark.Never);
		Assert.True(box.MayExecute(_state));
		box.Execute(_state);
		Assert.Equal(new[] { _ocean, _north }, _britain.SeaMarks.Keys);
		Assert.Empty(Way(_supply));                                       // and where no way is left the convoy stands
		Assert.Equal(2, _britain.Convoys.Count);

		var without = new ConvoyLookAgainTests(EChoice.OwnConvoys);
		var refused = new CMarkSeasCommand(Eng, new[] { without._ocean }, ESeaMark.Avoid);
		Assert.False(refused.MayExecute(without._state));
		refused.Execute(without._state);
		Assert.Empty(without._britain.SeaMarks);
	}

	[Fact]
	public void The_command_is_its_countrys_to_give_and_travels_as_it_is()
	{
		var order = new CMarkSeasCommand(Eng, new[] { _ocean, _channel }, ESeaMark.Avoid);
		Assert.True(COrderCheck.MayGive(order, Eng));
		Assert.False(COrderCheck.MayGive(order, Ger));

		// Written for the wire, and so for a recording, and read back, it does what it did.
		CCommand sent = CWire.Read(CWire.Write(order), _state);
		Assert.IsType<CMarkSeasCommand>(sent);
		sent.Execute(_state);

		Assert.Equal(new[] { _channel, _ocean }, _britain.SeaMarks.Keys);
		Assert.All(_britain.SeaMarks.Values, mark => Assert.Equal(ESeaMark.Avoid, mark));
	}
}
