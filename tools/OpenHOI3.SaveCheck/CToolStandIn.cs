using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Headless;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;

/// <summary>
/// The set-up of a game with nobody at the keyboard (<see cref="CHeadlessSetup"/>; <c>docs/mechanics/headless.md</c>,
/// section 6): the country the AI plays in a person's place - <c>player=TAG</c> among a command's arguments,
/// <c>player=none</c> for nobody - the decisions it takes at the start, <c>decision=NAME</c> as often as wanted, and its
/// events' answers, <c>answer=EVENT:OPTION</c>; each over what the folders' <c>common/openhoi_headless.txt</c> says, or the
/// file <c>setup=FILE</c> names in its place.
/// </summary>
internal static class CToolStandIn
{
	/// <summary>The reload check's own word for it, whose <c>player=</c> is a person's country.</summary>
	public const string StandInSwitch = "standin=";

	/// <summary>
	/// The set-up the arguments and the folders give; null, told, where <c>setup=</c> names no file. A <c>player=</c>
	/// that is no tag is reported and taken as none.
	/// </summary>
	public static CHeadlessSetup? Choose(CDirectorySettings directories, IReadOnlyList<string> args,
		string option = CHeadlessSetup.PlayerSwitch)
	{
		var warnings = new List<string>();
		CHeadlessSetup? setup = CHeadlessFile.For(directories, args, warnings.Add, option);
		foreach (string warning in warnings)
		{
			Console.WriteLine($"  warning: {warning}");
		}
		if (setup is null)
		{
			Console.Error.WriteLine("the set-up could not be read");
		}
		return setup;
	}

	/// <summary>The stand-ins to make a game with: the one chosen, or none.</summary>
	public static CCountryTag[] Of(CHeadlessSetup setup) =>
		setup.Player is { } tag ? new[] { tag } : Array.Empty<CCountryTag>();

	/// <summary>
	/// The answers to give the game as it is made, beside <see cref="Of"/> - <c>LoadStart</c>'s and the save loader's
	/// <c>standInAnswers</c> - so that they hold from its first days on; none where nobody plays.
	/// </summary>
	public static IReadOnlyList<KeyValuePair<int, string>> Answers(CHeadlessSetup setup) =>
		setup.Player is null ? Array.Empty<KeyValuePair<int, string>>() : setup.Answers;

	/// <summary>
	/// The answers the game was made with (<see cref="Answers"/>), each checked against its events - an event no file
	/// declares, or an answer naming none of its options, reported - and the stand-in checked against its countries; says
	/// in a line what the game is played as, and the answers it holds. Answers false where the stand-in is no country of
	/// the game.
	/// </summary>
	public static bool Check(CGameState state, CHeadlessSetup setup)
	{
		foreach ((int id, string option) in state.StandInAnswers)
		{
			if (state.Events.FirstOrDefault(made => made.Id == id) is not { } answered)
			{
				Console.WriteLine($"  warning: the answer to event {id} answers no event of this game");
			}
			else if (CEventFiring.OptionTold(answered, option) is null)
			{
				Console.WriteLine($"  warning: '{option}' names no option of event {id}; the AI answers it");
			}
		}
		if (setup.Player is not { } tag)
		{
			if (setup.Decisions.Count > 0 || setup.Answers.Count > 0)
			{
				Console.WriteLine("nobody plays, so the set-up's decisions and answers are nobody's");
			}
			return true;
		}
		if (state.Country(tag) is null)
		{
			Console.Error.WriteLine($"{tag}, named by {setup.PlayerFrom}, is no country of this game");
			return false;
		}
		string decisions = setup.Decisions.Count == 0 ? "" : "; to take " + string.Join(", ", setup.Decisions);
		// The answers the game holds, put in as it was made - not the set-up's list, which a game made without them would
		// still have.
		string answers = state.StandInAnswers.Count == 0 ? ""
			: "; its events " + string.Join(", ", state.StandInAnswers.Select(pair => $"{pair.Key} answered '{pair.Value}'"));
		Console.WriteLine($"played as {tag} by the AI in a person's place, by {setup.PlayerFrom}{decisions}{answers}");
		return true;
	}

	/// <summary>
	/// The set-up's decisions taken by the stand-in at a new game's start, before its first hour, in order - each asked as
	/// it comes and one that may not be taken told, never forced - and what they set going run to its end, the answers of
	/// the events they open with it, as a paused person's orders run. Nothing where nobody plays, and nothing in a game
	/// replayed, whose recording holds them.
	/// </summary>
	public static void TakeDecisions(CSimulation simulation, CHeadlessSetup setup)
	{
		if (setup.Player is not { } tag || setup.Decisions.Count == 0)
		{
			return;
		}
		CGameState state = simulation.State;
		if (state.Replay is { IsReplaying: true })
		{
			Console.WriteLine($"the set-up's decisions are the recording's");
			return;
		}
		List<string> taken = CListedDecisions.Take(state, tag, setup.Decisions,
			command => simulation.Post(command) && simulation.Pump() > 0,
			line => Console.WriteLine($"  set-up: {line}"));
		// What the decisions set going - the events they fire and their answers, and what those fire - drained before the
		// first hour.
		for (int drains = 0; drains < 1000 && simulation.Pump() > 0; drains++)
		{
		}
		Console.WriteLine($"set up: {tag} took {(taken.Count == 0 ? "nothing" : string.Join(", ", taken))} of " +
			$"{string.Join(", ", setup.Decisions)}, at the start");
	}
}
