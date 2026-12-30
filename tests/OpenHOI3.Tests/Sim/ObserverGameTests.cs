using System;
using System.Collections.Generic;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Observer;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A game nobody plays and somebody watches (<c>docs/mechanics/observer.md</c>): nothing ordered from outside, a save given
/// up by its player, and one taken up again by a player.
/// </summary>
public class ObserverGameTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Bol = new("BOL");
	private static readonly KeyValuePair<int, string>[] Answers = { new(50163, "Hard Soviets") };

	private static CGameState State()
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger, SeaIndex = -1 },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol, SeaIndex = -1 },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", ActingCapital = 1, TotalIc = 5 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", ActingCapital = 2, TotalIc = 9 },
				new CCountry { Tag = Bol, Name = "Bolivia", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		return state;
	}

	[Fact]
	public void Nothing_is_ordered_from_outside_once_the_game_is_watched()
	{
		CGameState state = State();
		var simulation = new CSimulation(state);
		Assert.True(simulation.TakesCommands);
		Assert.True(simulation.Post(new CFogOfWarCommand(false)));

		CObserverGame.Begin(simulation, Array.Empty<string>(), _ => { });

		Assert.True(state.Observed);
		Assert.False(simulation.TakesCommands);
		Assert.False(simulation.Post(new CFogOfWarCommand(true)));
	}

	[Fact]
	public void A_players_save_watched_leaves_his_country_to_the_ai_and_is_given_the_stand_in()
	{
		CGameState state = State();
		CSetPlayedCommand.Take(state, state.Country(Ger)!);

		CObserverGame.TakeUpLoaded(state, Bol, Answers, () => { });

		Assert.Empty(state.Played);
		Assert.True(state.Country(Ger)!.UnitAi.RunsUnits);
		Assert.Equal(new[] { Bol }, state.StandIns);
		Assert.Equal("Hard Soviets", state.StandInAnswers[50163]);
		Assert.True(state.Observed);
	}

	[Fact]
	public void A_watched_save_keeps_its_own_answers_and_one_then_played_has_no_stand_in()
	{
		CGameState state = State();
		CObserverGame.TakeUpLoaded(state, Bol, Answers, () => { });
		string save = CSaveWriter.Write(state);

		CGameState loaded = State();
		var report = new CSaveReport();
		CSaveObserver.Read(loaded, ClausewitzParser.Parse(save).Get(CSaveObserver.Key)!, report);
		Assert.Empty(report.UnreadKeys);
		CObserverGame.TakeUpLoaded(loaded, Pol, new KeyValuePair<int, string>[] { new(50163, "Normal Soviets") }, () => { });
		Assert.Equal(new[] { Bol }, loaded.StandIns);
		Assert.Equal("Hard Soviets", loaded.StandInAnswers[50163]);

		CSetPlayedCommand.TakeUpLoaded(loaded, Ger, () => { });
		Assert.False(loaded.Observed);
		Assert.Empty(loaded.StandIns);
		Assert.Empty(loaded.StandInAnswers);
		Assert.Equal(new[] { Ger }, loaded.Played);
		// And a game played, or a faithful one, says nothing of it in its save.
		Assert.DoesNotContain(CSaveObserver.Key, CSaveWriter.Write(loaded));
	}

	[Fact]
	public void A_playback_gives_a_players_save_to_be_watched_as_its_recording_says()
	{
		CGameState state = State();
		CSetPlayedCommand.Take(state, state.Country(Ger)!);
		// Where the save stands in its recording is kept: the watched game's recording goes on from there.
		state.ReplayLink = new CReplayLink("a", 2);
		bool applied = false;

		CObserverGame.TakeUpLoaded(state, new CReplayHeader(Array.Empty<CCountryTag>(), 1, StandIns: new[] { Bol },
			StandInAnswers: Answers, Observed: true), () => applied = true);

		Assert.True(state.Observed);
		Assert.True(applied);
		Assert.Empty(state.Played);
		Assert.Equal(new[] { Bol }, state.StandIns);
		Assert.Equal("Hard Soviets", state.StandInAnswers[50163]);
		Assert.Equal(new CReplayLink("a", 2), state.ReplayLink);
	}

	[Fact]
	public void It_is_first_looked_at_through_the_country_named_or_the_one_with_the_most_industry()
	{
		CGameState state = State();
		Assert.Equal(Ger, CObserverGame.FirstLooked(state, Ger)!.Tag);
		Assert.Equal(Pol, CObserverGame.FirstLooked(state, null)!.Tag);
		// One that owns no land is not looked at.
		Assert.Equal(Pol, CObserverGame.FirstLooked(state, Bol)!.Tag);
	}

	[Fact]
	public void A_click_looks_through_the_provinces_controller_or_the_owner_where_rebels_hold_it()
	{
		CGameState state = State();
		CProvince warsaw = state.Province(2);
		Assert.Equal(Pol, CObserverGame.LookedThroughAt(state, warsaw));

		warsaw.Controller = Ger;
		Assert.Equal(Ger, CObserverGame.LookedThroughAt(state, warsaw));

		warsaw.Controller = new CCountryTag("REB");
		Assert.Equal(Pol, CObserverGame.LookedThroughAt(state, warsaw));
	}

	[Fact]
	public void A_click_on_the_sea_or_on_land_that_is_nobodys_changes_nothing()
	{
		CGameState state = State();
		Assert.Null(CObserverGame.LookedThroughAt(state, new CProvince(3, "Baltic", isSea: true) { Controller = Ger }));
		Assert.Null(CObserverGame.LookedThroughAt(state, new CProvince(4, "", isSea: false)));
	}
}
