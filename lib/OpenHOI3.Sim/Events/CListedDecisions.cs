using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Events;

/// <summary>
/// Decisions taken from a list, one after another, as a person takes each from the diplomacy screen: a headless game's
/// set-up, which its stand-in takes at the start (<c>docs/mechanics/headless.md</c>, section 6). *Ours*: the original has
/// no list; a person clicks.
/// </summary>
public static class CListedDecisions
{
	/// <summary>
	/// The set-up's decisions taken at a new game's start, before its first hour (<see cref="Take"/>), and what they set
	/// going run to its end - the events they fire and their answers, and what those fire - as a paused person's orders
	/// run. Answers the names taken.
	/// </summary>
	public static List<string> TakeAtStart(CSimulation simulation, CCountryTag country, IReadOnlyList<string> names, Action<string> report)
	{
		List<string> taken = Take(simulation.State, country, names, command => simulation.Post(command) && simulation.Pump() > 0, report);
		for (int drains = 0; drains < 1000 && simulation.Pump() > 0; drains++)
		{
		}
		return taken;
	}

	/// <summary>
	/// Each decision named taken by the country, in the order given, each asked just before it is taken - so that one may
	/// be offered by what the one before it did - and run before the next is asked. A decision is taken only as a person
	/// could take it: one of the diplomatic decisions, the only ones offered, its <c>potential</c> and its <c>allow</c>
	/// holding for the country. One that does not is reported, never forced. <paramref name="run"/> carries the order out
	/// as every change to a game is carried, by a command, and answers whether it ran. Answers the names taken.
	/// </summary>
	public static List<string> Take(CGameState state, CCountryTag country, IReadOnlyList<string> names,
		Func<CCommand, bool> run, Action<string> report)
	{
		var taken = new List<string>();
		foreach (string name in names)
		{
			if (CDecisions.Find(state, name) is not { } decision)
			{
				report($"{name}: no decision has that name; not taken");
				continue;
			}
			if (decision.Group != EDecisionGroup.Diplomatic)
			{
				report($"{name}: a political decision, which no person is offered; not taken");
				continue;
			}
			if (decision.Target is not null)
			{
				report($"{name}: it takes a target, which a list does not name; not taken");
				continue;
			}
			CEventScope scope = CDecisions.ScopeOf(country);
			scope.ResetToSeed();
			if (!CConditions.Holds(state, decision.Potential, scope))
			{
				report($"{name}: its potential does not hold for {country}; not taken");
				continue;
			}
			if (!CConditions.Holds(state, decision.Allow, scope))
			{
				report($"{name}: offered to {country}, but its allow does not hold; not taken");
				continue;
			}
			if (run(new CExecuteDecisionCommand(name, CDecisions.ScopeOf(country))))
			{
				taken.Add(name);
			}
			else
			{
				report($"{name}: its order did not run; not taken");
			}
		}
		return taken;
	}
}
