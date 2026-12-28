using System;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Who answered an event, as the playthrough record tells it (<c>event_answer</c>'s <c>by</c>; <c>docs/mechanics/playthrough.md</c>,
/// section 3): the AI for a country nobody plays or a stand-in, a person by the window, and time run out for one left
/// unanswered - each read from the game as the answer runs, on <see cref="ScriptWorld"/>'s ground.
/// </summary>
public class PlaythroughAnswererTests
{
	private static (CGameState State, CEvent Asked) World()
	{
		CGameState state = ScriptWorld.State();
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		var asked = new CEvent(false, "events/test.txt", 1) { Id = 4242, Title = "EVT" };
		asked.Options.Add(new CEventOption { Name = "EVT_A" });
		asked.Options.Add(new CEventOption { Name = "EVT_B" });
		state.Events = new[] { asked };
		return (state, asked);
	}

	/// <summary>The commands posted, run, and the record's answers' <c>by</c>, in order.</summary>
	private static EEventAnswerer[] RunAndRead(CGameState state)
	{
		foreach (CCommand command in state.Outbox.ToList())
		{
			command.Execute(state);
		}
		state.Outbox.Clear();
		CPlaythroughTable answers = state.Playthrough.TableNamed("event_answer")!;
		return Enumerable.Range(0, answers.Count).Select(row => (EEventAnswerer)answers[row, answers.ColumnOf("by")]).ToArray();
	}

	[Fact]
	public void A_country_nobody_plays_is_answered_by_the_ai()
	{
		(CGameState state, CEvent asked) = World();
		CEventFiring.Fire(state, asked, CEventScope.Start(ScriptWorld.Ger));
		Assert.Equal(new[] { EEventAnswerer.Ai }, RunAndRead(state));
	}

	[Fact]
	public void A_persons_choice_by_the_window_is_a_persons_and_a_stand_ins_the_ais()
	{
		(CGameState state, CEvent asked) = World();
		state.Played.Add(ScriptWorld.Ger);
		CEventScope scope = CEventScope.Start(ScriptWorld.Ger);
		CEventFiring.Fire(state, asked, scope);
		Assert.Single(state.OpenEvents);
		new CSelectEventOptionCommand(asked, state.OpenEvents[0].Scope, 1).Execute(state);
		Assert.Empty(state.OpenEvents);

		state.StandIns.Add(ScriptWorld.Pol);
		CEventFiring.Fire(state, asked, CEventScope.Start(ScriptWorld.Pol));
		Assert.Equal(new[] { EEventAnswerer.Person, EEventAnswerer.Ai }, RunAndRead(state));
	}

	[Fact]
	public void An_event_left_unanswered_past_its_time_is_answered_by_time_running_out()
	{
		(CGameState state, CEvent asked) = World();
		state.Played.Add(ScriptWorld.Ger);
		CEventFiring.Fire(state, asked, CEventScope.Start(ScriptWorld.Ger));
		COpenEvent open = state.OpenEvents.Single();
		state.OpenEvents[0] = open with { DeadlineHour = state.TotalHours - 1 };
		CEventPass.RunHourly(state);
		Assert.Empty(state.OpenEvents);
		Assert.Equal(new[] { EEventAnswerer.TimeRanOut }, RunAndRead(state));
		CPlaythroughTable answers = state.Playthrough.TableNamed("event_answer")!;
		Assert.Equal(0, answers[0, answers.ColumnOf("option")]);
	}

	[Fact]
	public void An_event_left_unanswered_takes_the_option_marked_for_it()
	{
		(CGameState state, CEvent asked) = World();
		asked.Options[1].IsTakenUnanswered = true;
		state.Played.Add(ScriptWorld.Ger);
		CEventFiring.Fire(state, asked, CEventScope.Start(ScriptWorld.Ger));
		state.OpenEvents[0] = state.OpenEvents[0] with { DeadlineHour = state.TotalHours - 1 };
		CEventPass.RunHourly(state);
		Assert.Equal(1, Assert.IsType<CSelectEventOptionCommand>(Assert.Single(state.Outbox)).Option);
	}
}
