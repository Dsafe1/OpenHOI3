using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Headless;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What an observer game's set-up window asks (<c>docs/mechanics/observer.md</c>, section 2): a row for each event the
/// mod's set-up lists under <c>choices</c>, in that order, with the option it is to be answered with - the one the player
/// chose last, else the set-up's own answer, else the event's first. An event the game does not have, or one with no
/// options, has no row.
/// </summary>
public sealed class CObserverSetup
{
	private readonly CHeadlessSetup _setup;
	private readonly List<CObserverRow> _rows = new();

	public CObserverSetup(CGameState state, CHeadlessSetup setup, IReadOnlyDictionary<int, string>? remembered, Action<string> warn)
	{
		_setup = setup;
		// With nobody in a person's place there is nobody to answer.
		foreach (int id in setup.Player is null ? Enumerable.Empty<int>() : setup.Choices.Distinct())
		{
			if (state.Events.FirstOrDefault(made => made.Id == id) is not { Options.Count: > 0 } asked)
			{
				warn($"{CHeadlessFile.FileName}: event {id} of {CHeadlessFile.ChoicesKey} is no event of this game with an option to choose");
				continue;
			}
			int first = 0;
			if (setup.Answers.FindIndex(answer => answer.Key == id) is >= 0 and var at)
			{
				if (CEventFiring.OptionTold(asked, setup.Answers[at].Value) is { } told)
				{
					first = told;
				}
				else
				{
					warn($"{CHeadlessFile.FileName}: '{setup.Answers[at].Value}' names no option of event {id}");
				}
			}
			// A choice kept from another version of the mod may name an option that is gone.
			int chosen = remembered is not null && remembered.TryGetValue(id, out string? last)
				? CEventFiring.OptionTold(asked, last) ?? first : first;
			_rows.Add(new CObserverRow(asked, first) { Chosen = chosen });
		}
	}

	public IReadOnlyList<CObserverRow> Rows => _rows;

	/// <summary>Every row back at the mod's own answer.</summary>
	public void Reset()
	{
		foreach (CObserverRow row in _rows)
		{
			row.Chosen = row.Default;
		}
	}

	/// <summary>The answers the game is made with: the set-up's, those of the rows as chosen.</summary>
	public List<KeyValuePair<int, string>> Answers()
	{
		var answers = _setup.Answers.Where(answer => _rows.All(row => row.Event.Id != answer.Key)).ToList();
		answers.AddRange(_rows.Select(row => new KeyValuePair<int, string>(row.Event.Id, Told(row))));
		return answers;
	}

	/// <summary>
	/// The rows chosen otherwise than the mod says, which are remembered for the next game: a row left at the mod's answer
	/// follows it where the mod changes it. Null where there are none.
	/// </summary>
	public Dictionary<int, string>? ToRemember()
	{
		Dictionary<int, string> changed = _rows.Where(row => row.Chosen != row.Default).ToDictionary(row => row.Event.Id, Told);
		return changed.Count > 0 ? changed : null;
	}

	/// <summary>The option's name, or its place where the name would be read as another option's.</summary>
	private static string Told(CObserverRow row)
	{
		string name = row.Event.Options[row.Chosen].Name;
		return CEventFiring.OptionTold(row.Event, name) == row.Chosen ? name : (row.Chosen + 1).ToString(CultureInfo.InvariantCulture);
	}
}
