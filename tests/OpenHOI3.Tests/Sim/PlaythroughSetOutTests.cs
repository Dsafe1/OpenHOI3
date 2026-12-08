using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A land unit setting out (<c>unit_set_out</c>, <c>docs/mechanics/playthrough.md</c>, sections 2, 3 and 5; 2026-12-08):
/// a row where its heading - the first province of its path - changes in an hour it arrived nowhere, none where a march
/// goes straight on from an arrival, which <c>unit_moved</c> tells; a fleet's and an air unit's none; and a heading
/// changed between hours and saved told at the next hour after a load as without one.
/// </summary>
public class PlaythroughSetOutTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CSubUnitType Infantry = new("infantry_brigade", EUnitBranch.Land);
	private static readonly CSubUnitType Cruiser = new("light_cruiser", EUnitBranch.Naval);

	/// <summary>Four German provinces in a row and a sea, a division in the first and a fleet at sea; the record begun.</summary>
	private static CGameState Game(bool recorded = true)
	{
		var state = new CGameState(new CDate(1940, 6, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Potsdam", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(3, "Magdeburg", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(4, "Hanover", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(5, "Baltic", isSea: true),
			},
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		Unit(state, EUnitKind.Division, 1, 1, Infantry);
		Unit(state, EUnitKind.Navy, 2, 5, Cruiser);
		if (recorded)
		{
			state.Playthrough.Start(state);
			Hour(state);
		}
		return state;
	}

	private static CUnit Unit(CGameState state, EUnitKind kind, int id, int location, CSubUnitType type)
	{
		var unit = new CUnit(kind, Ger) { Id = id, Location = location, Name = $"Unit {id}" };
		unit.SubUnits.Add(new CSubUnit(type) { Id = id * 10, Unit = unit, Name = $"Part {id * 10}", Strength = new CFixedPoint(10000) });
		state.Country(Ger)!.Units.Add(unit);
		return unit;
	}

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(country => country.Units).Single(unit => unit.Id == id);

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	private static void Order(CUnit unit, params int[] path)
	{
		unit.Path.Clear();
		unit.Path.AddRange(path);
	}

	/// <summary>A table's rows as (hours after the record's first look, unit, province).</summary>
	private static List<(long Hour, int Unit, int Province)> Told(CGameState state, string table, long first)
	{
		CPlaythroughTable rows = state.Playthrough.TableNamed(table)!;
		return Enumerable.Range(0, rows.Count).Select(row => (rows.Hours[row] - first, rows[row, 0], rows[row, 1])).ToList();
	}

	private static string Save(CGameState state)
	{
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		return writer.Text;
	}

	/// <summary>The save read into a game made as the save's, as the loader reads it: forgotten, read, and the record started.</summary>
	private static CGameState Load(string save, Action<CGameState> asSaved)
	{
		CGameState loaded = Game(recorded: false);
		asSaved(loaded);
		loaded.Playthrough.Clear();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(save).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		loaded.Playthrough.Start(loaded);
		return loaded;
	}

	private static List<string> Rows(CGameState state)
	{
		var rows = new List<string>();
		foreach (CPlaythroughTable table in state.Playthrough.Tables)
		{
			for (int row = 0; row < table.Count; row++)
			{
				rows.Add($"{table.Name} {table.Hours[row]}: " + string.Join(",", Enumerable.Range(0, table.Columns.Length)
					.Select(c => table.IsText[c] ? state.Playthrough.Texts.Text(table[row, c]) : table[row, c].ToString())));
			}
		}
		return rows;
	}

	[Fact]
	public void A_land_unit_is_told_setting_out_and_stopping_where_it_arrived_nowhere_and_not_marching_on_from_an_arrival()
	{
		CGameState state = Game();
		long first = state.TotalHours;
		CUnit division = U(state, 1), fleet = U(state, 2);

		// Hour 1: ordered to Magdeburg by Potsdam - sets out for Potsdam.
		Order(division, 2, 3);
		Order(fleet, 5);
		Hour(state);
		// Hour 2: still marching - nothing.
		Hour(state);
		// Hour 3: arrives in Potsdam and marches straight on to Magdeburg - unit_moved alone.
		division.Location = 2;
		Order(division, 3);
		Hour(state);
		// Hour 4: turned round for Berlin on the way - sets out again, from Potsdam.
		Order(division, 1);
		Hour(state);
		// Hour 5: ordered to stop - 0.
		Order(division);
		Hour(state);
		// Hour 6: arrives where its last order led and stops there in the one hour - unit_moved alone.
		Order(division, 4);
		Hour(state);
		division.Location = 4;
		Order(division);
		Hour(state);

		Assert.Equal(new[] { (1L, 1, 2), (4L, 1, 1), (5L, 1, 0), (6L, 1, 4) }, Told(state, "unit_set_out", first));
		Assert.Equal(new[] { (3L, 1, 2), (7L, 1, 4) }, Told(state, "unit_moved", first));
	}

	[Fact]
	public void A_land_unit_made_with_a_heading_is_told_setting_out_as_made()
	{
		CGameState state = Game();
		long first = state.TotalHours;
		CUnit made = Unit(state, EUnitKind.Division, 3, 2, Infantry);
		Order(made, 3);
		Unit(state, EUnitKind.Division, 4, 2, Infantry);
		Hour(state);

		Assert.Equal(new[] { (1L, 3, 3) }, Told(state, "unit_set_out", first));
	}

	[Fact]
	public void A_heading_changed_between_hours_and_saved_is_told_at_the_next_hour_after_a_load_as_without_one()
	{
		static void Before(CGameState state) => Order(U(state, 1), 2, 3);
		static void Between(CGameState state) => Order(U(state, 1), 4);
		CGameState straight = Game();
		Before(straight);
		Hour(straight);
		Between(straight);
		string save = Save(straight);
		Assert.Contains("headings=", save, StringComparison.Ordinal);
		CGameState loaded = Load(save, state =>
		{
			state.AdvanceOneHour();
			state.AdvanceOneHour();
			Between(state);
		});
		Assert.Equal(save, Save(loaded));

		Hour(straight);
		Hour(loaded);

		Assert.Contains(Rows(straight), row => row.StartsWith($"unit_set_out {straight.TotalHours}: 1,4", StringComparison.Ordinal));
		Assert.Equal(Rows(straight), Rows(loaded));

		// The control: the same save without its headings, as an engine from before wrote it - the loaded game's heading is
		// taken, and the turn made while paused is lost.
		int from = save.IndexOf("headings=", StringComparison.Ordinal);
		int to = save.IndexOf('}', from) + 1;
		CGameState older = Load(save[..from] + save[to..], state =>
		{
			state.AdvanceOneHour();
			state.AdvanceOneHour();
			Between(state);
		});
		Hour(older);
		Assert.DoesNotContain(Rows(older), row => row.StartsWith($"unit_set_out {older.TotalHours}:", StringComparison.Ordinal));
		Assert.Equal(Rows(straight).Count - 1, Rows(older).Count);
	}

	[Fact]
	public void A_save_whose_open_hour_keeps_no_heading_takes_the_loaded_games_and_tells_no_set_out()
	{
		// As an older save, or one whose headings are as they were at the last hour: the loaded game's are the baseline.
		CGameState straight = Game();
		Order(U(straight, 1), 2, 3);
		Hour(straight);
		string save = Save(straight);
		Assert.DoesNotContain("headings=", save, StringComparison.Ordinal);
		CGameState loaded = Load(save, state =>
		{
			state.AdvanceOneHour();
			state.AdvanceOneHour();
			Order(U(state, 1), 2, 3);
		});
		int before = loaded.Playthrough.TableNamed("unit_set_out")!.Count;

		Hour(straight);
		Hour(loaded);

		Assert.Equal(before, loaded.Playthrough.TableNamed("unit_set_out")!.Count);
		Assert.Equal(Rows(straight), Rows(loaded));
	}
}
