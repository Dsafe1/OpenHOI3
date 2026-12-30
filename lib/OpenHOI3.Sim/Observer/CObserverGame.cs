using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Sim.Observer;

/// <summary>
/// A game nobody plays and somebody watches (<c>docs/mechanics/observer.md</c>): every country is the AI's, one of them
/// in a person's place where the mod names one - the stand-in of a headless game - and no order is taken from outside.
/// *Ours*, as the original has no such game.
/// </summary>
public static class CObserverGame
{
	/// <summary>
	/// A new game, made with nobody played and entered, given to be watched: the stand-in takes the set-up's decisions, and
	/// from there on nothing is ordered from outside (<see cref="CSimulation.TakesCommands"/>).
	/// </summary>
	public static void Begin(CSimulation simulation, IReadOnlyList<string> decisions, Action<string> report)
	{
		CGameState state = simulation.State;
		if (state.StandIns.Count > 0)
		{
			CListedDecisions.TakeAtStart(simulation, state.StandIns.First(), decisions, report);
		}
		state.Observed = true;
	}

	/// <summary>
	/// A save just loaded, given to be watched: whoever played it leaves his country to the AI. A save of a game watched
	/// keeps the stand-in and the answers it holds; any other is given the ones named.
	/// </summary>
	/// <param name="applyChoices">Writes the lobby's choices into the game.</param>
	public static void TakeUpLoaded(CGameState state, CCountryTag? standIn, IEnumerable<KeyValuePair<int, string>> answers,
		Action applyChoices)
	{
		foreach (CCountryTag played in state.Played.ToList())
		{
			if (state.Country(played) is { } country)
			{
				CSetPlayedCommand.Leave(state, country);
			}
		}
		state.Played.Clear();
		state.OtherAutomation.Clear();
		state.AutomateTrade.Clear();
		if (!state.Observed && standIn is { } tag && state.Country(tag) is not null)
		{
			state.StandIns.Add(tag);
			foreach ((int id, string option) in answers)
			{
				state.StandInAnswers[id] = option;
			}
		}
		state.Observed = true;
		applyChoices();
		// Each country's modifier by the difficulty it is now played at.
		Modifiers.CCountryModifiers.Rebuild(state);
	}

	/// <summary>A save just loaded, given to be watched as the game a recording was made of was (<c>docs/replay.md</c>, section 19).</summary>
	public static void TakeUpLoaded(CGameState state, CReplayHeader recorded, Action applyChoices)
	{
		TakeUpLoaded(state, recorded.StandIns is { Count: > 0 } standIns ? standIns[0] : null,
			recorded.StandInAnswers ?? Array.Empty<KeyValuePair<int, string>>(), applyChoices);
	}

	/// <summary>A save of a game watched that somebody now plays: no stand-in any more, the set-up it did staying done.</summary>
	public static void End(CGameState state)
	{
		if (!state.Observed)
		{
			return;
		}
		state.Observed = false;
		state.StandIns.Clear();
		state.StandInAnswers.Clear();
	}

	/// <summary>
	/// The country a watched game is first looked at through: the one named, where it has a capital of its own to look at,
	/// and else the one with the most industry.
	/// </summary>
	public static CCountry? FirstLooked(CGameState state, CCountryTag? named)
	{
		return named is { } tag && state.Country(tag) is { } wanted && Has(wanted) ? wanted
			: state.Countries.Where(Has).OrderByDescending(country => country.TotalIc).FirstOrDefault();

		bool Has(CCountry country) => country.ActingCapital > 0 && CCountryLists.OwnedCount(state, country.Tag) > 0;
	}

	/// <summary>
	/// The country a click on a province looks through: its controller, or its owner where rebels hold it; null for the sea
	/// and for land that is nobody's, which change nothing.
	/// </summary>
	public static CCountryTag? LookedThroughAt(CGameState state, CProvince province)
	{
		return province.IsSea ? null
			: Seen(province.Controller) ?? Seen(province.Owner);

		CCountryTag? Seen(CCountryTag? tag) => tag is { } holder && holder.Value != "REB" && state.Country(holder) is not null ? holder : null;
	}
}
