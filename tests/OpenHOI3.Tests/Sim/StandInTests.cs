using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Ai;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Settings;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A headless game's stand-in - the country the AI plays in a person's place - against
/// <c>docs/mechanics/headless.md</c>, section 6: taken as a person's by the rules that ask who plays, and its work, its
/// decisions and its events the AI's, on <see cref="ScriptWorld"/>'s strip of ground.
/// </summary>
public class StandInTests
{
	private static readonly CCountryTag Ger = ScriptWorld.Ger;
	private static readonly CCountryTag Pol = ScriptWorld.Pol;

	/// <summary>Answers every decision it is put 100 and keeps their names.</summary>
	private sealed class Scripts : IAiScripts
	{
		public List<string> Asked { get; } = new();

		public int? NonHistoricalRelation(CGameState state, CCountry country, CCountry other) => null;

		public int DiploScore(CGameState state, string function, CCountry actor, CCountry recipient, CCountry observer) => 0;

		public int? EvaluateDecision(CGameState state, CCountry country, CDecision decision, CEventScope scope, out string? error)
		{
			Asked.Add(decision.Name);
			error = null;
			return 100;
		}

		public void RunForeign(CGameState state, CCountry country)
		{
		}

		public void ForeignOnWar(CGameState state, CCountry country, CCountryTag joiner, CCountryTag enemy, CWar war)
		{
		}
	}

	private static CDecision PersonsOnly(string name)
	{
		var decision = new CDecision(name, EDecisionGroup.Diplomatic, "decisions/test.txt", 1);
		decision.Potential.Children.AddRange(ScriptWorld.Condition("ai = no").Children);
		return decision;
	}

	private static CEvent Difficulty()
	{
		var made = new CEvent(isProvinceEvent: false, "events/test.txt", 1) { Id = 48957 };
		foreach ((string name, string factor) in new[] { ("Very Easy", "0"), ("Normal", "100"), ("Hard", "0") })
		{
			var option = new CEventOption { Name = name };
			option.AiChance.AiFactor = CFixedPoint.Parse(factor);
			option.Effects.AddRange(ScriptWorld.Effects($"set_country_flag = {name.Replace(' ', '_')}"));
			made.Options.Add(option);
		}
		return made;
	}

	[Fact]
	public void The_script_asks_a_stand_in_as_a_persons_country_and_it_stays_out_of_the_played()
	{
		CGameState state = ScriptWorld.State();
		state.StandIns.Add(Ger);

		Assert.True(CConditions.Holds(state, ScriptWorld.Condition("ai = no"), CEventScope.Start(Ger)));
		Assert.False(CConditions.Holds(state, ScriptWorld.Condition("ai = yes"), CEventScope.Start(Ger)));
		Assert.True(CConditions.Holds(state, ScriptWorld.Condition("ai = yes"), CEventScope.Start(Pol)));
		Assert.True(CConditions.Holds(state, ScriptWorld.Condition("GER = { ai = no }"), CEventScope.Start(Pol)));
		Assert.Empty(state.Played);
		Assert.True(state.TakenAsPlayed(Ger));
		Assert.False(state.TakenAsPlayed(Pol));
		Assert.False(state.TakenAsPlayed(null));
	}

	[Fact]
	public void A_persons_decision_is_offered_to_the_stand_in_and_its_foreign_minister_takes_it()
	{
		var scripts = new Scripts();
		CGameState state = ScriptWorld.State();
		state.AiScripts = scripts;
		state.Decisions = new[] { PersonsOnly("Black_ICE") };

		CForeignAi.ExecuteDiploDecisions(state, state.Country(Ger)!);
		Assert.Empty(scripts.Asked);

		state.StandIns.Add(Ger);
		Assert.Single(CDecisions.Offered(state, Ger));
		Assert.Empty(CDecisions.Offered(state, Pol));
		CForeignAi.ExecuteDiploDecisions(state, state.Country(Ger)!);
		Assert.Equal(new[] { "Black_ICE" }, scripts.Asked);
		Assert.Equal(new[] { "Black_ICE" }, state.Outbox.OfType<CExecuteDecisionCommand>().Select(c => c.Decision));
	}

	[Fact]
	public void Every_area_is_the_AIs_for_a_stand_in_as_for_a_country_nobody_plays()
	{
		CGameState state = ScriptWorld.State();
		state.StandIns.Add(Ger);
		CCountry germany = state.Country(Ger)!;

		foreach (EAutomation area in new[] { EAutomation.Diplomacy, EAutomation.Production, EAutomation.Technology,
			EAutomation.Politics, EAutomation.Intelligence })
		{
			Assert.True(CAutomation.AiRuns(state, germany, area));
		}
		Assert.Equal((true, true), CAutomation.TechHalves(state, germany));
	}

	[Fact]
	public void A_stand_ins_event_is_answered_at_once_by_the_AIs_choice()
	{
		CGameState state = ScriptWorld.State();
		state.StandIns.Add(Ger);
		CEvent fired = Difficulty();
		state.Events = new[] { fired };

		CEventFiring.Fire(state, fired, CEventScope.Start(Ger));
		// Open as a person's until its answer runs: fired again meanwhile, it is not answered twice.
		CEventFiring.Fire(state, fired, CEventScope.Start(Ger));

		Assert.Single(state.OpenEvents);
		var answer = Assert.IsType<CSelectEventOptionCommand>(Assert.Single(state.Outbox));
		Assert.Equal(1, answer.Option);
		Assert.Equal(1, state.Random.Draws);
		answer.Execute(state);
		Assert.Empty(state.OpenEvents);
		Assert.True(state.Country(Ger)!.Flags.IsSet("Normal"));
	}

	[Fact]
	public void A_chain_of_a_persons_events_firing_each_other_back_ends_for_a_stand_in()
	{
		CGameState state = ScriptWorld.State();
		state.StandIns.Add(Ger);
		// A page that shows two more, each of which shows the page again - none with an ai_chance, so the AI's choice is
		// even - and a way out: BlackICE's introduction pages in small.
		var page = new CEvent(isProvinceEvent: false, "events/test.txt", 1) { Id = 1 };
		var close = new CEventOption { Name = "Close" };
		var all = new CEventOption { Name = "Show all" };
		all.Effects.AddRange(ScriptWorld.Effects("country_event = 2 country_event = 3"));
		page.Options.Add(close);
		page.Options.Add(all);
		CEvent Back(int id)
		{
			var made = new CEvent(isProvinceEvent: false, "events/test.txt", id) { Id = id, IsTriggeredOnly = true };
			var okay = new CEventOption { Name = "Okay" };
			okay.Effects.AddRange(ScriptWorld.Effects("country_event = 1"));
			made.Options.Add(okay);
			return made;
		}
		state.Events = new[] { page, Back(2), Back(3) };

		CEventFiring.Fire(state, page, CEventScope.Start(Ger));
		int runs = 0;
		while (state.Outbox.Count > 0 && runs < 10000)
		{
			var posted = state.Outbox.ToList();
			state.Outbox.Clear();
			foreach (CCommand command in posted)
			{
				command.Execute(state);
				runs++;
			}
		}

		Assert.Empty(state.Outbox);
		Assert.Empty(state.OpenEvents);
		Assert.InRange(runs, 1, 1000);
	}

	[Fact]
	public void An_answer_given_for_a_stand_ins_event_names_its_option_or_its_place_and_draws_nothing()
	{
		CGameState state = ScriptWorld.State();
		state.StandIns.Add(Ger);
		CEvent fired = Difficulty();
		state.Events = new[] { fired };

		state.StandInAnswers[48957] = "hard";
		Assert.Equal(2, CEventFiring.StandInOption(state, fired, Ger));
		state.StandInAnswers[48957] = "1";
		Assert.Equal(0, CEventFiring.StandInOption(state, fired, Ger));
		// Another country's events, and an answer naming no option, are left to the AI.
		Assert.Null(CEventFiring.StandInOption(state, fired, Pol));
		state.StandInAnswers[48957] = "4";
		Assert.Null(CEventFiring.StandInOption(state, fired, Ger));

		state.StandInAnswers[48957] = "Very Easy";
		CEventFiring.Fire(state, fired, CEventScope.Start(Ger));
		var answer = Assert.IsType<CSelectEventOptionCommand>(Assert.Single(state.Outbox));
		Assert.Equal(0, answer.Option);
		Assert.Equal(0, state.Random.Draws);
		answer.Execute(state);
		Assert.True(state.Country(Ger)!.Flags.IsSet("Very_Easy"));
	}

	[Fact]
	public void The_difficulty_gives_a_stand_in_the_players_block()
	{
		CGameState state = ScriptWorld.State();
		state.GamePlay.Difficulty = 3;
		state.StandIns.Add(Ger);

		Assert.Equal("hard_player", CDifficulty.BlockName(state, state.Country(Ger)!));
		Assert.Equal("hard_ai", CDifficulty.BlockName(state, state.Country(Pol)!));
	}
}
