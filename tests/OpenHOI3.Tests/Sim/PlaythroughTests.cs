using System;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// An enhanced game's playthrough record (<c>docs/mechanics/playthrough.md</c>): its tables and their indexes, a year's
/// block packed and unpacked, what it records of a unit, why a unit went, losses by cause a month, a faithful game
/// recording nothing, and the save - its rows and its open part - written and read back.
/// </summary>
public class PlaythroughTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static CGameState State(bool enhanced = true)
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Potsdam", isSea: false) { Owner = Ger, Controller = Ger },
			},
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } });
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		return state;
	}

	private static CUnit Division(CGameState state, int id, int location)
	{
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		var unit = new CUnit(EUnitKind.Division, Ger) { Id = id, Location = location, Name = $"{id}. Infanterie-Division" };
		unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Name = "Infanterie" });
		state.Country(Ger)!.Units.Add(unit);
		return unit;
	}

	/// <summary>An hour passed and read, as the tick's last step reads it.</summary>
	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	private static int Rows(CGameState state, string table) => state.Playthrough.TableNamed(table)!.Count;

	[Fact]
	public void A_table_finds_its_rows_through_an_index_and_by_hours()
	{
		var table = new CPlaythroughTable("moves", "*unit province");
		table.Add(10, 1, 100);
		table.Add(10, 2, 200);
		table.Add(20, 1, 101);
		table.Add(30, 1, 102);

		Assert.Equal(new[] { 0, 2, 3 }, table.Where(0, 1));
		Assert.Equal(new[] { 2 }, table.Where(0, 1, fromHour: 15, toHour: 30));
		Assert.Empty(table.Where(0, 3));
		// A column with no index is read, its rows within the hours asked.
		Assert.Equal(new[] { 1 }, table.Where(1, 200));
		Assert.Equal((2, 3), (table.FirstAtOrAfter(11), table.FirstAtOrAfter(30)));
		Assert.Equal((2, 4), table.Between(20, 99));
	}

	[Fact]
	public void A_years_rows_pack_to_a_block_and_come_back_with_their_texts()
	{
		var texts = new CPlaythroughTexts();
		var table = new CPlaythroughTable("unit_created", "*unit *$owner $name");
		table.Add(5, 7, texts.Of("GER"), texts.Of("1. Armee"));
		table.Add(9, 8, texts.Of("ITA"), 0);
		table.Add(9, 9, texts.Of("GER"), texts.Of("2. Armee"));

		byte[] block = CPlaythroughBlock.Pack(table, 0, 3, texts);
		var otherTexts = new CPlaythroughTexts();
		otherTexts.Of("already here");
		var back = new CPlaythroughTable("unit_created", "*unit *$owner $name");

		Assert.True(CPlaythroughBlock.Unpack(block, back, otherTexts));
		Assert.Equal(3, back.Count);
		Assert.Equal(new[] { 5, 9, 9 }, Enumerable.Range(0, 3).Select(row => back.Hours[row]));
		Assert.Equal("ITA", otherTexts.Text(back[1, 1]));
		Assert.Equal(0, back[1, 2]);
		Assert.Equal("2. Armee", otherTexts.Text(back[2, 2]));
		Assert.Equal(new[] { 0, 2 }, back.Where(1, otherTexts.Find("GER")));
		// Another table's shape, or another version, is no block of this one.
		Assert.False(CPlaythroughBlock.Unpack(block, new CPlaythroughTable("x", "a b"), otherTexts));
		Assert.False(CPlaythroughBlock.Unpack(new byte[] { 99, 1, 2 }, back, otherTexts));
	}

	[Fact]
	public void A_faithful_game_records_nothing()
	{
		CGameState state = State(enhanced: false);
		state.Playthrough.Start(state);
		Division(state, 1, 1);
		Hour(state);
		Assert.Equal(0, state.Playthrough.Rows);
	}

	[Fact]
	public void A_unit_is_told_as_it_is_made_moves_and_goes_and_why_it_went()
	{
		CGameState state = State();
		CUnit first = Division(state, 1, 1);
		state.Playthrough.Start(state);
		// A new record tells the units in service as it begins, and each country's capital, and nothing more until something
		// changes.
		Assert.Equal(1, Rows(state, "unit_created"));
		Assert.Equal(1, Rows(state, "brigade_created"));
		Assert.Equal(1, Rows(state, "capital_moved"));
		Hour(state);
		Assert.Equal(3, state.Playthrough.Rows);

		CUnit second = Division(state, 2, 2);
		first.Location = 2;
		Hour(state);
		CPlaythroughTable created = state.Playthrough.TableNamed("unit_created")!;
		Assert.Equal(2, created.Count);
		Assert.Equal(new[] { 1, 2 }, new[] { created[0, created.ColumnOf("unit")], created[1, created.ColumnOf("unit")] });
		Assert.Equal("2. Infanterie-Division", state.Playthrough.Texts.Text(created[1, created.ColumnOf("name")]));
		Assert.Equal(2, Rows(state, "brigade_created"));
		Assert.Equal(1, Rows(state, "unit_moved"));

		CCombatRetreat.RemoveFromGame(state, second, EUnitRemoval.Sunk);
		Hour(state);
		CPlaythroughTable removed = state.Playthrough.TableNamed("unit_removed")!;
		Assert.Equal(1, removed.Count);
		Assert.Equal((int)EUnitRemoval.Sunk, removed[0, removed.ColumnOf("reason")]);
	}

	[Fact]
	public void An_ordinary_hours_look_may_be_read_beside_the_AI_and_tells_what_the_tick_in_turn_tells()
	{
		CGameState state = State();
		CUnit unit = Division(state, 1, 1);
		// Not before the record has begun, nor in a faithful game; an ordinary hour once it has, and not one that turns a day.
		Assert.False(state.Playthrough.MayReadHourBeside(state, state.Date));
		state.Playthrough.Start(state);
		Assert.True(state.Playthrough.MayReadHourBeside(state, state.Date));
		Assert.False(state.Playthrough.MayReadHourBeside(state, new CDate(1935, 12, 31)));
		CGameState faithful = State(enhanced: false);
		faithful.Playthrough.Start(faithful);
		Assert.False(faithful.Playthrough.MayReadHourBeside(faithful, faithful.Date));

		// The tick's hours, the record's look read beside the AI's phase in the ordinary ones and in its place at the day's
		// turn: a move in each told at its hour.
		var moved = new System.Collections.Generic.List<long>();
		for (int hour = 0; hour < 30; hour++)
		{
			if (hour is 5 or 23)
			{
				unit.Location = unit.Location == 1 ? 2 : 1;
				moved.Add(state.TotalHours + 1);
			}
			CTick.RunHour(state);
		}
		CPlaythroughTable table = state.Playthrough.TableNamed("unit_moved")!;
		Assert.Equal(moved, Enumerable.Range(0, table.Count).Select(row => (long)table.Hours[row]));
	}

	/// <summary>
	/// The rule the look read aside stands on, held to where checked (<c>CTick.RecordBeside</c>): while it runs, a telling
	/// of the record from any thread but the look's is thrown, and a change to what the look reads is found at its own place.
	/// </summary>
	[Fact]
	public void The_look_read_aside_throws_on_a_telling_beside_it_and_on_a_change_to_what_it_reads()
	{
		CGameState state = State();
		CUnit unit = Division(state, 1, 1);
		state.Playthrough.Start(state);
		state.CheckKept = true;
		Assert.True(CPlaythrough.ChecksLookAside(state));

		// The AI's phase, on this thread, tells the record while the look runs aside: thrown, the look's own thread let be.
		state.Playthrough.BeginLookAside(state);
		Assert.Throws<InvalidOperationException>(() => state.Playthrough.Queued(unit.Id, EUnitRemoval.Sunk));
		Assert.Throws<InvalidOperationException>(() => CStrengthTrace.Lost(state, unit.SubUnits[0], 100, ELossCause.Attrition));
		Assert.Throws<InvalidOperationException>(() => state.Playthrough.Pacts);
		System.Threading.Tasks.Task.Run(() =>
		{
			state.Playthrough.RunHourAside(state, state.Date);
			state.Playthrough.Queued(unit.Id, EUnitRemoval.Sunk);
		}).Wait();
		// Nothing the look reads changed: let go, and told again from here.
		state.Playthrough.EndLookAside(state);
		Assert.Equal(EUnitRemoval.Sunk, state.Playthrough.QueuedReason(unit.Id));

		// The phase moves a unit while the look reads aside: found where the look would have read it.
		state.Playthrough.BeginLookAside(state);
		unit.Location = 2;
		Assert.Throws<InvalidOperationException>(() => state.Playthrough.EndLookAside(state));
		state.Playthrough.Queued(unit.Id, EUnitRemoval.Sunk);
	}

	/// <summary>
	/// An enhanced game's events for what the hour lost fire after the AI's phase and tell the record so: the check on the
	/// look read aside is over by then, and the whole hour runs - on the hour itself, and on the ones after it.
	/// </summary>
	[Fact]
	public void An_event_for_a_lost_ship_is_told_in_an_hour_whose_look_was_read_aside()
	{
		CGameState state = State();
		Division(state, 1, 1);
		state.Events = new[] { new OpenHOI3.Sim.Script.CEvent(isProvinceEvent: false, "events/test.txt", 1) { Id = 60800 } };
		state.OnActions = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.IReadOnlyList<int>>
		{
			[OpenHOI3.Sim.Events.COwnOnActions.UnitLost] = new[] { 60800 },
		};
		state.Playthrough.Start(state);
		state.CheckKept = true;
		state.LostThisHour.Add(new OpenHOI3.Sim.Events.CUnitLoss("Bismarck (BB)", Ger, 1));
		// An ordinary hour, with nothing queued for removal: the look is read beside the AI's phase, and checked.
		Assert.True(state.Playthrough.MayReadHourBeside(state, state.Date));
		Assert.True(CPlaythrough.ChecksLookAside(state));

		CTick.RunHour(state);

		Assert.Equal(1, Rows(state, "event"));
		Assert.Empty(state.LostThisHour);
		CTick.RunHour(state);
		Assert.Equal(1, Rows(state, "event"));
	}

	[Fact]
	public void Strength_lost_is_written_a_month_per_unit_and_cause()
	{
		CGameState state = State();
		CUnit unit = Division(state, 1, 1);
		state.Playthrough.Start(state);
		CSubUnit brigade = unit.SubUnits[0];
		CStrengthTrace.Lost(state, brigade, 300, ELossCause.Attrition);
		CStrengthTrace.Lost(state, brigade, 200, ELossCause.Attrition);
		CStrengthTrace.Lost(state, brigade, 1000, ELossCause.Combat);
		while (state.Date.Month == 1)
		{
			Hour(state);
		}
		CPlaythroughTable losses = state.Playthrough.TableNamed("losses")!;
		Assert.Equal(2, losses.Count);
		int cause = losses.ColumnOf("cause");
		int strength = losses.ColumnOf("strength");
		Assert.Equal(500, Enumerable.Range(0, 2).Single(row => losses[row, cause] == (int)ELossCause.Attrition) is int a ? losses[a, strength] : 0);
		Assert.Equal(1000, Enumerable.Range(0, 2).Single(row => losses[row, cause] == (int)ELossCause.Combat) is int c ? losses[c, strength] : 0);
	}

	[Fact]
	public void A_ship_leaving_a_convoy_raids_fight_starts_no_battle_where_one_leaving_a_battle_does()
	{
		CGameState state = State();
		state.Playthrough.Start(state);
		var destroyer = new CSubUnitType("destroyer", EUnitBranch.Naval);
		var fleet = new CUnit(EUnitKind.Navy, Ger) { Id = 5, Location = 1 };
		fleet.SubUnits.Add(new CSubUnit(destroyer) { Id = 50, Unit = fleet });
		var raid = new CCombat(1, ECombatKind.Naval) { IsConvoyBattle = true };
		var battle = new CCombat(1, ECombatKind.Naval);

		state.Playthrough.LeftBattle(state, raid.Attacker, fleet);
		Assert.Equal(0, Rows(state, "battle_started"));
		Assert.Empty(state.Playthrough.Open().Battles);

		state.Playthrough.LeftBattle(state, battle.Attacker, fleet);
		Assert.Equal(1, Rows(state, "battle_started"));
		Assert.Single(state.Playthrough.Open().Battles);
	}

	private static readonly CCountryTag Ita = new("ITA");
	private static readonly CCountryTag Eng = new("ENG");

	/// <summary>
	/// Germany and Italy at war with England, a sea between them, and a naval battle on it: two German and Italian fleets
	/// against an English one - the Italian fleet not in it where <paramref name="italianFighting"/> is not.
	/// </summary>
	private static (CGameState State, CCombat Battle, CUnit German, CUnit Italian, CUnit English) SeaBattle(bool italianFighting = true)
	{
		var state = new CGameState(new CDate(1940, 6, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mediterranean", isSea: true) },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "" },
				new CCountry { Tag = Eng, Name = "England", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Wars.Add(new OpenHOI3.Sim.Wars.CWar("A war before"));
		var war = new OpenHOI3.Sim.Wars.CWar("The war");
		war.Attackers.AddRange(new[] { Ger, Ita });
		war.Defenders.Add(Eng);
		state.Wars.Add(war);
		var cruiser = new CSubUnitType("light_cruiser", EUnitBranch.Naval);
		CUnit Fleet(CCountryTag owner, int id)
		{
			var fleet = new CUnit(EUnitKind.Navy, owner) { Id = id, Location = 1 };
			fleet.SubUnits.Add(new CSubUnit(cruiser) { Id = id * 10, Unit = fleet });
			fleet.SubUnits.Add(new CSubUnit(cruiser) { Id = id * 10 + 1, Unit = fleet });
			state.Country(owner)!.Units.Add(fleet);
			return fleet;
		}
		CUnit german = Fleet(Ger, 1), italian = Fleet(Ita, 2), english = Fleet(Eng, 3);
		state.Playthrough.Start(state);
		var battle = new CCombat(1, ECombatKind.Naval);
		battle.Attacker.Add(german);
		if (italianFighting)
		{
			battle.Attacker.Add(italian);
		}
		battle.Defender.Add(english);
		state.Combats.Add(battle);
		return (state, battle, german, italian, english);
	}

	[Fact]
	public void A_war_started_is_kept_by_its_number_and_leaders_and_not_by_a_name()
	{
		(CGameState state, _, _, _, _) = SeaBattle();
		var later = new OpenHOI3.Sim.Wars.CWar("A third war");
		later.Attackers.Add(Ita);
		later.Defenders.Add(Eng);
		state.Wars.Add(later);

		state.Playthrough.RunHour(state, state.Date);

		// The war keeps its own name in the save, and a declared war's is worded only as it is shown (playthrough.md, section 3).
		CPlaythroughTable started = state.Playthrough.TableNamed("war_started")!;
		Assert.Equal(new[] { "war", "attacker", "defender" }, started.Columns);
		int row = Assert.Single(Enumerable.Range(0, started.Count));
		Assert.Equal(3, started[row, started.ColumnOf("war")]);
		Assert.Equal("ITA", state.Playthrough.Texts.Text(started[row, started.ColumnOf("attacker")]));
		Assert.Equal("ENG", state.Playthrough.Texts.Text(started[row, started.ColumnOf("defender")]));
	}

	[Fact]
	public void A_battle_of_two_countries_against_one_keeps_each_countrys_losses_and_its_war()
	{
		(CGameState state, CCombat battle, CUnit german, CUnit italian, CUnit english) = SeaBattle();
		CStrengthTrace.Lost(state, german.SubUnits[0], 300, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, german.SubUnits[1], 200, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, italian.SubUnits[0], 700, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, english.SubUnits[0], 1500, ELossCause.Combat, battle);
		// A loss of no battle's - attrition - is the unit's month's, not the battle's.
		CStrengthTrace.Lost(state, german.SubUnits[0], 50, ELossCause.Attrition);

		state.Playthrough.BattleEnded(state, battle);

		CPlaythroughTable units = state.Playthrough.TableNamed("battle_unit")!;
		int owner = units.ColumnOf("owner"), lost = units.ColumnOf("strength_lost"), side = units.ColumnOf("side");
		var byCountry = Enumerable.Range(0, units.Count)
			.ToDictionary(row => state.Playthrough.Texts.Text(units[row, owner]), row => (units[row, side], units[row, lost]));
		Assert.Equal((1, 500), byCountry["GER"]);
		Assert.Equal((1, 700), byCountry["ITA"]);
		Assert.Equal((2, 1500), byCountry["ENG"]);
		CPlaythroughTable ended = state.Playthrough.TableNamed("battle_ended")!;
		Assert.Equal(2, ended[0, ended.ColumnOf("war")]);
	}

	[Fact]
	public void A_ship_sunk_in_a_battle_is_told_with_the_battle_and_one_sunk_otherwise_without()
	{
		(CGameState state, CCombat battle, CUnit german, _, CUnit english) = SeaBattle();
		CSubUnit sunkInBattle = english.SubUnits[1];
		CStrengthTrace.Lost(state, sunkInBattle, 2000, ELossCause.Combat, battle);
		english.SubUnits.Remove(sunkInBattle);
		CSunkShips.Add(state, Eng, sunkInBattle);
		Hour(state);
		CSubUnit scuttled = german.SubUnits[1];
		german.SubUnits.Remove(scuttled);
		CSunkShips.Add(state, Ger, scuttled);
		Hour(state);

		CPlaythroughTable sunk = state.Playthrough.TableNamed("ship_sunk")!;
		Assert.Equal(2, sunk.Count);
		Assert.Equal(state.Playthrough.TableNamed("battle_started")![0, 0], sunk[0, sunk.ColumnOf("battle")]);
		Assert.Equal(0, sunk[1, sunk.ColumnOf("battle")]);
	}

	[Fact]
	public void A_battle_saved_half_fought_tells_its_whole_losses_and_war_at_its_end_after_a_load()
	{
		(CGameState state, CCombat battle, CUnit german, _, _) = SeaBattle();
		CStrengthTrace.Lost(state, german.SubUnits[0], 300, ELossCause.Combat, battle);
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		Assert.Contains("open_battle_losses=", writer.Text);

		(CGameState loaded, CCombat sameBattle, CUnit sameGerman, _, _) = SeaBattle();
		loaded.Playthrough.Clear();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(writer.Text).Children.Single(node => node.Key == CSavePlaythrough.Key), new CSaveReport());
		loaded.Playthrough.Start(loaded);
		CStrengthTrace.Lost(loaded, sameGerman.SubUnits[0], 200, ELossCause.Combat, sameBattle);
		loaded.Playthrough.BattleEnded(loaded, sameBattle);

		CPlaythroughTable units = loaded.Playthrough.TableNamed("battle_unit")!;
		int row = Enumerable.Range(0, units.Count).Single(r => units[r, units.ColumnOf("unit")] == sameGerman.Id);
		Assert.Equal(500, units[row, units.ColumnOf("strength_lost")]);
		Assert.Equal(1, units[row, units.ColumnOf("battle")]);
		CPlaythroughTable ended = loaded.Playthrough.TableNamed("battle_ended")!;
		Assert.Equal(2, ended[0, ended.ColumnOf("war")]);
	}

	/// <summary>Each <c>battle_country</c> row: the country and its side.</summary>
	private static (string Country, int Side)[] BattleCountries(CGameState state)
	{
		CPlaythroughTable table = state.Playthrough.TableNamed("battle_country")!;
		return Enumerable.Range(0, table.Count)
			.Select(row => (state.Playthrough.Texts.Text(table[row, table.ColumnOf("country")]), table[row, table.ColumnOf("side")])).ToArray();
	}

	[Fact]
	public void A_country_whose_units_all_left_a_battle_before_a_save_is_still_its_sides_at_its_end_after_a_load()
	{
		// Played through: the Italian fleet leaves, the game is saved, and the battle ends.
		(CGameState straight, CCombat battle, _, CUnit italian, _) = SeaBattle();
		Hour(straight);
		battle.Attacker.Remove(straight, italian);
		Hour(straight);
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, straight);
		var openStraight = straight.Playthrough.OpenBattles(straight).Single().Countries;
		straight.Playthrough.BattleEnded(straight, battle);

		// The same game loaded: the original's save keeps no side's countries, so the battle has them again from the units
		// still in it - Italy's are gone.
		(CGameState loaded, CCombat same, _, _, _) = SeaBattle(italianFighting: false);
		loaded.Playthrough.Clear();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(writer.Text).Children.Single(node => node.Key == CSavePlaythrough.Key), new CSaveReport());
		loaded.Playthrough.Start(loaded);
		Assert.DoesNotContain(Ita, same.Attacker.Countries);
		Assert.Equal(openStraight, loaded.Playthrough.OpenBattles(loaded).Single().Countries);
		loaded.Playthrough.BattleEnded(loaded, same);

		Assert.Equal(new[] { ("GER", 1), ("ITA", 1), ("ENG", 2) }, BattleCountries(straight));
		Assert.Equal(BattleCountries(straight), BattleCountries(loaded));
	}

	[Fact]
	public void A_province_changing_hands_is_told_with_who_held_it_and_who_takes_it()
	{
		CGameState state = ScriptWorld.State(atWar: true);
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		CProvince warsaw = state.Province(4);
		var before = warsaw.Controller;

		CProvinceHands.SetController(state, warsaw, ScriptWorld.Ger);

		CPlaythroughTable control = state.Playthrough.TableNamed("province_controller")!;
		Assert.Equal(1, control.Count);
		Assert.Equal(4, control[0, control.ColumnOf("province")]);
		Assert.Equal(before?.Value ?? "", state.Playthrough.Texts.Text(control[0, control.ColumnOf("from")]));
		Assert.Equal("GER", state.Playthrough.Texts.Text(control[0, control.ColumnOf("to")]));
	}

	[Fact]
	public void An_event_answered_is_told_with_the_option_chosen()
	{
		CGameState state = ScriptWorld.State(atWar: true);
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		var asked = new OpenHOI3.Sim.Script.CEvent(false, "", 1) { Id = 4242, Title = "EVT" };
		asked.Options.Add(new OpenHOI3.Sim.Script.CEventOption { Name = "EVT_A" });
		asked.Options.Add(new OpenHOI3.Sim.Script.CEventOption { Name = "EVT_B" });

		new OpenHOI3.Sim.Commands.CSelectEventOptionCommand(asked, OpenHOI3.Sim.Script.CEventScope.Start(ScriptWorld.Ger), 1).Execute(state);

		CPlaythroughTable answers = state.Playthrough.TableNamed("event_answer")!;
		Assert.Equal(1, answers.Count);
		Assert.Equal("GER", state.Playthrough.Texts.Text(answers[0, answers.ColumnOf("country")]));
		Assert.Equal(4242, answers[0, answers.ColumnOf("event")]);
		Assert.Equal(1, answers[0, answers.ColumnOf("option")]);
	}

	[Fact]
	public void A_battle_is_told_with_the_weather_where_it_began()
	{
		(CGameState state, CCombat battle, CUnit german, _, _) = SeaBattle();
		CProvince sea = state.Province(1);
		sea.Weather.Temperature = new CFixedPoint(-12_000);
		sea.IsNight = true;
		sea.Climate = 5;

		CStrengthTrace.Lost(state, german.SubUnits[0], 100, ELossCause.Combat, battle);

		CPlaythroughTable started = state.Playthrough.TableNamed("battle_started")!;
		Assert.Equal(-12_000, started[0, started.ColumnOf("temperature")]);
		Assert.Equal(1, started[0, started.ColumnOf("night")]);
		Assert.Equal(5, started[0, started.ColumnOf("season")]);
	}

	[Fact]
	public void An_encirclement_being_followed_and_yesterdays_home_are_saved_and_read_back_as_they_were()
	{
		CGameState state = State();
		var pocket = new CPlaythroughPockets.CPocket { Number = 3, Country = Ger, Started = 1234, Men = 45_000,
			Provinces = new System.Collections.Generic.HashSet<int> { 7, 9, 12 }, Units = new System.Collections.Generic.HashSet<int> { 40, 41 } };
		// One not yet lasted: no number, what it was as it formed, a division lost in it meanwhile.
		var forming = new CPlaythroughPockets.CPocket { Country = Ger, Started = 2000, Men = 9_000, Encircler = new CCountryTag("POL"), War = 2,
			Named = 9, FirstProvinces = 2, FirstDivisions = 1, FirstMen = 9_500, BySea = true,
			Provinces = new System.Collections.Generic.HashSet<int> { 30, 31 }, Units = new System.Collections.Generic.HashSet<int> { 50 } };
		forming.Lost.Add((2010, 51, Ger, (int)EUnitRemoval.NoRetreat));
		state.Playthrough.Pockets.Reopen(4, new[] { pocket, forming }, new[] { 1, 2, 17, 300 });

		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		Assert.Contains("open_pockets=", writer.Text);
		Assert.Contains("home_yesterday=", writer.Text);
		CGameState loaded = State();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(writer.Text).Children.Single(node => node.Key == CSavePlaythrough.Key), new CSaveReport());

		Assert.Equal(2, loaded.Playthrough.Pockets.Open.Count);
		CPlaythroughPockets.CPocket back = loaded.Playthrough.Pockets.Open[0];
		Assert.Equal((3, "GER", 1234L, 45_000L), (back.Number, back.Country.Value, back.Started, back.Men));
		CPlaythroughPockets.CPocket stillForming = loaded.Playthrough.Pockets.Open[1];
		Assert.Equal((0, "POL", 2, 9, 2, 1, 9_500L, true), (stillForming.Number, stillForming.Encircler?.Value, stillForming.War, stillForming.Named,
			stillForming.FirstProvinces, stillForming.FirstDivisions, stillForming.FirstMen, stillForming.BySea));
		Assert.Equal((2010L, 51, "GER", (int)EUnitRemoval.NoRetreat), (stillForming.Lost[0].Hour, stillForming.Lost[0].Unit, stillForming.Lost[0].Owner.Value, stillForming.Lost[0].Reason));
		Assert.Equal(new[] { 7, 9, 12 }, back.Provinces.OrderBy(p => p));
		Assert.Equal(new[] { 40, 41 }, back.Units.OrderBy(u => u));
		Assert.Equal(new[] { 1, 2, 17, 300 }, loaded.Playthrough.Pockets.HomeYesterday.OrderBy(p => p));
		Assert.Equal(4, loaded.Playthrough.Pockets.NextPocket);
	}

	[Fact]
	public void The_record_is_saved_a_block_a_year_and_loaded_as_it_was_with_its_open_part()
	{
		var faithful = new CSaveTextWriter();
		CSavePlaythrough.Write(faithful, State(enhanced: false));
		Assert.Equal("", faithful.Text);

		CGameState state = State();
		CUnit unit = Division(state, 1, 1);
		state.Playthrough.Start(state);
		Division(state, 2, 1);
		unit.Location = 2;
		Hour(state);
		CStrengthTrace.Lost(state, unit.SubUnits[0], 400, ELossCause.Rotation);

		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		Assert.Contains("openhoi_playthrough=", writer.Text);
		Assert.Contains("unit_created=", writer.Text);
		// The month's losses keep each unit's owner as it lost: written at the month's turn, a unit gone by then is still its.
		Assert.Contains("open_month_losses=", writer.Text);
		Assert.Contains("\"GER\"", writer.Text[writer.Text.IndexOf("open_month_losses=", StringComparison.Ordinal)..]);

		CGameState loaded = State();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(writer.Text).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		foreach (CPlaythroughTable table in state.Playthrough.Tables)
		{
			Assert.Equal(table.Count, loaded.Playthrough.TableNamed(table.Name)!.Count);
		}
		CPlaythroughTable created = loaded.Playthrough.TableNamed("unit_created")!;
		Assert.Equal("2. Infanterie-Division", loaded.Playthrough.Texts.Text(created[1, created.ColumnOf("name")]));

		// And saved again it is the same, the month's losses still open.
		var again = new CSaveTextWriter();
		CSavePlaythrough.Write(again, loaded);
		Assert.Equal(writer.Text, again.Text);
	}

	[Fact]
	public void A_change_within_a_day_saved_before_its_turn_is_told_at_the_turn_after_a_load_as_without_one()
	{
		CGameState straight = State();
		straight.Playthrough.Start(straight);
		for (int hour = 0; hour < 5; hour++)
		{
			Hour(straight);
		}
		// A faction joined in the morning; the day's pass tells it at midnight.
		straight.Country(Ger)!.Faction = "axis";
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, straight);
		Assert.Contains("open_facts=", writer.Text);

		CGameState loaded = State();
		for (int hour = 0; hour < 5; hour++)
		{
			loaded.AdvanceOneHour();
		}
		loaded.Country(Ger)!.Faction = "axis";
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(writer.Text).Children.Single(node => node.Key == CSavePlaythrough.Key), new CSaveReport());
		loaded.Playthrough.Start(loaded);

		foreach (CGameState game in new[] { straight, loaded })
		{
			while (game.Date.Day == 1)
			{
				Hour(game);
			}
			CPlaythroughTable faction = game.Playthrough.TableNamed("faction")!;
			Assert.Equal(1, faction.Count);
			Assert.Equal("axis", game.Playthrough.Texts.Text(faction[0, faction.ColumnOf("to")]));
		}
		Assert.Equal(straight.Playthrough.TableNamed("faction")!.Hours[0], loaded.Playthrough.TableNamed("faction")!.Hours[0]);
	}
}
