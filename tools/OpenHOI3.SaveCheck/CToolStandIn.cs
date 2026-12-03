using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Headless;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

/// <summary>
/// The country a game with nobody at the keyboard is played as - the AI playing it in a person's place
/// (<see cref="CGameState.StandIns"/>; <c>docs/mechanics/headless.md</c>, section 6): <c>player=TAG</c> among a command's
/// arguments, <c>player=none</c> for nobody, and with neither the one the folders' <c>common/openhoi_headless.txt</c>
/// names. <c>answer=EVENT:OPTION</c>, as often as wanted, answers that event of the stand-in's with that option - its
/// name or its place counted from 1 - where the AI's choice is not wanted.
/// </summary>
internal static class CToolStandIn
{
	public const string PlayerSwitch = "player=";

	public const string AnswerSwitch = "answer=";

	/// <summary>The reload check's own word for it, whose <c>player=</c> is a person's country.</summary>
	public const string StandInSwitch = "standin=";

	/// <summary>The word of <c>player=</c> that plays with nobody, whatever the folders name.</summary>
	public const string Nobody = "none";

	/// <summary>
	/// The stand-in the arguments and the folders give, with where it came from; none where <c>player=none</c> is given
	/// or neither names one. A <c>player=</c> that is no tag is reported and taken as none.
	/// </summary>
	public static (CCountryTag? StandIn, string From) Choose(CDirectorySettings directories, IReadOnlyList<string> args,
		string option = PlayerSwitch)
	{
		if (args.LastOrDefault(a => a.StartsWith(option, StringComparison.Ordinal)) is { } given)
		{
			string word = given[option.Length..];
			if (word == Nobody)
			{
				return (null, given);
			}
			if (CCountryTag.TryParse(word, out CCountryTag tag))
			{
				return (tag, given);
			}
			Console.WriteLine($"'{given}' names no country's tag; nobody plays");
			return (null, given);
		}
		return CHeadlessFile.Player(directories, line => Console.WriteLine($"  warning: {line}")) is { } declared
			? (declared, CHeadlessFile.FileName)
			: (null, "");
	}

	/// <summary>The stand-ins to make a game with: the one chosen, or none.</summary>
	public static CCountryTag[] Of(CCountryTag? standIn) => standIn is { } tag ? new[] { tag } : Array.Empty<CCountryTag>();

	/// <summary>
	/// The answers given put in the game, and the stand-in checked against its countries; says in a line what the game is
	/// played as. Answers false where the stand-in is no country of the game.
	/// </summary>
	public static bool Apply(CGameState state, CCountryTag? standIn, string from, IReadOnlyList<string> args)
	{
		foreach (string answer in args.Where(a => a.StartsWith(AnswerSwitch, StringComparison.Ordinal)))
		{
			string[] parts = answer[AnswerSwitch.Length..].Split(':', 2);
			if (parts.Length != 2 || !int.TryParse(parts[0], out int id) || parts[1].Length == 0)
			{
				Console.WriteLine($"'{answer}' is not answer=EVENT:OPTION and is left aside");
				continue;
			}
			state.StandInAnswers[id] = parts[1];
		}
		if (standIn is not { } tag)
		{
			return true;
		}
		if (state.Country(tag) is null)
		{
			Console.Error.WriteLine($"{tag}, named by {from}, is no country of this game");
			return false;
		}
		string answers = state.StandInAnswers.Count == 0 ? ""
			: "; its events " + string.Join(", ", state.StandInAnswers.Select(pair => $"{pair.Key} answered '{pair.Value}'"));
		Console.WriteLine($"played as {tag} by the AI in a person's place, by {from}{answers}");
		return true;
	}
}
