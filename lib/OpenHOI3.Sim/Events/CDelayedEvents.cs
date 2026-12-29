using System.Collections.Generic;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Events;

/// <summary>
/// The events ordered for a later day by <c>country_event = { id = N days = D }</c> and <c>province_event</c> written so,
/// in an enhanced game (<see cref="CGameState.DelayedEvents"/>): <c>docs/mechanics/events.md</c>, section 14.
/// </summary>
public static class CDelayedEvents
{
	/// <summary>An event put on the list, the days counted in whole days from this hour.</summary>
	public static void Order(CGameState state, CEvent ordered, CEventScope scope, long days)
	{
		state.DelayedEvents.Add(new CDelayedEvent(ordered, scope, state.TotalHours + days * CGameState.HoursPerDay));
	}

	/// <summary>
	/// The hour's look: each event that is due comes off the list, in the order they were ordered, and fires where its own
	/// trigger holds now - as one fired at once is asked when it is fired. One that does not hold is gone.
	/// </summary>
	public static void RunHourly(CGameState state)
	{
		if (state.DelayedEvents.Count == 0)
		{
			return;
		}
		List<CDelayedEvent> due = state.DelayedEvents.FindAll(delayed => delayed.DueHour <= state.TotalHours);
		if (due.Count == 0)
		{
			return;
		}
		state.DelayedEvents.RemoveAll(delayed => delayed.DueHour <= state.TotalHours);
		foreach (CDelayedEvent delayed in due)
		{
			if (CConditions.Holds(state, delayed.Event.Trigger, delayed.Scope))
			{
				CEventFiring.Fire(state, delayed.Event, delayed.Scope);
			}
		}
	}
}
