using System;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The record's capitals, commanders' countries and the start's technology (<c>docs/mechanics/playthrough.md</c>, section
/// 3, 4 December 2026): <c>capital_moved</c> - each capital as the record begins to keep them, then each move at the day's
/// turn after it; <c>leader_country</c>, a commander's change of country; and <c>technology_start</c>, every level held as
/// the record begins. Each written, saved within a day and loaded to tell at the turn what it would have unsaved.
/// </summary>
public class PlaythroughCapitalsTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Fra = new("FRA");

	private static CGameState State()
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Paris", isSea: false) { Owner = Fra, Controller = Fra },
				new CProvince(3, "Vichy", isSea: false) { Owner = Fra, Controller = Fra },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Fra, Name = "France", DefinitionFile = "", Capital = 2 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Country(Ger)!.TechnologyLevels["tank"] = 2;
		state.Country(Ger)!.TechnologyLevels["radar"] = 0;
		state.Country(Fra)!.TechnologyLevels["radar"] = 1;
		state.Leaders[7] = new CLeader(7) { Country = Ger, Name = "Rommel" };
		return state;
	}

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	private static void ToMidnight(CGameState state)
	{
		int day = state.Date.Day;
		while (state.Date.Day == day)
		{
			Hour(state);
		}
	}

	private static CPlaythroughTable T(CGameState state, string name) => state.Playthrough.TableNamed(name)!;

	private static string Text(CGameState state, int number) => state.Playthrough.Texts.Text(number);

	[Fact]
	public void The_record_begins_with_every_capital_and_every_level_held()
	{
		CGameState state = State();
		state.Playthrough.Start(state);

		CPlaythroughTable capitals = T(state, "capital_moved");
		Assert.Equal(new[] { "country", "from", "to" }, capitals.Columns);
		Assert.Equal(2, capitals.Count);
		Assert.Equal(("GER", 1, 1), (Text(state, capitals[0, 0]), capitals[0, 1], capitals[0, 2]));
		Assert.Equal(("FRA", 2, 2), (Text(state, capitals[1, 0]), capitals[1, 1], capitals[1, 2]));

		// Only levels held, none of nought.
		CPlaythroughTable start = T(state, "technology_start");
		var rows = Enumerable.Range(0, start.Count).Select(row => (Text(state, start[row, 0]), Text(state, start[row, 1]), start[row, 2])).ToList();
		Assert.Equal(new[] { ("GER", "tank", 2), ("FRA", "radar", 1) }, rows);
	}

	[Fact]
	public void A_capital_moved_is_told_at_the_days_turn_with_where_it_was()
	{
		CGameState state = State();
		state.Playthrough.Start(state);
		Hour(state);
		state.Country(Fra)!.DeclareCapital(3);
		ToMidnight(state);
		ToMidnight(state);

		CPlaythroughTable capitals = T(state, "capital_moved");
		Assert.Equal(3, capitals.Count);
		Assert.Equal(("FRA", 2, 3), (Text(state, capitals[2, 0]), capitals[2, 1], capitals[2, 2]));
		Assert.Equal(new CDate(1936, 1, 2).DayNumber * (long)CGameState.HoursPerDay, capitals.Hours[2]);
	}

	[Fact]
	public void A_capital_moved_and_a_commander_gone_over_within_a_day_saved_are_told_at_the_turn_after_a_load_as_without_one()
	{
		CGameState straight = State();
		straight.Playthrough.Start(straight);
		for (int hour = 0; hour < 5; hour++)
		{
			Hour(straight);
		}
		straight.Country(Fra)!.DeclareCapital(3);
		straight.Leaders[7].Country = Fra;
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, straight);
		Assert.Contains("open_leader_countries=", writer.Text);
		Assert.Contains("\" capital\"", writer.Text);

		CGameState loaded = State();
		for (int hour = 0; hour < 5; hour++)
		{
			loaded.AdvanceOneHour();
		}
		loaded.Country(Fra)!.DeclareCapital(3);
		loaded.Leaders[7].Country = Fra;
		loaded.Playthrough.Clear();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(writer.Text).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		loaded.Playthrough.Start(loaded);

		foreach (CGameState game in new[] { straight, loaded })
		{
			ToMidnight(game);
			CPlaythroughTable capitals = T(game, "capital_moved");
			// The two as the record began, no third written by the load, and the move.
			Assert.Equal(3, capitals.Count);
			Assert.Equal(("FRA", 2, 3), (Text(game, capitals[2, 0]), capitals[2, 1], capitals[2, 2]));
			CPlaythroughTable leaders = T(game, "leader_country");
			Assert.Equal(new[] { "leader", "from", "to" }, leaders.Columns);
			Assert.Equal(1, leaders.Count);
			Assert.Equal((7, "GER", "FRA"), (leaders[0, 0], Text(game, leaders[0, 1]), Text(game, leaders[0, 2])));
			Assert.Equal(2, T(game, "technology_start").Count);
		}
		Assert.Equal(T(straight, "capital_moved").Hours[2], T(loaded, "capital_moved").Hours[2]);
		Assert.Equal(T(straight, "leader_country").Hours[0], T(loaded, "leader_country").Hours[0]);
	}

	[Fact]
	public void A_save_from_before_capitals_were_kept_begins_keeping_them_as_it_is_loaded_and_writes_no_start_levels()
	{
		CGameState older = State();
		older.Playthrough.Start(older);
		Hour(older);
		// A save written before: the record's rows, but none of capitals or of the start's levels.
		T(older, "capital_moved").Clear();
		T(older, "technology_start").Clear();
		T(older, "decision").Add(older.TotalHours, older.Playthrough.Texts.Of("GER"), older.Playthrough.Texts.Of("rhineland"));
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, older);

		CGameState loaded = State();
		loaded.AdvanceOneHour();
		loaded.Playthrough.Clear();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(writer.Text).Children.Single(node => node.Key == CSavePlaythrough.Key), new CSaveReport());
		loaded.Playthrough.Start(loaded);

		CPlaythroughTable capitals = T(loaded, "capital_moved");
		Assert.Equal(2, capitals.Count);
		Assert.Equal(loaded.TotalHours, capitals.Hours[0]);
		Assert.Equal(0, T(loaded, "technology_start").Count);
	}
}
