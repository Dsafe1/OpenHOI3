using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Tests.Sim.ConvoySeaWorld;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The AI's care for its convoys, the small cases with one right answer, against <c>docs/mechanics/ownconvoys.md</c>,
/// section 9. London sends supplies to Malta and fetches what it yields: by a strait of three seas with Germany's harbour
/// on the middle one, or round it by a way of as many seas as a test wants.
/// </summary>
public class ConvoyAiTests
{
	private static readonly EChoice[] All = { EChoice.OwnConvoys, EChoice.ConvoySeaMarks, EChoice.ConvoyAi };

	private readonly CGameState _state;
	private readonly CCountry _britain;
	private readonly int _london, _malta, _brest;
	private readonly int[] _strait, _round;
	private readonly CConvoy _supply, _resource;

	public ConvoyAiTests()
		: this(round: 4)
	{
	}

	private ConvoyAiTests(int round, bool atWar = true, int level = 5, EChoice[]? choices = null, int maltaLevel = 10)
	{
		var world = new ConvoySeaWorld();
		int near = world.Sea(100);
		_strait = new[] { world.Sea(200), world.Sea(300), world.Sea(400) };
		int far = world.Sea(500);
		world.Join(near, _strait[0]);
		world.Join(_strait[0], _strait[1]);
		world.Join(_strait[1], _strait[2]);
		world.Join(_strait[2], far);
		_round = Enumerable.Range(0, round).Select(at => world.Sea(100 + 400 * (at + 1) / (round + 1), 200)).ToArray();
		world.Join(near, _round[0], 200);
		for (int at = 0; at + 1 < round; at++)
		{
			world.Join(_round[at], _round[at + 1], 200);
		}
		world.Join(_round[^1], far, 200);
		_london = world.Port(Eng, near, 10);
		world.Capital(_london);
		_malta = world.Port(Eng, far, maltaLevel);
		_brest = world.Port(Ger, _strait[1], level);
		if (atWar)
		{
			world.War(Ger, Eng);
		}
		_state = world.State(choices ?? All);
		_britain = _state.Country(Eng)!;
		_supply = CConvoyMaker.Create(_state, _britain, _london, _malta, forSupplies: true);
		_resource = CConvoyMaker.Create(_state, _britain, _malta, _london, forSupplies: false);
		// The ways they had before the war, through the strait.
		foreach (CConvoy convoy in _britain.Convoys)
		{
			convoy.Path.Clear();
			convoy.Path.AddRange(new[] { _london, near }.Concat(_strait).Concat(new[] { far, _malta }));
			convoy.Transports = 4;
		}
		_resource.Path.Reverse();
		_britain.Transports = 20;
		_state.Province(_malta).SupplyDrawn[EGoods.Supplies] = CFixedPoint.FromInt(20);
		// Two convoys are a small country's: a ship spared is worth a ship sent here, and a harbour less than the engine has it.
		_state.Defines.Set(CConvoyRules.MilitarySection, CConvoyAiSeas.RiskDefine, CFixedPoint.One);
		_state.Defines.Set(CConvoyRules.MilitarySection, CConvoyAiSeas.AvoidDefine, CFixedPoint.FromInt(75));
	}

	private List<CCommand> Look() => CConvoyAi.Look(_state, CSupplyNetworks.Refresh(_state), _britain);

	private void Do(List<CCommand> commands)
	{
		foreach (CCommand command in commands)
		{
			Assert.True(command.MayExecute(_state), command.ToString());
			command.Execute(_state);
		}
	}

	private static string[] Told(IEnumerable<CCommand> commands) =>
		commands.Select(OpenHOI3.Sim.Multiplayer.CWire.Write).ToArray();

	// --- seas ---

	[Fact]
	public void A_strait_under_an_enemys_harbour_is_avoided_where_a_way_lies_open_beside_it()
	{
		Do(Look());

		Assert.Equal(ESeaMark.Avoid, CSeaMarks.At(_state, Eng, _strait[1]));
		Assert.DoesNotContain(_strait[1], _supply.Path);
		Assert.Contains(_round[0], _supply.Path);
		Assert.Contains(_round[0], _resource.Path);

		// And there it stays: a look right after, and one a week for two months, change nothing more.
		for (int week = 0; week < 8; week++)
		{
			Assert.Empty(Look());
			_state.SetClock(_state.TotalHours + 7 * CGameState.HoursPerDay);
		}
	}

	[Fact]
	public void It_is_not_where_the_way_round_takes_more_ships_than_it_spares()
	{
		var world = new ConvoyAiTests(round: 30);

		Assert.DoesNotContain(world.Look(), command => command is CMarkSeasCommand);

		// A strait that has cost it ships is worth the longer way: the same country, the same seas.
		world._britain.ConvoyDanger[world._strait[1]] = 5000;
		world.Do(world.Look());
		Assert.Equal(ESeaMark.Avoid, CSeaMarks.At(world._state, Eng, world._strait[1]));
	}

	[Fact]
	public void Nor_where_the_ships_for_it_are_not_there()
	{
		var world = new ConvoyAiTests(round: 12);
		world._britain.ConvoyDanger[world._strait[1]] = 1500;
		world._britain.Transports = 0;
		Assert.DoesNotContain(world.Look(), command => command is CMarkSeasCommand);

		world._britain.Transports = 20;
		Assert.Contains(world.Look(), command => command is CMarkSeasCommand);
	}

	[Fact]
	public void The_mark_comes_off_as_the_danger_fades_and_not_at_once()
	{
		_state.Province(_brest).Controller = Eng;                        // the harbour taken, the losses remembered
		_state.Province(_brest).Owner = Eng;
		_britain.ConvoyDanger[_strait[1]] = 400;
		Do(Look());
		Assert.Equal(ESeaMark.Avoid, CSeaMarks.At(_state, Eng, _strait[1]));

		// It takes two months and more of fading, looked at every week, with no ship lost there.
		int days = 0;
		while (_britain.SeaMarks.Count > 0)
		{
			Assert.True(days < 200);
			for (int day = 0; day < 7; day++, days++)
			{
				CConvoyDanger.RunDaily(_state);
			}
			Do(Look());
		}
		Assert.InRange(days, 60, 100);
		Assert.Contains(_strait[1], _supply.Path);

		// And as much danger as it stayed by does not bring it back.
		_britain.ConvoyDanger[_strait[1]] = 60;
		Assert.Empty(Look());
	}

	[Fact]
	public void Convoys_leave_a_home_harbour_for_one_with_a_better_way()
	{
		// London on a dangerous water and Liverpool on a free one, both to Malta the same way after.
		var world = new ConvoySeaWorld();
		int thames = world.Sea(100);
		int irish = world.Sea(120, 200);
		int ocean = world.Sea(200);
		int far = world.Sea(300);
		world.Join(thames, ocean);
		world.Join(irish, ocean, 30);
		world.Join(ocean, far);
		int london = world.Port(Eng, thames, 10);
		int liverpool = world.Port(Eng, irish, 5);
		world.Join(london, liverpool);
		world.Capital(london);
		int malta = world.Port(Eng, far, 10);
		world.Port(Ger, far, 1);
		world.War(Ger, Eng);
		CGameState state = world.State(All);
		CCountry britain = state.Country(Eng)!;
		CConvoy supply = CConvoyMaker.Create(state, britain, london, malta, forSupplies: true);
		supply.Transports = 2;
		britain.ConvoyDanger[thames] = 900;

		foreach (CCommand command in CConvoyAi.Look(state, CSupplyNetworks.Refresh(state), britain))
		{
			command.Execute(state);
		}

		Assert.Equal(new[] { thames }, britain.SeaMarks.Keys);
		Assert.Equal((liverpool, supply.Id), (britain.Convoys[0].Start, britain.Convoys[0].Id));
		Assert.Equal(new[] { liverpool, irish, ocean, far, malta }, britain.Convoys[0].Path);
	}

	[Fact]
	public void At_peace_all_its_marks_come_off()
	{
		var world = new ConvoyAiTests(round: 4, atWar: false);
		world._britain.SeaMarks[world._round[0]] = ESeaMark.Avoid;
		world._britain.SeaMarks[world._round[1]] = ESeaMark.Never;

		world.Do(world.Look());

		Assert.Empty(world._britain.SeaMarks);
		Assert.Empty(world.Look());
	}

	[Theory]
	[InlineData(true, 100, false)]          // a supply convoy goes through: never given up
	[InlineData(false, 100, true)]
	[InlineData(false, 10, false)]          // not enough of what it brings
	public void A_sea_is_given_up_only_for_resources_the_country_has_enough_of(bool supplies, int days, bool given)
	{
		// No way round: the strait alone leads there.
		foreach (int sea in _round)
		{
			_state.Province(sea).Edges = Array.Empty<CProvinceEdge>();
		}
		if (!supplies)
		{
			_britain.Convoys.Remove(_supply);
		}
		_britain.ConvoyDanger[_strait[1]] = 1200;
		_britain.Usage[EGoods.Metal] = CFixedPoint.FromInt(3);
		_state.Stockpile(_britain)![EGoods.Metal] = CFixedPoint.FromInt(3 * days);

		Do(Look().Where(command => command is CMarkSeasCommand).ToList());

		Assert.Equal(given, CSeaMarks.At(_state, Eng, _strait[1]) == ESeaMark.Never);
		Assert.Equal(given, _resource.Path.Count == 0);
	}

	/// <summary>The strait the only way, resources alone by it, and metal for so many days.</summary>
	private void OnlyTheStrait(int days)
	{
		foreach (int sea in _round)
		{
			_state.Province(sea).Edges = Array.Empty<CProvinceEdge>();
		}
		_britain.Convoys.Remove(_supply);
		_britain.Usage[EGoods.Metal] = CFixedPoint.FromInt(3);
		_state.Stockpile(_britain)![EGoods.Metal] = CFixedPoint.FromInt(3 * days);
	}

	[Fact]
	public void A_sea_given_up_stays_so_until_the_danger_is_half_gone_or_the_goods_run_low()
	{
		OnlyTheStrait(days: 100);
		// Two in a row: with either one alone opened the convoy would stand for the other.
		_britain.ConvoyDanger[_strait[1]] = 1200;
		_britain.ConvoyDanger[_strait[2]] = 1100;
		Do(Look());
		Assert.Equal(new[] { ESeaMark.Never, ESeaMark.Never }, new[] { CSeaMarks.At(_state, Eng, _strait[1]), CSeaMarks.At(_state, Eng, _strait[2]) });
		Assert.Empty(_resource.Path);

		// Looked at every week, the danger fading: not touched before it is down to half.
		int days = 0;
		while (CSeaMarks.At(_state, Eng, _strait[1]) == ESeaMark.Never)
		{
			Assert.True(days < 60);
			for (int day = 0; day < 7; day++, days++)
			{
				CConvoyDanger.RunDaily(_state);
			}
			List<CCommand> commands = Look();
			Assert.True(commands.Count == 0 || _britain.ConvoyDanger[_strait[2]] < 500, $"{string.Join("; ", commands)} after {days} days");
			Do(commands);
		}
		Assert.NotEmpty(_resource.Path);

		var hungry = new ConvoyAiTests();
		hungry.OnlyTheStrait(days: 100);
		hungry._britain.ConvoyDanger[hungry._strait[1]] = 1200;
		hungry.Do(hungry.Look());
		hungry._state.Stockpile(hungry._britain)![EGoods.Metal] = CFixedPoint.FromInt(3 * 50);
		Assert.Empty(hungry.Look());
		hungry._state.Stockpile(hungry._britain)![EGoods.Metal] = CFixedPoint.FromInt(3 * 40);
		hungry.Do(hungry.Look());
		Assert.NotEqual(ESeaMark.Never, CSeaMarks.At(hungry._state, Eng, hungry._strait[1]));
		Assert.NotEmpty(hungry._resource.Path);
	}

	// --- what a player made ---

	[Fact]
	public void What_a_player_marked_and_made_is_left_as_it_is_and_still_there_when_he_comes_back()
	{
		new CMarkSeasCommand(Eng, new[] { _round[0] }, ESeaMark.Never).Execute(_state);
		new CMarkSeasCommand(Eng, new[] { _round[1] }, ESeaMark.Avoid).Execute(_state);
		new CSetConvoyOwnCommand(Eng, _supply.Id, true).Execute(_state);
		new CKeepConvoyShipsCommand(Eng, _supply.Id, 9, 4).Execute(_state);
		_state.Played.Add(Eng);
		CConvoyAi.RunDaily(_state);
		Assert.Empty(_state.Outbox);

		// He drops out. War and peace, the AI at it every week: what it marks itself comes and goes, his stays.
		_state.Played.Clear();
		_britain.ConvoyDanger[_strait[0]] = 900;
		for (int week = 0; week < 30; week++)
		{
			_state.SetClock(_state.TotalHours + 7 * CGameState.HoursPerDay);
			Do(Look());
			for (int day = 0; day < 7; day++)
			{
				CConvoyDanger.RunDaily(_state);
			}
			if (week == 20)
			{
				OpenHOI3.Sim.Wars.CWarSides.Leave(_state, _state.Wars[0], Ger);
			}
		}

		Assert.Equal(new[] { KeyValuePair.Create(_round[0], ESeaMark.Never), KeyValuePair.Create(_round[1], ESeaMark.Avoid) }, _britain.SeaMarks);
		CConvoy his = _britain.Convoys.Single(convoy => convoy.Id == _supply.Id);
		Assert.Equal((true, true, 9, 4), (his.IsOwn, his.IsByHand, his.KeepTransports, his.KeepEscorts));
	}

	[Fact]
	public void It_marks_round_what_a_player_closed_and_sends_no_lane_through()
	{
		// He closed the way round; the strait, dangerous as it is, is all that is left, and so the AI marks nothing.
		new CMarkSeasCommand(Eng, new[] { _round[1] }, ESeaMark.Never).Execute(_state);
		_britain.ConvoyDanger[_strait[1]] = 5000;

		Assert.DoesNotContain(Look(), command => command is CMarkSeasCommand);

		// Only avoided, it is where a convoy goes when there is no other way; the strait is open and he would rather have that.
		new CMarkSeasCommand(Eng, new[] { _round[1] }, ESeaMark.Avoid).Execute(_state);
		Assert.DoesNotContain(Look(), command => command is CMarkSeasCommand);

		new CMarkSeasCommand(Eng, new[] { _round[1] }, ESeaMark.None).Execute(_state);
		Do(Look());
		Assert.Equal(ESeaMark.Avoid, CSeaMarks.At(_state, Eng, _strait[1]));
	}

	[Fact]
	public void The_AIs_order_passes_over_a_players_marks_and_a_player_may_change_the_AIs()
	{
		new CMarkSeasCommand(Eng, new[] { _round[0] }, ESeaMark.Avoid).Execute(_state);
		new CMarkSeasCommand(Eng, new[] { _round[0], _round[1], _round[2] }, ESeaMark.Never, byAi: true).Execute(_state);
		Assert.Equal(new[] { ESeaMark.Avoid, ESeaMark.Never, ESeaMark.Never }, new[] { _round[0], _round[1], _round[2] }.Select(sea => CSeaMarks.At(_state, Eng, sea)));
		Assert.Equal(new[] { _round[0] }, _britain.SeaMarksByHand);

		// Painted over with the same it is his; taken off it is nobody's.
		new CMarkSeasCommand(Eng, new[] { _round[1] }, ESeaMark.Never).Execute(_state);
		new CMarkSeasCommand(Eng, new[] { _round[2], _round[0] }, ESeaMark.None).Execute(_state);
		Assert.Equal(new[] { _round[1] }, _britain.SeaMarks.Keys);
		Assert.Equal(new[] { _round[1] }, _britain.SeaMarksByHand);
		new CMarkSeasCommand(Eng, new[] { _round[1] }, ESeaMark.None, byAi: true).Execute(_state);
		Assert.Equal(new[] { _round[1] }, _britain.SeaMarks.Keys);

		// Who gave it travels with the order.
		var sent = (CMarkSeasCommand)OpenHOI3.Sim.Multiplayer.CWire.Read(OpenHOI3.Sim.Multiplayer.CWire.Write(new CMarkSeasCommand(Eng, new[] { _strait[0] }, ESeaMark.Avoid, byAi: true)), _state);
		sent.Execute(_state);
		Assert.DoesNotContain(_strait[0], _britain.SeaMarksByHand);
	}

	// --- along the coast ---

	[Fact]
	public void A_harbour_along_its_own_coast_is_fed_while_units_there_go_short_and_ships_are_to_spare()
	{
		var world = new ConvoySeaWorld();
		int south = world.Sea(100);
		int north = world.Sea(200);
		world.Join(south, north);
		int london = world.Port(Eng, south, 10);
		int road = world.Port(Eng, south, 0);
		int town = world.Port(Eng, north, 0);
		int hull = world.Port(Eng, north, 3);
		world.Join(london, road);
		world.Join(road, town);
		world.Join(town, hull);
		world.Capital(london);
		CGameState state = world.State(All);
		CCountry britain = state.Country(Eng)!;
		britain.Transports = britain.TransportsAtSharing = 20;
		state.Province(hull).SupplyDrawn[EGoods.Supplies] = CFixedPoint.FromInt(5);
		var division = new CUnit(EUnitKind.Division, Eng) { Id = 900, Location = hull, SuppliesReceived = CFixedPoint.Parse("0.5") };
		division.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Unit = division });
		britain.Units.Add(division);
		List<CCommand> Look() => CConvoyAi.Look(state, CSupplyNetworks.Refresh(state), britain);

		britain.Transports = 5;
		Assert.Empty(Look());
		britain.Transports = 20;
		division.SuppliesReceived = CFixedPoint.One;
		Assert.Empty(Look());
		division.SuppliesReceived = CFixedPoint.Parse("0.5");

		CCommand made = Assert.Single(Look());
		Assert.IsType<COwnConvoyCommand>(made);
		Assert.True(made.MayExecute(state));
		made.Execute(state);
		CConvoy coast = Assert.Single(britain.Convoys);
		Assert.Equal((london, hull, true), (coast.Start, coast.End, coast.IsOwn));
		Assert.Empty(Look());

		// Its harbour full, it goes, and not before its twenty-first day.
		state.Province(hull).Pool[EGoods.Supplies] = CFixedPoint.FromInt(100);
		Assert.Empty(Look());
		state.SetClock(state.TotalHours + 21 * CGameState.HoursPerDay);
		CCommand ended = Assert.Single(Look());
		Assert.IsType<CCancelConvoyCommand>(ended);
		ended.Execute(state);
		Assert.Empty(britain.Convoys);
	}

	// --- when, and by whom ---

	[Fact]
	public void A_country_looks_once_a_week_and_on_the_day_a_war_of_its_changes_and_a_played_one_never()
	{
		int looks = 0;
		for (int day = 0; day < 14; day++)
		{
			_state.SetClock(_state.TotalHours + CGameState.HoursPerDay);
			CConvoyAi.RunDaily(_state);
			looks += _state.Outbox.Count > 0 ? 1 : 0;
			_state.Outbox.Clear();                                        // not run, so the next look finds the same to do
		}
		Assert.Equal(2, looks);

		while (CConvoyAi.IsDue(_state, _britain))
		{
			_state.SetClock(_state.TotalHours + CGameState.HoursPerDay);
		}
		_britain.LastWarChangeHour = _state.TotalHours - 7;
		CConvoyAi.RunDaily(_state);
		Assert.NotEmpty(_state.Outbox);
		// One begun by a command while the clock stood at yesterday's look came after it, and is not left for the week's.
		_britain.LastWarChangeHour = _state.TotalHours - CGameState.HoursPerDay;
		Assert.True(CConvoyAi.IsDue(_state, _britain));
		_britain.LastWarChangeHour--;
		Assert.False(CConvoyAi.IsDue(_state, _britain));
		_state.Outbox.Clear();

		_state.Played.Add(Eng);
		CConvoyAi.RunDaily(_state);
		Assert.Empty(_state.Outbox);

		var without = new ConvoyAiTests(round: 4, choices: new[] { EChoice.OwnConvoys, EChoice.ConvoySeaMarks });
		for (int day = 0; day < 7; day++)
		{
			without._state.SetClock(without._state.TotalHours + CGameState.HoursPerDay);
			CConvoyAi.RunDaily(without._state);
		}
		Assert.Empty(without._state.Outbox);
	}

	[Fact]
	public void It_gives_a_players_commands_and_no_others()
	{
		_britain.SeaMarks[_round[3]] = ESeaMark.Never;                     // and one of its own to take off
		(_supply.IsOwn, _supply.KeepTransports) = (true, 3);               // nor is this a player's
		List<CCommand> commands = Look();

		Assert.True(commands.Count > 2);
		Assert.All(commands, command => Assert.True(command is CMarkSeasCommand or CSetConvoyOwnCommand or CKeepConvoyShipsCommand
			or COwnConvoyCommand or CCancelConvoyCommand));
		Assert.All(commands, command => Assert.True(OpenHOI3.Sim.Multiplayer.COrderCheck.MayGive(command, Eng)));
	}

	// --- no peeking ---

	[Fact]
	public void What_it_cannot_know_changes_nothing_it_does()
	{
		var other = new ConvoyAiTests(round: 4, level: 1);                 // the harbour's level, which nobody is shown
		foreach (int sea in other._round)
		{
			Fleet(other._state, Ger, sea);                                // an enemy fleet in every sea of the way round, unseen
		}
		CConvoy theirs = CConvoyMaker.Create(other._state, other._state.Country(Ger)!, other._brest, other._malta, forSupplies: true);
		theirs.Transports = 50;                                           // a convoy of the enemy's
		CConvoyLosses.Lose(other._state, theirs, 30, 0, _britain, other._round[1]);
		other._state.Country(Ger)!.SeaMarks[other._round[0]] = ESeaMark.Never;
		foreach (ConvoyAiTests world in new[] { this, other })
		{
			CProvinceIntel.Rebuild(world._state);
			CConvoyDanger.RunDaily(world._state);
		}
		// What Britain's own sinking taught it is its own to know: the raider's side keeps nothing of it.
		Assert.Equal(_britain.ConvoyDanger, other._britain.ConvoyDanger);

		List<CCommand> blind = Look();
		Assert.NotEmpty(blind);
		Assert.Equal(Told(blind), Told(other.Look()));

		// The control: one of those fleets seen, by a ship of its own there, is another matter.
		Fleet(other._state, Eng, other._round[0]);
		for (int day = 0; day < 60; day++)
		{
			CProvinceIntel.Rebuild(other._state);
			CConvoyDanger.RunDaily(other._state);
		}
		Assert.NotEqual(Told(blind), Told(other.Look()));
	}
}
