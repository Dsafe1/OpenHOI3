using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Content.Headless;

/// <summary>
/// What a headless game - nobody at the keyboard - is set up with: the country the AI plays in a person's place, the
/// decisions it takes at the game's start, in order, and the options its events are answered with
/// (<c>docs/mechanics/headless.md</c>, section 6). Read from a mod's <c>common/openhoi_headless.txt</c> or a file given by
/// <c>setup=</c> (<see cref="CHeadlessFile"/>), and given over by a command's own arguments (<see cref="Over"/>).
/// </summary>
public sealed class CHeadlessSetup
{
	/// <summary>The argument naming the stand-in: a tag, or <see cref="Nobody"/>.</summary>
	public const string PlayerSwitch = "player=";

	/// <summary>The argument naming a decision to take at the start; as often as wanted, in order.</summary>
	public const string DecisionSwitch = "decision=";

	/// <summary>The argument answering an event of the stand-in's: <c>answer=EVENT:OPTION</c>, as often as wanted.</summary>
	public const string AnswerSwitch = "answer=";

	/// <summary>The argument naming a headless file to read in place of the folders' own.</summary>
	public const string SetupSwitch = "setup=";

	/// <summary>The word of <c>player=</c> that plays with nobody, and of <c>decision=</c> that takes none.</summary>
	public const string Nobody = "none";

	/// <summary>The country the AI plays in a person's place; none, nobody.</summary>
	public CCountryTag? Player { get; set; }

	/// <summary>Where <see cref="Player"/> came from - the file's name or the argument - for a report; empty with none.</summary>
	public string PlayerFrom { get; set; } = "";

	/// <summary>The country an observer game is first looked at through; none, the one with the most industry. A headless game has no use for it.</summary>
	public CCountryTag? Watch { get; set; }

	/// <summary>
	/// The events an observer game's player is asked the answers to before it starts, by id, in this order
	/// (<c>docs/mechanics/observer.md</c>, section 2). A headless game asks nobody and goes by <see cref="Answers"/>.
	/// </summary>
	public List<int> Choices { get; } = new();

	/// <summary>The decisions the stand-in takes at the game's start, by name, in this order.</summary>
	public List<string> Decisions { get; } = new();

	/// <summary>
	/// The options the stand-in's events are answered with, by event id: an option's name, the case not minded, or its
	/// place counted from 1. In the order given, the arguments' after the file's.
	/// </summary>
	public List<KeyValuePair<int, string>> Answers { get; } = new();

	/// <summary>The answer given for an event, which replaces one given before for it.</summary>
	public void Answer(int eventId, string option)
	{
		int at = Answers.FindIndex(pair => pair.Key == eventId);
		if (at >= 0)
		{
			Answers[at] = new KeyValuePair<int, string>(eventId, option);
		}
		else
		{
			Answers.Add(new KeyValuePair<int, string>(eventId, option));
		}
	}

	/// <summary>
	/// The setup a command's arguments give over this one: <c>player=TAG</c> or <c>player=none</c> (or the switch given,
	/// the reload check's <c>standin=</c>) in place of the file's country, the last one counting; <c>decision=NAME</c>, as
	/// often as wanted, in place of the file's whole list, <c>decision=none</c> for none; <c>answer=EVENT:OPTION</c> in
	/// place of the file's answer to that event, beside its others. What is not of those forms is reported and left aside.
	/// </summary>
	public void Over(IReadOnlyList<string> args, Action<string> warn, string playerSwitch = PlayerSwitch)
	{
		if (args.LastOrDefault(a => a.StartsWith(playerSwitch, StringComparison.Ordinal)) is { } given)
		{
			string word = given[playerSwitch.Length..];
			PlayerFrom = given;
			if (word == Nobody)
			{
				Player = null;
			}
			else if (CCountryTag.TryParse(word, out CCountryTag tag))
			{
				Player = tag;
			}
			else
			{
				warn($"'{given}' names no country's tag; nobody plays");
				Player = null;
			}
		}
		string[] decisions = args.Where(a => a.StartsWith(DecisionSwitch, StringComparison.Ordinal))
			.Select(a => a[DecisionSwitch.Length..]).ToArray();
		if (decisions.Length > 0)
		{
			Decisions.Clear();
			foreach (string name in decisions)
			{
				if (name.Length == 0)
				{
					warn($"'{DecisionSwitch}' names no decision and is left aside");
				}
				else if (name != Nobody)
				{
					Decisions.Add(name);
				}
			}
		}
		foreach (string answer in args.Where(a => a.StartsWith(AnswerSwitch, StringComparison.Ordinal)))
		{
			string[] parts = answer[AnswerSwitch.Length..].Split(':', 2);
			if (parts.Length != 2 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int id)
				|| parts[1].Length == 0)
			{
				warn($"'{answer}' is not answer=EVENT:OPTION and is left aside");
				continue;
			}
			Answer(id, parts[1]);
		}
	}
}
