using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The record's month of replacements (<c>country_reinforced</c>) and every brigade's end (<c>brigade_removed</c>),
/// <c>docs/mechanics/playthrough.md</c>, sections 2, 3 and 5: told from the reinforcement pass, the production queue and
/// where a brigade leaves the game, written and saved and loaded - a month saved half way writes the whole of it.
/// </summary>
public class PlaythroughReinforcedTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static CSubUnitType Infantry()
	{
		var type = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(30));
		type.Stats.Values.Set(CSubUnitStats.BuildCostIc, CFixedPoint.Parse("2.33"));
		type.Stats.Values.Set(CSubUnitStats.BuildCostManpower, CFixedPoint.Parse("3.33"));
		type.Stats.Values.Set(CSubUnitStats.RepairCostMultiplier, CFixedPoint.Parse("0.05"));
		return type;
	}

	private static CGameState State(bool enhanced = true, Dictionary<string, CSubUnitType>? types = null)
	{
		var country = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 };
		country.Manpower = CFixedPoint.FromInt(500);
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Potsdam", isSea: false) { Owner = Ger, Controller = Ger },
			},
			new[] { country })
		{
			SubUnitTypes = types ?? new Dictionary<string, CSubUnitType>(),
		};
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		return state;
	}

	private static CUnit Division(CGameState state, int id, string strength = "30", EUnitKind kind = EUnitKind.Division)
	{
		var unit = new CUnit(kind, Ger) { Id = id, Location = 1, Base = 1, Name = $"{id}. Infanterie-Division" };
		var brigade = new CSubUnit(Infantry()) { Id = id * 10, Unit = unit, Name = "Infanterie", Strength = CFixedPoint.Parse(strength) };
		unit.SubUnits.Add(brigade);
		state.Country(Ger)!.Units.Add(unit);
		return unit;
	}

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	private static void ToNextMonth(CGameState state)
	{
		int month = state.Date.Month;
		while (state.Date.Month == month)
		{
			Hour(state);
		}
	}

	private static CPlaythroughTable Table(CGameState state, string name) => state.Playthrough.TableNamed(name)!;

	private static List<int[]> RowsOf(CPlaythroughTable table) =>
		Enumerable.Range(0, table.Count).Select(row => new[] { (int)table.Hours[row] }.Concat(Enumerable.Range(0, table.Columns.Length).Select(c => table[row, c])).ToArray()).ToList();

	private static CGameState Load(string text, CGameState into)
	{
		into.Playthrough.Clear();
		var report = new CSaveReport();
		CSavePlaythrough.Read(into, ClausewitzParser.Parse(text).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		into.Playthrough.Start(into);
		return into;
	}

	private static string Save(CGameState state)
	{
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		return writer.Text;
	}

	[Fact]
	public void A_days_reinforcement_is_tallied_as_the_game_counts_its_manpower_and_written_at_the_months_turn()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		CUnit unit = Division(state, 1, strength: "20");
		state.Playthrough.Start(state);

		// The look ahead a loaded game's entry runs spends nothing and tallies nothing.
		CReinforcement.Run(state, germany, CFixedPoint.Zero, apply: false);
		Assert.Empty(state.Playthrough.OpenReinforced());

		long before = unit.SubUnits[0].Strength.Raw;
		CReinforcement.Run(state, germany, CFixedPoint.FromInt(10), apply: true);
		long gained = unit.SubUnits[0].Strength.Raw - before;
		Assert.True(gained > 0);
		var open = state.Playthrough.OpenReinforced().Single();
		Assert.Equal(("GER", (int)EUnitKind.Division, gained), (open.Country, open.Kind, open.Strength));
		Assert.Equal(germany.ReinforcementManpowerUsed.Raw, open.Manpower);
		Assert.True(open.Manpower > 0);

		ToNextMonth(state);
		CPlaythroughTable reinforced = Table(state, "country_reinforced");
		Assert.Equal(1, reinforced.Count);
		Assert.Equal(gained, reinforced[0, reinforced.ColumnOf("strength")]);
		Assert.Equal(open.Manpower, reinforced[0, reinforced.ColumnOf("manpower")]);
		Assert.Equal(0, reinforced[0, reinforced.ColumnOf("delivered")]);
		Assert.Equal("GER", state.Playthrough.Texts.Text(reinforced[0, reinforced.ColumnOf("country")]));
		Assert.Empty(state.Playthrough.OpenReinforced());

		// A month with nothing put back still has its row for a country holding land: nought, not a month unrecorded.
		ToNextMonth(state);
		Assert.Equal(2, reinforced.Count);
		Assert.Equal(new[] { (int)EUnitKind.Division, 0, 0, 0 },
			new[] { "kind", "strength", "manpower", "delivered" }.Select(c => reinforced[1, reinforced.ColumnOf(c)]));
	}

	[Fact]
	public void Units_delivered_are_counted_by_their_strength_and_an_upgrades_brigade_is_not()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		state.Playthrough.Start(state);
		var fresh = new CUnit(EUnitKind.Division, Ger) { Id = 5 };
		fresh.SubUnits.Add(new CSubUnit(Infantry()) { Id = 51, Unit = fresh, Strength = CFixedPoint.FromInt(15) });
		fresh.SubUnits.Add(new CSubUnit(Infantry()) { Id = 52, Unit = fresh, Strength = CFixedPoint.FromInt(30) });
		state.Playthrough.Produced(state, germany, fresh);
		var rebuilt = new CUnit(EUnitKind.Division, Ger) { Id = 6 };
		rebuilt.SubUnits.Add(new CSubUnit(Infantry()) { Id = 61, Unit = rebuilt, Strength = CFixedPoint.FromInt(30) });
		state.Playthrough.Produced(state, germany, rebuilt, upgrade: true);

		Assert.Equal(3, Table(state, "produced").Count);
		var open = state.Playthrough.OpenReinforced().Single();
		Assert.Equal((0L, 0L, 45000L), (open.Strength, open.Manpower, open.Delivered));
	}

	[Fact]
	public void A_month_saved_half_way_writes_the_whole_of_it_after_a_load_as_without_one()
	{
		CGameState Game()
		{
			CGameState state = State();
			Division(state, 1, strength: "10");
			Division(state, 2, kind: EUnitKind.Air);
			state.Playthrough.Start(state);
			return state;
		}
		void Day(CGameState state)
		{
			CReinforcement.Run(state, state.Country(Ger)!, CFixedPoint.FromInt(10), apply: true);
			state.Playthrough.Reinforced(state, state.Country(Ger)!, state.Country(Ger)!.Units[1], 700, 3);
			for (int hour = 0; hour < 24; hour++)
			{
				Hour(state);
			}
		}

		CGameState straight = Game();
		for (int day = 0; day < 10; day++)
		{
			Day(straight);
		}
		string text = Save(straight);
		Assert.Contains("reinforced=yes", text);
		Assert.Contains("open_reinforced=", text);

		CGameState loaded = Game();
		for (int hour = 0; hour < 240; hour++)
		{
			loaded.AdvanceOneHour();
		}
		loaded.Country(Ger)!.Units[0].SubUnits[0].Strength = straight.Country(Ger)!.Units[0].SubUnits[0].Strength;
		loaded.Country(Ger)!.Manpower = straight.Country(Ger)!.Manpower;
		Load(text, loaded);
		// Saved again at once, the open part is the same, word for word.
		Assert.Equal(text, Save(loaded));

		foreach (CGameState game in new[] { straight, loaded })
		{
			while (game.Date.Month == 1)
			{
				Day(game);
			}
		}
		Assert.Equal(RowsOf(Table(straight, "country_reinforced")), RowsOf(Table(loaded, "country_reinforced")));
		CPlaythroughTable rows = Table(straight, "country_reinforced");
		// A row each for the divisions and the air units, the air's tally its 31 days of 700.
		Assert.Equal(2, rows.Count);
		Assert.Equal(31 * 700, rows[1, rows.ColumnOf("strength")]);
		Assert.Equal((int)EUnitKind.Air, rows[1, rows.ColumnOf("kind")]);
	}

	[Fact]
	public void A_save_from_before_the_tally_writes_no_part_of_the_month_it_was_loaded_in_and_every_month_after()
	{
		CGameState state = State();
		Division(state, 1, strength: "10");
		state.Playthrough.Start(state);
		Hour(state);
		// A save written before the tally was kept: no reinforced key in its block.
		string text = string.Join("\n", Save(state).Split('\n').Where(line => line.Trim() != "reinforced=yes"));
		Assert.DoesNotContain("reinforced=", text);

		CGameState loaded = State();
		Division(loaded, 1, strength: "10");
		loaded.AdvanceOneHour();
		Load(text, loaded);
		Assert.True(loaded.Playthrough.ReinforcedPartial);
		Assert.Contains("reinforced=partial", Save(loaded));
		loaded.Playthrough.Reinforced(loaded, loaded.Country(Ger)!, loaded.Country(Ger)!.Units[0], 500, 5);
		ToNextMonth(loaded);
		Assert.Equal(0, Table(loaded, "country_reinforced").Count);
		Assert.False(loaded.Playthrough.ReinforcedPartial);

		loaded.Playthrough.Reinforced(loaded, loaded.Country(Ger)!, loaded.Country(Ger)!.Units[0], 500, 5);
		ToNextMonth(loaded);
		CPlaythroughTable rows = Table(loaded, "country_reinforced");
		Assert.Equal(1, rows.Count);
		Assert.Equal(500, rows[0, rows.ColumnOf("strength")]);
	}

	[Fact]
	public void A_faithful_game_tallies_nothing()
	{
		CGameState state = State(enhanced: false);
		CUnit unit = Division(state, 1, strength: "20");
		state.Playthrough.Start(state);
		CReinforcement.Run(state, state.Country(Ger)!, CFixedPoint.FromInt(10), apply: true);
		CCombatRetreat.RemoveFromGame(state, unit, EUnitRemoval.Shattered);
		ToNextMonth(state);
		Assert.Equal(0, state.Playthrough.Rows);
		Assert.Empty(state.Playthrough.OpenReinforced());
	}

	// ---- brigade_removed ---------------------------------------------------------------------------------------------

	[Fact]
	public void A_brigade_gone_with_its_unit_is_told_with_its_reason_and_a_fleets_ships_are_left_to_ship_sunk()
	{
		CGameState state = State();
		CUnit division = Division(state, 1);
		division.SubUnits.Add(new CSubUnit(Infantry()) { Id = 11, Unit = division, Name = "Artillerie" });
		var fleet = new CUnit(EUnitKind.Navy, Ger) { Id = 3, Location = 1, Name = "Flotte" };
		fleet.SubUnits.Add(new CSubUnit(new CSubUnitType("destroyer", EUnitBranch.Naval)) { Id = 31, Unit = fleet, Name = "Z1" });
		state.Country(Ger)!.Units.Add(fleet);
		state.Playthrough.Start(state);
		Hour(state);

		CCombatRetreat.RemoveFromGame(state, division, EUnitRemoval.NoRetreat);
		CCombatRetreat.RemoveFromGame(state, fleet, EUnitRemoval.Sunk);
		Hour(state);
		Hour(state);

		CPlaythroughTable removed = Table(state, "brigade_removed");
		Assert.Equal(new[] { 10, 11 }, Enumerable.Range(0, removed.Count).Select(row => removed[row, removed.ColumnOf("brigade")]));
		Assert.All(Enumerable.Range(0, removed.Count), row =>
		{
			Assert.Equal(1, removed[row, removed.ColumnOf("unit")]);
			Assert.Equal((int)EUnitRemoval.NoRetreat, removed[row, removed.ColumnOf("reason")]);
		});
		Assert.Equal(1, Table(state, "ship_sunk").Count);
	}

	[Fact]
	public void A_brigade_taken_out_of_a_unit_that_stays_is_told_why_and_one_gone_untold_at_the_hours_look()
	{
		CGameState state = State();
		CUnit unit = Division(state, 1);
		var second = new CSubUnit(Infantry()) { Id = 11, Unit = unit, Name = "Partisanen" };
		var third = new CSubUnit(Infantry()) { Id = 12, Unit = unit, Name = "Pioniere" };
		unit.SubUnits.Add(second);
		unit.SubUnits.Add(third);
		state.Playthrough.Start(state);
		Hour(state);

		CRemoveBrigade.Run(state, state.Country(Ger), "Partisanen");
		// Taken out with nothing told: the hour's look finds it gone.
		unit.SubUnits.Remove(third);
		Hour(state);
		Hour(state);

		CPlaythroughTable removed = Table(state, "brigade_removed");
		Assert.Equal(2, removed.Count);
		Assert.Equal((11, (int)EUnitRemoval.Script), (removed[0, removed.ColumnOf("brigade")], removed[0, removed.ColumnOf("reason")]));
		Assert.Equal((12, (int)EUnitRemoval.Unknown), (removed[1, removed.ColumnOf("brigade")], removed[1, removed.ColumnOf("reason")]));
		Assert.Equal(1, Table(state, "unit_created").Count);
		Assert.Equal(0, Table(state, "unit_removed").Count);
	}

	[Fact]
	public void A_brigade_upgraded_leaves_with_its_reason()
	{
		CGameState state = State(types: new Dictionary<string, CSubUnitType> { ["motorized_brigade"] = new("motorized_brigade", EUnitBranch.Land) });
		CUnit unit = Division(state, 1);
		unit.SubUnits.Add(new CSubUnit(Infantry()) { Id = 11, Unit = unit, Name = "Infanterie 2" });
		state.Playthrough.Start(state);
		Hour(state);

		new CUpgradeRegimentCommand(Ger, 11, "motorized_brigade").Execute(state);
		Hour(state);

		CPlaythroughTable removed = Table(state, "brigade_removed");
		Assert.Equal(1, removed.Count);
		Assert.Equal((11, 1, (int)EUnitRemoval.Upgraded),
			(removed[0, removed.ColumnOf("brigade")], removed[0, removed.ColumnOf("unit")], removed[0, removed.ColumnOf("reason")]));
	}

	[Fact]
	public void A_brigade_told_gone_between_hours_is_not_told_again_after_a_save_and_load()
	{
		CGameState Game()
		{
			CGameState state = State();
			CUnit unit = Division(state, 1);
			unit.SubUnits.Add(new CSubUnit(Infantry()) { Id = 11, Unit = unit, Name = "Partisanen" });
			state.Playthrough.Start(state);
			Hour(state);
			CRemoveBrigade.Run(state, state.Country(Ger), "Partisanen");
			return state;
		}
		CGameState straight = Game();
		string text = Save(straight);
		Assert.Contains("removed_brigades_told=", text);

		CGameState loaded = State();
		CUnit unit = Division(loaded, 1);
		loaded.AdvanceOneHour();
		Load(text, loaded);
		foreach (CGameState game in new[] { straight, loaded })
		{
			Hour(game);
			Hour(game);
		}
		Assert.Equal(RowsOf(Table(straight, "brigade_removed")), RowsOf(Table(loaded, "brigade_removed")));
		Assert.Equal(1, Table(loaded, "brigade_removed").Count);
	}
}
