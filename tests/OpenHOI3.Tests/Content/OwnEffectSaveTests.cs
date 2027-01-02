using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// What an enhanced game's own effects and files leave in a save, written and read back, against
/// <c>docs/mechanics/savegame.md</c>, section 34. A game with none of it writes none of the keys.
/// </summary>
public class OwnEffectSaveTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static CGameState State(out CCountry germany)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
		return new CGameState(new CDate(1936, 1, 7),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Kiel", isSea: false) { Owner = Ger, Controller = Ger } }, new[] { germany },
			buildings: new[] { new CBuilding(0, "industry", 10, "industry", CFixedPoint.One) })
		{
			SubUnitTypes = new Dictionary<string, CSubUnitType> { ["infantry_brigade"] = new("infantry_brigade", EUnitBranch.Land), ["destroyer"] = new("destroyer", EUnitBranch.Naval) },
			Traits = new[] { new CTrait("logistics_wizard"), new CTrait("old_guard") },
			Events = new[]
			{
				new CEvent(isProvinceEvent: false, "events/test.txt", 1) { Id = 7 }, new CEvent(isProvinceEvent: true, "events/test.txt", 2) { Id = 8 },
			},
		};
	}

	[Fact]
	public void Events_ordered_for_later_come_back_in_their_order_with_their_hour_their_scope_and_their_chance()
	{
		CGameState state = State(out _);
		CEventScope country = CEventScope.Start(Ger);
		country.RandomState = 4_000_000_001;
		CDelayedEvents.Order(state, state.Events[0], country, 30);
		CDelayedEvents.Order(state, state.Events[1], CEventScope.Start(Ger, 1, Pol, 1), 2);

		ClausewitzNode save = ClausewitzParser.Parse(CSaveWriter.Write(state));
		CGameState loaded = State(out _);
		CSaveDelayedEvents.Read(loaded, save.Get(CSaveDelayedEvents.Key)!, new CSaveReport());

		Assert.Equal(new[] { 7, 8 }, loaded.DelayedEvents.Select(delayed => delayed.Event.Id));
		Assert.Equal(state.DelayedEvents.Select(delayed => delayed.DueHour), loaded.DelayedEvents.Select(delayed => delayed.DueHour));
		CEventScope first = loaded.DelayedEvents[0].Scope, second = loaded.DelayedEvents[1].Scope;
		Assert.Equal((Ger, 0, null, 0, 4_000_000_001), (first.Country, first.Province, first.FromCountry, first.FromProvince, first.RandomState));
		Assert.Equal((Ger, 1, Pol, 1), (second.Country, second.Province, second.FromCountry, second.FromProvince));
	}

	[Fact]
	public void Events_waiting_for_an_answer_come_back_open_and_a_game_without_the_fix_loses_them()
	{
		CGameState state = State(out _);
		state.Played.Add(Ger);
		CEventFiring.Fire(state, state.Events[0], CEventScope.Start(Ger, 0, Pol, 1, randomState: 4_000_000_001));
		CEventFiring.Fire(state, state.Events[1], CEventScope.Start(null, 1));
		Assert.DoesNotContain(CSaveOpenEvents.Key, CSaveWriter.Write(state));

		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		ClausewitzNode save = ClausewitzParser.Parse(CSaveWriter.Write(state));
		CGameState loaded = State(out _);
		CSaveOpenEvents.Read(loaded, save.Get(CSaveOpenEvents.Key)!, new CSaveReport());

		Assert.Equal(state.OpenEvents.Select(open => (open.Event.Id, open.Country, open.OpenedHour, open.DeadlineHour)),
			loaded.OpenEvents.Select(open => (open.Event.Id, open.Country, open.OpenedHour, open.DeadlineHour)));
		CEventScope first = loaded.OpenEvents[0].Scope, second = loaded.OpenEvents[1].Scope;
		Assert.Equal((Ger, 0, Pol, 1, 4_000_000_001), (first.Country, first.Province, first.FromCountry, first.FromProvince, first.Seed));
		Assert.Equal((null, 1), (second.Country, second.Province));
	}

	[Fact]
	public void An_event_the_files_no_longer_have_is_reported_and_left_out()
	{
		CGameState state = State(out _);
		var report = new CSaveReport();
		CSaveDelayedEvents.Read(state, ClausewitzParser.Parse("event = { id = 99 due = \"1936.2.1.0\" }"), report);
		Assert.Empty(state.DelayedEvents);
		Assert.NotEmpty(report.UnreadKeys);
	}

	[Fact]
	public void A_trait_taken_stays_taken_from_a_leader_whose_file_gives_it_and_a_skill_lowered_stays_lowered()
	{
		CGameState state = State(out CCountry germany);
		var leader = new CLeader(8) { Rank = 1, Skill = 1, StartingSkill = 3, Experience = CLeaders.Floor(1) };
		leader.Traits.Add(state.Traits[0]);
		leader.TraitsTaken.Add(state.Traits[1]);
		germany.ActiveLeaders.Add(leader);

		ClausewitzNode save = ClausewitzParser.Parse(Written(writer => CSaveLeaders.Write(writer, germany)));
		CGameState loaded = State(out CCountry again);
		var fresh = new CLeader(8) { Skill = 3, StartingSkill = 3, MaxSkill = 9 };
		fresh.Traits.Add(loaded.Traits[1]);
		loaded.Leaders[8] = fresh;
		CSaveLeaders.Read(loaded, again, save.Get("active_leaders")!, new CSaveReport());

		Assert.Equal(new[] { "logistics_wizard" }, fresh.Traits.Select(trait => trait.Key));
		Assert.Equal(new[] { "old_guard" }, fresh.TraitsTaken.Select(trait => trait.Key));
		Assert.Equal((1, CLeaders.Floor(1)), (fresh.Skill, fresh.Experience));
	}

	[Fact]
	public void A_leader_changed_before_he_is_in_service_is_kept_and_is_not_put_in_service()
	{
		CGameState state = State(out CCountry germany);
		var changed = new CLeader(8) { Skill = 5, StartingSkill = 3, Experience = CLeaders.Floor(5), ChangedWhileInactive = true };
		changed.Traits.Add(state.Traits[0]);
		changed.TraitsTaken.Add(state.Traits[1]);
		germany.Leaders.AddRange(new[] { changed, new CLeader(9) { Skill = 2, StartingSkill = 2 } });

		ClausewitzNode save = ClausewitzParser.Parse(Written(writer => CSaveLeaders.Write(writer, germany)));
		ClausewitzNode kept = save.Get(CSaveLeaders.InactiveKey)!;
		Assert.Equal("8", Assert.Single(kept.Children).Key);

		CGameState loaded = State(out CCountry again);
		var fresh = new CLeader(8) { Skill = 3, StartingSkill = 3 };
		fresh.Traits.Add(loaded.Traits[1]);
		loaded.Leaders[8] = fresh;
		again.Leaders.Add(fresh);
		CSaveLeaders.Read(loaded, again, save.Get("active_leaders")!, new CSaveReport());
		CSaveLeaders.ReadInactive(loaded, kept, new CSaveReport());

		Assert.Equal((0, 5, CLeaders.Floor(5), true), (fresh.Rank, fresh.Skill, fresh.Experience, fresh.ChangedWhileInactive));
		Assert.Equal(new[] { "logistics_wizard" }, fresh.Traits.Select(trait => trait.Key));
		Assert.Empty(again.ActiveLeaders);

		// In service, he is among those in service alone.
		germany.ActiveLeaders.Add(changed);
		Assert.DoesNotContain(CSaveLeaders.InactiveKey, Written(writer => CSaveLeaders.Write(writer, germany)));
	}

	[Fact]
	public void A_lines_fixed_price_comes_back_and_a_line_priced_as_any_writes_no_key()
	{
		CGameState state = State(out CCountry germany);
		var line = new CConstruction(Ger) { Id = 5, UnitId = 6, FixedCost = CFixedPoint.Parse("2.5"), FixedDuration = CFixedPoint.FromInt(700) };
		line.Brigades.Add(new CBrigadeOrder(state.SubUnitTypes["infantry_brigade"]) { Id = 9 });
		var building = new CConstruction(Ger) { Id = 10, Building = state.Buildings[0], Location = 1, FixedCost = CFixedPoint.One };
		var plain = new CConstruction(Ger) { Id = 11, Building = state.Buildings[0], Location = 1 };
		germany.Constructions.AddRange(new[] { line, building, plain });

		string text = Written(writer => CSaveLines.WriteQueue(writer, state, germany));
		ClausewitzNode save = ClausewitzParser.Parse(text);
		CGameState loaded = State(out CCountry again);
		var ids = new CSaveIds();
		CSaveLines.ReadMilitary(loaded, again, save.Get("military_construction")!, ids, new CSaveReport());
		foreach (ClausewitzNode block in save.All("building_construction"))
		{
			CSaveLines.ReadBuilding(loaded, again, block, ids, new CSaveReport());
		}

		Assert.Equal(new CFixedPoint?[] { CFixedPoint.Parse("2.5"), CFixedPoint.One, null }, again.Constructions.Select(each => each.FixedCost));
		Assert.Equal(new CFixedPoint?[] { CFixedPoint.FromInt(700), null, null }, again.Constructions.Select(each => each.FixedDuration));
		Assert.Equal(3, text.Split("openhoi_").Length - 1);
	}

	[Fact]
	public void A_unit_queued_to_go_is_still_queued_after_a_load_of_an_enhanced_game()
	{
		CGameState state = State(out CCountry germany);
		var unit = new CUnit(EUnitKind.Division, Ger) { Id = 40, Location = 1 };
		germany.Units.Add(unit);
		CPendingUnitRemovals.Queue(state, unit, EUnitRemoval.Script);
		Assert.DoesNotContain(CSaveUnitsToGo.Key, Written(writer => CSaveUnitsToGo.Write(writer, state)));

		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		ClausewitzNode save = ClausewitzParser.Parse(Written(writer => CSaveUnitsToGo.Write(writer, state)));
		CGameState loaded = State(out _);
		CSaveUnitsToGo.Read(loaded, save.Get(CSaveUnitsToGo.Key)!, new Dictionary<int, CUnit> { [40] = unit });

		Assert.Equal(new[] { 40 }, loaded.PendingUnitRemovals);
	}

	[Fact]
	public void A_unit_queued_to_go_goes_for_its_reason_after_a_load_and_one_with_none_said_by_a_script()
	{
		CGameState state = State(out _);
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		var fleet = new CUnit(EUnitKind.Navy, Ger) { Id = 40, Location = 1 };
		var taken = new CUnit(EUnitKind.Division, Ger) { Id = 41, Location = 1 };
		var units = new Dictionary<int, CUnit> { [40] = fleet, [41] = taken };
		CPendingUnitRemovals.Queue(state, fleet, EUnitRemoval.BaseLost);
		CPendingUnitRemovals.Queue(state, taken, EUnitRemoval.Script);

		ClausewitzNode save = ClausewitzParser.Parse(Written(writer => CSaveUnitsToGo.Write(writer, state)));
		CGameState loaded = State(out _);
		CSaveUnitsToGo.Read(loaded, save.Get(CSaveUnitsToGo.Key)!, units);
		Assert.Equal(new[] { 40, 41 }, loaded.PendingUnitRemovals);
		Assert.Equal((EUnitRemoval.BaseLost, EUnitRemoval.Script), (loaded.Playthrough.QueuedReason(40), loaded.Playthrough.QueuedReason(41)));
		// Writing it took nothing off the game's own queue.
		Assert.Equal(EUnitRemoval.BaseLost, state.Playthrough.QueuedReason(40));

		CGameState older = State(out _);
		CSaveUnitsToGo.Read(older, ClausewitzParser.Parse("openhoi_units_to_go={ 40 41 }").Get(CSaveUnitsToGo.Key)!, units);
		Assert.Equal(new[] { 40, 41 }, older.PendingUnitRemovals);
		Assert.Equal(EUnitRemoval.Script, older.Playthrough.QueuedReason(40));
	}

	[Fact]
	public void A_ship_lost_afloat_with_its_whole_fleet_is_marked_and_an_enhanced_save_keeps_the_mark()
	{
		CGameState state = State(out CCountry germany);
		CSubUnitType type = state.SubUnitTypes["destroyer"];
		int id = 50;
		foreach (EUnitRemoval reason in new[] { EUnitRemoval.NoRetreat, EUnitRemoval.BaseLost, EUnitRemoval.Annexed, EUnitRemoval.Script, EUnitRemoval.Disbanded })
		{
			var fleet = new CUnit(EUnitKind.Navy, Ger) { Id = id++, Location = 1 };
			fleet.SubUnits.Add(new CSubUnit(type) { Id = id++, Name = reason.ToString(), Strength = CFixedPoint.One, Unit = fleet });
			germany.Units.Add(fleet);
			CPendingUnitRemovals.Queue(state, fleet, reason);
		}
		CPendingUnitRemovals.Drain(state);
		Assert.Equal(new[] { "NoRetreat", "BaseLost" }, state.SunkShips.Where(sunk => sunk.Ship.LostWithFleet).Select(sunk => sunk.Ship.Name));
		Assert.Equal(5, state.SunkShips.Count);
		// The original's own save has no such key.
		Assert.DoesNotContain(CSaveUnitWriter.LostWithFleetKey, CSaveWriter.Write(state));

		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		ClausewitzNode ships = ClausewitzParser.Parse(CSaveWriter.Write(state)).Get("sunk_ships")!;
		var report = new CSaveReport();
		var reader = new CSaveUnitReader(state, new CSaveIds(), report);
		Assert.Equal(new[] { true, true, false, false, false }, ships.Children.Select(ship => reader.ReadSunkShip(ship, germany)!.LostWithFleet));
		Assert.Empty(report.UnreadKeys);
	}

	[Fact]
	public void What_was_lost_and_taken_while_the_clock_stood_is_still_to_be_told_after_a_load()
	{
		CGameState state = State(out _);
		state.LostThisHour.Add(new CUnitLoss("Bismarck (BB)", Ger, 1));
		state.LostThisHour.Add(new CUnitLoss("Tirpitz (BB)", Ger, 1));
		state.CapturedThisHour.Add(new CProvinceCapture(1, Ger, Pol));
		state.CapturedThisHour.Add(new CProvinceCapture(1, Pol, null));

		ClausewitzNode save = ClausewitzParser.Parse(CSaveWriter.Write(state));
		CGameState loaded = State(out _);
		CSaveHourEvents.Read(loaded, save.Get(CSaveHourEvents.Key)!, new CSaveReport());

		Assert.Equal(state.LostThisHour, loaded.LostThisHour);
		Assert.Equal(state.CapturedThisHour, loaded.CapturedThisHour);
	}

	[Fact]
	public void A_leader_brought_down_to_no_skill_stays_there_over_an_enhanced_load_alone()
	{
		CLeader Loaded(bool enhanced)
		{
			CGameState state = State(out CCountry germany);
			germany.ActiveLeaders.Add(new CLeader(8) { Skill = 0, StartingSkill = 1 });
			ClausewitzNode save = ClausewitzParser.Parse(Written(writer => CSaveLeaders.Write(writer, germany)));
			CGameState loaded = State(out CCountry again);
			if (enhanced)
			{
				loaded.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
			}
			var fresh = new CLeader(8) { Skill = 1, StartingSkill = 1, StartingExperience = 1500000, Experience = CLeaders.Floor(1) };
			loaded.Leaders[8] = fresh;
			CSaveLeaders.Read(loaded, again, save.Get("active_leaders")!, new CSaveReport());
			return fresh;
		}

		Assert.Equal((0, CFixed15.Zero), (Loaded(enhanced: true).Skill, Loaded(enhanced: true).Experience));
		// The original settles him as from his file after a load too.
		Assert.Equal(1, Loaded(enhanced: false).Skill);
	}

	[Fact]
	public void A_game_with_none_of_it_writes_none_of_it()
	{
		CGameState state = State(out CCountry germany);
		germany.ActiveLeaders.Add(new CLeader(8) { Rank = 1 });
		germany.Constructions.Add(new CConstruction(Ger) { Building = state.Buildings[0], Location = 1 });
		string text = CSaveWriter.Write(state);
		foreach (string key in new[] { CSaveDelayedEvents.Key, CSaveOpenEvents.Key, CSaveUnitsToGo.Key, CSaveHourEvents.Key, CSaveLeaders.TraitsTakenKey, CSaveLeaders.InactiveKey, CSaveLines.FixedCostKey, CSaveLines.FixedTimeKey })
		{
			Assert.DoesNotContain(key, text);
		}
	}

	private static string Written(System.Action<CSaveTextWriter> write)
	{
		var writer = new CSaveTextWriter();
		writer.OpenRoot();
		write(writer);
		return writer.Text;
	}
}
