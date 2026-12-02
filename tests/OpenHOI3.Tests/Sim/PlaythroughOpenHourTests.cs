using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The playthrough record's open hour (<c>docs/mechanics/playthrough.md</c>, section 5): what commands changed between two
/// hours - a war started, joined or made peace in, a unit renamed, made, moved, attached, given a leader, lent or
/// disbanded, a brigade moved - is told at the next hour by a game saved and loaded in between as by one played straight
/// on.
/// </summary>
public class PlaythroughOpenHourTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Ita = new("ITA");
	private static readonly CCountryTag Fra = new("FRA");
	private static readonly CCountryTag Eng = new("ENG");
	private static readonly CSubUnitType Infantry = new("infantry_brigade", EUnitBranch.Land);
	private static readonly CSubUnitType Cruiser = new("light_cruiser", EUnitBranch.Naval);

	/// <summary>
	/// Germany with two divisions, a corps with no leader and a fleet, a general free, Poland, Italy, France and England
	/// beside it, Germany at war with France and Italy with Poland, an hour played: the record begun, the two wars known.
	/// </summary>
	private static CGameState Game(bool recorded)
	{
		var state = new CGameState(new CDate(1939, 8, 31),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Danzig", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(3, "Baltic", isSea: true),
				new CProvince(4, "Roma", isSea: false) { Owner = Ita, Controller = Ita },
				new CProvince(5, "Paris", isSea: false) { Owner = Fra, Controller = Fra },
				new CProvince(6, "London", isSea: false) { Owner = Eng, Controller = Eng },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Capital = 4 },
				new CCountry { Tag = Fra, Name = "France", DefinitionFile = "", Capital = 5 },
				new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "", Capital = 6 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		Division(state, 1, 1);
		Division(state, 2, 1);
		var fleet = new CUnit(EUnitKind.Navy, Ger) { Id = 5, Location = 3, Name = "1. Flotte" };
		fleet.SubUnits.Add(new CSubUnit(Cruiser) { Id = 50, Unit = fleet, Name = "Emden" });
		state.Country(Ger)!.Units.Add(fleet);
		state.Country(Ger)!.Units.Add(new CUnit(EUnitKind.Corps, Ger) { Id = 4, Location = 1, Name = "I. Armeekorps" });
		state.Leaders[100] = new CLeader(100) { Country = Ger, Type = ELeaderType.Land, Rank = 2, Name = "von Rundstedt" };
		new CStartWarCommand(Ger, Fra).Execute(state);
		new CStartWarCommand(Ita, Pol).Execute(state);
		if (recorded)
		{
			state.Playthrough.Start(state);
			Hour(state);
		}
		else
		{
			state.AdvanceOneHour();
		}
		return state;
	}

	private static CUnit Division(CGameState state, int id, int location)
	{
		var unit = new CUnit(EUnitKind.Division, Ger) { Id = id, Location = location, Name = $"{id}. Infanterie-Division" };
		unit.SubUnits.Add(new CSubUnit(Infantry) { Id = id * 10, Unit = unit, Name = "Infanterie" });
		state.Country(Ger)!.Units.Add(unit);
		return unit;
	}

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>
	/// What the player does while the game is paused, by commands where there is one: war declared on Poland, a division
	/// renamed, the fleet disbanded, a division deployed, and a brigade moved from one division to the other.
	/// </summary>
	private static void BetweenHours(CGameState state)
	{
		foreach (CCommand command in new CCommand[] { new CStartWarCommand(Ger, Pol), new CRenameUnitCommand(Ger, 1, "Leibstandarte"), new CDisbandCommand(5) })
		{
			Assert.True(command.MayExecute(state));
			command.Execute(state);
		}
		Division(state, 3, 1);
		CUnit first = state.Country(Ger)!.Units.Single(unit => unit.Id == 1), second = state.Country(Ger)!.Units.Single(unit => unit.Id == 2);
		CSubUnit brigade = second.SubUnits[0];
		second.SubUnits.Remove(brigade);
		first.SubUnits.Add(brigade);
		brigade.Unit = first;
	}

	/// <summary>
	/// The known wars' sides and the units' places, higher units, leaders and owners changed while paused, by commands
	/// where there is one: Italy called into Germany's war on France and England into Italy's on Poland, then Italy's
	/// peace with Poland, which ends that war with England still on Poland's side; the second division put under the
	/// corps, the corps given its general, and the first division lent to Italy. No command moves a unit there and then,
	/// so the corps is set down in Danzig as an hour's move sets it.
	/// </summary>
	private static void SidesAndUnits(CGameState state)
	{
		long now = state.TotalHours;
		foreach (CCommand command in new CCommand[]
		{
			new COfferCommand(new COffer(EOfferKind.CallAlly, Ger, Ita, EOfferStage.Accepted, true, now) { Versus = Fra }),
			new COfferCommand(new COffer(EOfferKind.CallAlly, Pol, Eng, EOfferStage.Accepted, true, now) { Versus = Ita }),
			new COfferCommand(new COffer(EOfferKind.Peace, Ita, Pol, EOfferStage.Accepted, true, now)),
			new CAttachUnitCommand(Ger, 2, 4),
			new CAssignLeaderCommand(Ger, 4, 100),
			new CSendExpeditionCommand(Ger, 1, Ita),
		})
		{
			Assert.True(command.MayExecute(state));
			command.Execute(state);
		}
		state.Country(Ger)!.AllUnits().Single(unit => unit.Id == 4).Location = 2;
		Assert.Equal(new[] { Ger, Ita }, state.Wars[0].Attackers);
		Assert.Empty(state.Wars[1].Attackers);
		Assert.Equal(new[] { Pol, Eng }, state.Wars[1].Defenders);
	}

	/// <summary>The open hour in full, entry by entry: two alike are alike here.</summary>
	private static string Described(CPlaythroughOpenHour open) =>
		$"new {string.Join(" ", open.NewUnits)}; units {string.Join(" ", open.Units)}; told {string.Join(" ", open.RemovedTold)};"
		+ $" new brigades {string.Join(" ", open.NewBrigades)}; brigades {string.Join(" ", open.Brigades)}; wars {open.Wars};"
		+ $" sides {string.Join(" ", open.WarSides.Select(w => $"({w.War} {w.Ended} [{string.Join(",", w.Attackers)}] [{string.Join(",", w.Defenders)}])"))};"
		+ $" sunk {open.UnseenSunk}";

	/// <summary>Every row of every table, its texts as texts: two records alike are alike here, whatever numbers their texts were given.</summary>
	private static List<string> Rows(CGameState state)
	{
		var rows = new List<string>();
		foreach (CPlaythroughTable table in state.Playthrough.Tables)
		{
			for (int row = 0; row < table.Count; row++)
			{
				rows.Add(table.Name + " " + table.Hours[row] + ": " + string.Join(",", Enumerable.Range(0, table.Columns.Length)
					.Select(c => table.IsText[c] ? state.Playthrough.Texts.Text(table[row, c]) : table[row, c].ToString())));
			}
		}
		return rows;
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

	[Fact]
	public void What_commands_changed_between_hours_is_told_at_the_next_hour_after_a_load_as_without_one()
	{
		CGameState straight = Game(recorded: true);
		BetweenHours(straight);
		string save = Save(straight);
		CGameState loaded = Load(save, BetweenHours);
		long paused = straight.TotalHours;

		Hour(straight);
		Hour(loaded);

		List<string> told = Rows(straight);
		// The straight game told them all - the disbanding as it happened, the rest at the hour - and nothing gone unexplained.
		foreach (string table in new[] { "war_started", "war_side", "unit_renamed", "unit_created", "brigade_created", "brigade_moved", "ship_sunk" })
		{
			Assert.Contains(told, row => row.StartsWith($"{table} {paused + 1}:", StringComparison.Ordinal));
		}
		Assert.Contains(told, row => row.StartsWith($"unit_removed {paused}: 5,GER,3,{(int)EUnitRemoval.Disbanded}", StringComparison.Ordinal));
		Assert.Single(told, row => row.StartsWith("unit_removed", StringComparison.Ordinal));
		Assert.Equal(told, Rows(loaded));

		// And the hour after is alike too: nothing told twice.
		Hour(straight);
		Hour(loaded);
		Assert.Equal(Rows(straight), Rows(loaded));
	}

	[Fact]
	public void A_save_made_on_the_hour_keeps_no_open_hour_and_one_without_it_loads_as_before()
	{
		CGameState straight = Game(recorded: true);
		string save = Save(straight);
		Assert.DoesNotContain("open_hour", save, StringComparison.Ordinal);

		// A save from before the open hour was kept, or made on the hour: the loaded game is the hour's baseline.
		CGameState loaded = Load(save, _ => { });
		Hour(straight);
		Hour(loaded);
		Assert.Equal(Rows(straight), Rows(loaded));
	}

	[Fact]
	public void The_open_hour_is_written_again_the_same_after_a_load()
	{
		CGameState straight = Game(recorded: true);
		BetweenHours(straight);
		string save = Save(straight);
		Assert.Contains("open_hour", save, StringComparison.Ordinal);
		CGameState loaded = Load(save, BetweenHours);
		Assert.Equal(save, Save(loaded));
	}

	[Fact]
	public void A_known_war_s_sides_and_end_and_a_unit_s_place_higher_unit_leader_and_owner_changed_between_hours_are_told_after_a_load_as_without_one()
	{
		CGameState straight = Game(recorded: true);
		SidesAndUnits(straight);
		CPlaythroughOpenHour open = straight.Playthrough.OpenHour(straight);
		// Both known wars as the last hour saw them: the first going on, the second over by the peace, England's joining unseen.
		Assert.Equal("(1 False [GER] [FRA]) (2 True [] [POL])",
			string.Join(" ", open.WarSides.Select(w => $"({w.War} {w.Ended} [{string.Join(",", w.Attackers)}] [{string.Join(",", w.Defenders)}])")));
		Assert.Equal(new[] { 1, 2, 4 }, open.Units.Select(u => u.Unit).OrderBy(u => u));
		string save = Save(straight);
		CGameState loaded = Load(save, SidesAndUnits);
		Assert.Equal(Described(open), Described(loaded.Playthrough.OpenHour(loaded)));
		Assert.Equal(save, Save(loaded));
		long paused = straight.TotalHours;

		Hour(straight);
		Hour(loaded);

		List<string> told = Rows(straight);
		// Italy's leaving and the war's end told as the peace was made; the rest at the hour.
		Assert.Contains(told, row => row.StartsWith($"war_side {paused}: 2,ITA,1,0,", StringComparison.Ordinal));
		Assert.Contains(told, row => row.StartsWith($"war_ended {paused}: 2,", StringComparison.Ordinal));
		Assert.Contains(told, row => row.StartsWith($"war_side {paused + 1}: 1,ITA,1,1,", StringComparison.Ordinal));
		Assert.Contains(told, row => row.StartsWith($"war_side {paused + 1}: 2,ENG,0,1,", StringComparison.Ordinal));
		Assert.Contains(told, row => row.StartsWith($"unit_moved {paused + 1}: 4,2", StringComparison.Ordinal));
		Assert.Contains(told, row => row.StartsWith($"unit_parent {paused + 1}: 2,0,4", StringComparison.Ordinal));
		Assert.Contains(told, row => row.StartsWith($"unit_leader {paused + 1}: 4,0,100", StringComparison.Ordinal));
		Assert.Contains(told, row => row.StartsWith($"unit_owner {paused + 1}: 1,GER,ITA", StringComparison.Ordinal));
		Assert.Equal(told, Rows(loaded));

		Hour(straight);
		Hour(loaded);
		Assert.Equal(Rows(straight), Rows(loaded));
	}

	[Fact]
	public void A_name_holding_quotes_and_backslashes_is_kept_in_the_open_hour_and_shifts_nothing_after_it()
	{
		const string named = "Die \"Graue\" \\ Division \\";
		// Named so at the last hour, and renamed while paused, with the second division moved after it in the list.
		void Before(CGameState state) => new CRenameUnitCommand(Ger, 1, named).Execute(state);
		void Paused(CGameState state)
		{
			new CRenameUnitCommand(Ger, 1, "Leibstandarte").Execute(state);
			state.Country(Ger)!.Units.Single(unit => unit.Id == 2).Location = 2;
		}
		CGameState straight = Game(recorded: true);
		Before(straight);
		Hour(straight);
		Paused(straight);
		CPlaythroughOpenHour open = straight.Playthrough.OpenHour(straight);
		Assert.Equal(named, open.Units.Single(unit => unit.Unit == 1).Name);
		string save = Save(straight);
		CGameState loaded = Load(save, state =>
		{
			Before(state);
			state.AdvanceOneHour();
			Paused(state);
		});
		Assert.Equal(Described(open), Described(loaded.Playthrough.OpenHour(loaded)));
		Assert.Equal(save, Save(loaded));

		long paused = straight.TotalHours;
		Hour(straight);
		Hour(loaded);
		Assert.Contains(Rows(straight), row => row == $"unit_renamed {paused}: 1,{named}");
		Assert.Contains(Rows(straight), row => row == $"unit_renamed {paused + 1}: 1,Leibstandarte");
		Assert.Contains(Rows(straight), row => row == $"unit_moved {paused + 1}: 2,2");
		Assert.Equal(Rows(straight), Rows(loaded));
	}
}
