using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Events;

/// <summary>
/// An event firing: who answers it, how the AI chooses, the <c>immediate</c> block, and
/// <c>fire_only_once</c>. See <c>docs/mechanics/events.md</c>, sections 4 to 6.
/// </summary>
public static class CEventFiring
{
	/// <summary>How long an open event waits for a person before it answers itself.</summary>
	public const int MonthsToAnswer = 4;

	/// <summary>
	/// Fires an event whose trigger has been asked. A country nobody plays has its answer posted;
	/// a person's has the event opened, unless that event is open already; a headless game's stand-in has it opened as a
	/// person's and its answer posted at once, the AI's choice or the one the tool was told; and the <c>immediate</c>
	/// block runs either way.
	/// </summary>
	public static void Fire(CGameState state, CEvent fired, CEventScope scope, CScriptReport? report = null)
	{
		if (fired.FireOnlyOnce && state.FiredOnce.Contains(fired))
		{
			return;
		}
		state.RaiseEventFired(fired, scope);
		CCountryTag? answers = scope.Country ?? state.Province(scope.Province).Owner;
		if (answers is { } person && state.Played.Contains(person) && !state.NoPopups)
		{
			if (!state.OpenEvents.Exists(open => open.Event == fired))
			{
				state.OpenEvents.Add(new COpenEvent(fired, scope.Detached(), person, state.TotalHours, Deadline(state)));
			}
		}
		else if (answers is { } standIn && state.StandIns.Contains(standIn))
		{
			// Open once at a time, as a person's - which is what ends a mod's chain of a person's events that fire each other
			// back, as BlackICE's introduction pages do - and its answer posted at once, which closes it as it runs
			// (headless.md, section 6).
			if (!state.OpenEvents.Exists(open => open.Event == fired))
			{
				state.OpenEvents.Add(new COpenEvent(fired, scope.Detached(), standIn, state.TotalHours, Deadline(state)));
				int option = StandInOption(state, fired, standIn) ?? ChooseOption(state, fired, scope, report);
				state.Outbox.Add(new CSelectEventOptionCommand(fired, scope.Detached(), option));
			}
		}
		else if (state.Country(answers) is not null)
		{
			int option = ChooseOption(state, fired, scope, report);
			state.Outbox.Add(new CSelectEventOptionCommand(fired, scope.Detached(), option));
		}

		CEffects.Run(state, fired.Immediate.Effects, scope, report);
		if (fired.FireOnlyOnce)
		{
			state.MarkFiredOnce(fired);
		}
	}

	/// <summary>The hour an event opened now answers itself, <see cref="MonthsToAnswer"/> on.</summary>
	private static long Deadline(CGameState state)
	{
		return state.Date.AddMonths(MonthsToAnswer).DayNumber * (long)CGameState.HoursPerDay + state.Hour;
	}

	/// <summary>
	/// The option a country the AI plays in a person's place (<see cref="CGameState.StandIns"/>) is told to answer the event
	/// with - by its name, the case not minded, or by its place counted from 1 - or none, where it is no stand-in's, it
	/// was told nothing for the event, or what it was told names no option. *Ours*: no roll is drawn for it, as none is for
	/// a person's answer.
	/// </summary>
	public static int? StandInOption(CGameState state, CEvent fired, CCountryTag? answers)
	{
		if (answers is not { } country || !state.StandIns.Contains(country)
			|| !state.StandInAnswers.TryGetValue(fired.Id, out string? told))
		{
			return null;
		}
		return OptionTold(fired, told);
	}

	/// <summary>
	/// The option of an event a word names: its place counted from 1, or an option's name, the case not minded; none where
	/// it names neither.
	/// </summary>
	public static int? OptionTold(CEvent fired, string told)
	{
		if (int.TryParse(told, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture,
			out int place) && place >= 1 && place <= fired.Options.Count)
		{
			return place - 1;
		}
		int named = fired.Options.FindIndex(option => option.Name.Equals(told, System.StringComparison.OrdinalIgnoreCase));
		return named >= 0 ? named : null;
	}

	/// <summary>
	/// The AI's option: each option's share of a hundred by its weight, cut to whole numbers, and the
	/// first whose running sum a roll of 0 to 99 does not pass - the first option where the weights
	/// come to nothing or the roll passes them all. The roll is the game's generator's
	/// (<c>docs/compatibility.md</c>, entry 11).
	/// </summary>
	public static int ChooseOption(CGameState state, CEvent fired, CEventScope scope, CScriptReport? report = null)
	{
		float sum = 0f;
		foreach (CEventOption option in fired.Options)
		{
			sum += CEventChance.Weight(state, option.AiChance, scope, report);
		}
		if (!(sum > 0f))
		{
			return 0;
		}
		float share = (float)(sum / 100.0);
		int roll = state.Random.Next() % 100;
		long running = 0;
		for (int i = 0; i < fired.Options.Count; i++)
		{
			running += (long)(CEventChance.Weight(state, fired.Options[i].AiChance, scope, report) / share);
			if (roll <= running)
			{
				return i;
			}
		}
		return 0;
	}
}
