using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Events;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A whole deck of events closed at once (<c>docs/mechanics/events.md</c>, section 10; <c>uilanguage.md</c>, section 11.8): which events go
/// without the player's having looked at them, what he is asked, and what answering those leaves of the open ones.
/// </summary>
public class DeckClosingTests
{
	private static CEvent Event(int id, int options)
	{
		var made = new CEvent(false, "events/test.txt", 1) { Id = id, Title = "EVT" + id };
		for (int i = 0; i < options; i++)
		{
			made.Options.Add(new CEventOption { Name = "EVT" + id + "_" + i });
		}
		return made;
	}

	private static string Words(string key) => new Dictionary<string, string>
	{
		["OPENHOI_ASK_HEAD_CLOSE_EVENTS"] = "Close all events?",
		["OPENHOI_ASK_SAY_CLOSE_EVENTS_ONE"] = "1 closes.",
		["OPENHOI_ASK_SAY_CLOSE_EVENTS_MANY"] = "$COUNT$ close.",
		["OPENHOI_ASK_STAY_CLOSE_EVENTS_ONE"] = "1 stays.",
		["OPENHOI_ASK_STAY_CLOSE_EVENTS_MANY"] = "$COUNT$ stay.",
	}.GetValueOrDefault(key, key);

	[Fact]
	public void An_event_with_a_choice_is_the_players_and_one_only_looked_at_asks_nothing()
	{
		Assert.True(CDeckClosing.MayClose(Event(1, 1), asks: true));
		Assert.False(CDeckClosing.MayClose(Event(2, 2), asks: true));
		// Nothing to press: only its time running out would end it.
		Assert.True(CDeckClosing.MayClose(Event(3, 0), asks: true));
		Assert.True(CDeckClosing.MayClose(Event(4, 5), asks: false));
	}

	[Fact]
	public void The_question_says_how_many_go_and_how_many_stay()
	{
		var asked = new CDeckClosing("events", 12, 2);
		Assert.Equal("CLOSE_EVENTS", asked.Asks);
		Assert.Equal("Close all events?", asked.Head(Words));
		Assert.Equal("12 close.\n\n2 stay.", asked.Question(Words));
		Assert.Equal("1 closes.\n\n1 stays.", new CDeckClosing("events", 1, 1).Question(Words));
		Assert.Equal("3 close.", new CDeckClosing("events", 3, 0).Question(Words));
	}

	[Fact]
	public void Those_with_one_option_are_answered_by_commands_and_the_rest_stay_open()
	{
		CGameState state = ScriptWorld.State();
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		CEvent[] events = { Event(1, 1), Event(2, 2), Event(3, 1), Event(4, 0) };
		state.Events = events;
		state.Played.Add(ScriptWorld.Ger);
		foreach (CEvent fired in events)
		{
			CEventFiring.Fire(state, fired, CEventScope.Start(ScriptWorld.Ger));
		}
		Assert.Equal(4, state.OpenEvents.Count);
		var answered = new List<(int Id, int Option)>();
		state.EventAnswered += (shown, _, option) => answered.Add((shown.Id, option));
		foreach (COpenEvent open in state.OpenEvents.Where(open => CDeckClosing.MayClose(open.Event, asks: true)).ToList())
		{
			var answer = new CSelectEventOptionCommand(open.Event, open.Scope, 0);
			Assert.True(answer.MayExecute(state));
			answer.Execute(state);
		}
		Assert.Equal(2, Assert.Single(state.OpenEvents).Event.Id);
		Assert.Equal(new[] { (1, 0), (3, 0), (4, 0) }, answered);
	}
}
