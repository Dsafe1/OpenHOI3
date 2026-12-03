using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A headless game's set-up decisions, taken by its stand-in at the start from a list, against
/// <c>docs/mechanics/headless.md</c>, section 6: in the order listed, each asked as it comes, one whose conditions fail
/// reported and never forced, on <see cref="ScriptWorld"/>'s strip of ground.
/// </summary>
public class ListedDecisionsTests
{
	private static readonly CCountryTag Ger = ScriptWorld.Ger;

	/// <summary>A decision a person is offered, written as a mod writes one.</summary>
	private static CDecision Decision(string name, string potential, string allow, string effects,
		EDecisionGroup group = EDecisionGroup.Diplomatic)
	{
		var decision = new CDecision(name, group, "decisions/test.txt", 1);
		decision.Potential.Children.AddRange(ScriptWorld.Condition(potential).Children);
		decision.Allow.Children.AddRange(ScriptWorld.Condition(allow).Children);
		decision.Effects.AddRange(ScriptWorld.Effects(effects));
		return decision;
	}

	/// <summary>
	/// BlackICE's set-up in small: a person's decision that sets the mod going, one offered only once it is taken, one
	/// whose <c>allow</c> never holds, and a political one.
	/// </summary>
	private static CGameState World()
	{
		CGameState state = ScriptWorld.State();
		state.StandIns.Add(Ger);
		state.Decisions = new[]
		{
			Decision("Black_ICE", "ai = no not = { has_country_flag = blackICE }", "", "set_country_flag = blackICE"),
			Decision("Black_ICE_game_start_events", "has_country_flag = blackICE", "",
				"set_country_flag = started"),
			Decision("Grofaz", "ai = no", "has_country_flag = never", "set_country_flag = grofaz"),
			Decision("Rearm", "", "", "set_country_flag = rearmed", EDecisionGroup.Political),
		};
		return state;
	}

	/// <summary>Runs a command as the game would - asked, then carried out - and keeps its decision's name.</summary>
	private static bool Run(CGameState state, CCommand command, List<string> ran)
	{
		if (!command.MayExecute(state))
		{
			return false;
		}
		command.Execute(state);
		ran.Add(((CExecuteDecisionCommand)command).Decision);
		return true;
	}

	[Fact]
	public void The_listed_decisions_are_taken_in_order_each_offered_by_what_the_one_before_did()
	{
		CGameState state = World();
		var ran = new List<string>();
		var reports = new List<string>();

		List<string> taken = CListedDecisions.Take(state, Ger, new[] { "Black_ICE", "Black_ICE_game_start_events" },
			command => Run(state, command, ran), reports.Add);

		Assert.Equal(new[] { "Black_ICE", "Black_ICE_game_start_events" }, taken);
		Assert.Equal(taken, ran);
		Assert.Empty(reports);
		Assert.True(state.Country(Ger)!.Flags.IsSet("blackICE"));
		Assert.True(state.Country(Ger)!.Flags.IsSet("started"));
	}

	[Fact]
	public void In_the_other_order_the_second_is_not_yet_offered_and_is_reported()
	{
		CGameState state = World();
		var ran = new List<string>();
		var reports = new List<string>();

		List<string> taken = CListedDecisions.Take(state, Ger, new[] { "Black_ICE_game_start_events", "Black_ICE" },
			command => Run(state, command, ran), reports.Add);

		Assert.Equal(new[] { "Black_ICE" }, taken);
		Assert.Equal("Black_ICE_game_start_events: its potential does not hold for GER; not taken", Assert.Single(reports));
		Assert.False(state.Country(Ger)!.Flags.IsSet("started"));
	}

	[Fact]
	public void A_decision_whose_conditions_fail_or_that_no_person_is_offered_is_reported_and_never_forced()
	{
		CGameState state = World();
		var ran = new List<string>();
		var reports = new List<string>();

		List<string> taken = CListedDecisions.Take(state, Ger, new[] { "Grofaz", "Rearm", "No_such_thing", "Black_ICE", "Black_ICE" },
			command => Run(state, command, ran), reports.Add);

		Assert.Equal(new[] { "Black_ICE" }, taken);
		Assert.Equal(new[]
		{
			"Grofaz: offered to GER, but its allow does not hold; not taken",
			"Rearm: a political decision, which no person is offered; not taken",
			"No_such_thing: no decision has that name; not taken",
			// Taken once, it is no longer offered: listed twice, the second is told.
			"Black_ICE: its potential does not hold for GER; not taken",
		}, reports);
		Assert.False(state.Country(Ger)!.Flags.IsSet("grofaz"));
		Assert.False(state.Country(Ger)!.Flags.IsSet("rearmed"));
	}

	[Fact]
	public void A_persons_decision_is_not_offered_to_a_country_the_AI_plays_as_its_own()
	{
		CGameState state = World();
		state.StandIns.Clear();
		var reports = new List<string>();

		List<string> taken = CListedDecisions.Take(state, Ger, new[] { "Black_ICE" }, _ => true, reports.Add);

		Assert.Empty(taken);
		Assert.Equal("Black_ICE: its potential does not hold for GER; not taken", Assert.Single(reports));
	}
}
