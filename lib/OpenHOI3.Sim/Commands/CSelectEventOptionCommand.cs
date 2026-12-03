using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// The answer to an event: a person's choice, an event that answered itself, or the AI's. It runs
/// the option's effects in the event's scope, the scope's state of chance first set back to its
/// seed, and takes the event off the open ones. It is dropped where the event no longer exists; it
/// asks neither the trigger nor whether the event was open. See <c>docs/mechanics/events.md</c>,
/// section 7.
/// </summary>
public sealed class CSelectEventOptionCommand : CCommand
{
	public CSelectEventOptionCommand(CEvent answered, CEventScope scope, int option)
	{
		Event = answered;
		Scope = scope;
		Option = option;
	}

	public CEvent Event { get; }

	public CEventScope Scope { get; }

	public int Option { get; }

	public override bool MayExecute(CGameState state)
	{
		foreach (CEvent known in state.Events)
		{
			if (known == Event)
			{
				return true;
			}
		}
		return false;
	}

	public override void Execute(CGameState state)
	{
		Playthrough.EEventAnswerer by = Answerer(state);
		state.OpenEvents.RemoveAll(open => open.Event == Event && open.Scope.Country == Scope.Country);
		// Its message is raised before the option runs, so its text tells of the game before it.
		state.RaiseEventAnswered(Event, Scope, Option, by);
		Scope.ResetToSeed();
		if (Option >= 0 && Option < Event.Options.Count)
		{
			CEffects.Run(state, Event.Options[Option].Effects, Scope);
		}
	}

	/// <summary>
	/// Who gave this answer, for the playthrough record, read from the game before the event is taken off the open ones: a
	/// person where it is open for him (<see cref="Events.CEventFiring.Fire"/>), the AI where it is open for a stand-in; and
	/// where it is not open, time run out for a country a person plays whose windows are shown - an event a person is
	/// given is answered only from its window or by <see cref="Events.CEventPass.RunHourly"/>, which takes it off as it
	/// posts the answer - and the AI for any other.
	/// </summary>
	private Playthrough.EEventAnswerer Answerer(CGameState state)
	{
		if (state.OpenEvents.Find(open => open.Event == Event && open.Scope.Country == Scope.Country) is { } open)
		{
			return state.StandIns.Contains(open.Country) ? Playthrough.EEventAnswerer.Ai : Playthrough.EEventAnswerer.Person;
		}
		Countries.CCountryTag? answers = Scope.Country ?? state.Province(Scope.Province).Owner;
		return answers is { } person && state.Played.Contains(person) && !state.StandIns.Contains(person) && !state.NoPopups
			? Playthrough.EEventAnswerer.TimeRanOut
			: Playthrough.EEventAnswerer.Ai;
	}
}
