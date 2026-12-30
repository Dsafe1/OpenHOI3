using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Content.Headless;

/// <summary>
/// Reads <c>common/openhoi_headless.txt</c>, the file of ours by which a mod sets up a headless game - nobody at the
/// keyboard - as a person would set it up by hand: the country the AI plays in a person's place, the decisions it takes at
/// the start and the options its events are answered with (<see cref="CHeadlessSetup"/>; <c>docs/mechanics/headless.md</c>,
/// section 6). A file of its own and not a key of <c>common/openhoi_enhanced.txt</c>, whose being there makes every game an
/// enhanced one: a mod played faithfully sets up its headless games too. The original never parses a file under
/// <c>common/</c> it does not ask for by name. What it may say:
/// <code>
/// player = BOL
/// decisions = { Black_ICE }
/// answers = {
///     48957 = "Normal"
///     50179 = 3
/// }
/// watch = GER
/// choices = { 50179 }
/// </code>
/// Anything else is reported. Read by the savegame tool's headless games, which may be given a file of the same form
/// by <c>setup=</c>, and by the client's observer games (<c>docs/mechanics/observer.md</c>), whose alone the last two are.
/// </summary>
public static class CHeadlessFile
{
	/// <summary>The file, relative to a layer.</summary>
	public const string FileName = "common/openhoi_headless.txt";

	/// <summary>The key naming the country.</summary>
	public const string PlayerKey = "player";

	/// <summary>The block of decisions taken at the start, in order.</summary>
	public const string DecisionsKey = "decisions";

	/// <summary>The block of events answered, by id, with an option's name or place.</summary>
	public const string AnswersKey = "answers";

	/// <summary>The key naming the country an observer game is first looked at through.</summary>
	public const string WatchKey = "watch";

	/// <summary>The block of events an observer game asks the answers to, by id.</summary>
	public const string ChoicesKey = "choices";

	/// <summary>The folders' file read: an empty setup where no layer has it.</summary>
	public static CHeadlessSetup Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		string path = directories.Resolve(FileName);
		return File.Exists(path) ? Parse(ClausewitzParser.ParseFile(path), path, FileName, warn ?? CDiagnostics.Warn)
			: new CHeadlessSetup();
	}

	/// <summary>
	/// The setup a command's arguments call for: the file <c>setup=FILE</c> names, read from anywhere, in place of the
	/// folders' own, then the arguments given over it (<see cref="CHeadlessSetup.Over"/>). Null, reported, where
	/// <c>setup=</c> names no file.
	/// </summary>
	public static CHeadlessSetup? For(CDirectorySettings directories, IReadOnlyList<string> args, Action<string> warn,
		string playerSwitch = CHeadlessSetup.PlayerSwitch)
	{
		CHeadlessSetup setup;
		if (args.LastOrDefault(a => a.StartsWith(CHeadlessSetup.SetupSwitch, StringComparison.Ordinal)) is { } given)
		{
			string path = given[CHeadlessSetup.SetupSwitch.Length..];
			if (!File.Exists(path))
			{
				warn($"'{given}' names no file");
				return null;
			}
			setup = Parse(ClausewitzParser.ParseFile(path), path, Path.GetFileName(path), warn);
		}
		else
		{
			setup = Read(directories, warn);
		}
		setup.Over(args, warn, playerSwitch);
		return setup;
	}

	/// <summary>The setup a file's text gives.</summary>
	public static CHeadlessSetup Parse(string text, string source, Action<string> warn)
	{
		return Parse(ClausewitzParser.Parse(text, source), source, source, warn);
	}

	private static CHeadlessSetup Parse(ClausewitzNode root, string source, string named, Action<string> warn)
	{
		var setup = new CHeadlessSetup();
		foreach (ClausewitzNode entry in root.Children)
		{
			switch (entry.Key)
			{
				case PlayerKey when !entry.IsBlock:
					if (CCountryTag.TryParse(entry.Value, out CCountryTag tag))
					{
						setup.Player = tag;
						setup.PlayerFrom = named;
					}
					else
					{
						warn(CDiagnostics.Located(source, entry.Line, $"'{entry.Value}' is not a country's tag; ignored"));
					}
					break;
				case WatchKey when !entry.IsBlock:
					if (CCountryTag.TryParse(entry.Value, out CCountryTag watched))
					{
						setup.Watch = watched;
					}
					else
					{
						warn(CDiagnostics.Located(source, entry.Line, $"'{entry.Value}' is not a country's tag; ignored"));
					}
					break;
				case ChoicesKey when entry.IsBlock:
					foreach (ClausewitzNode choice in entry.Children)
					{
						if (choice.Key is null && int.TryParse(choice.Value, NumberStyles.None, CultureInfo.InvariantCulture, out int asked))
						{
							setup.Choices.Add(asked);
						}
						else
						{
							warn(CDiagnostics.Located(source, choice.Line,
								$"'{choice.Key ?? choice.Value}' in {ChoicesKey} is not an event's id; ignored"));
						}
					}
					break;
				case DecisionsKey when entry.IsBlock:
					foreach (ClausewitzNode decision in entry.Children)
					{
						if (decision.Key is null && decision.Value is { Length: > 0 } name)
						{
							setup.Decisions.Add(name);
						}
						else
						{
							warn(CDiagnostics.Located(source, decision.Line,
								$"'{decision.Key ?? decision.Value}' in {DecisionsKey} is not a decision's name; ignored"));
						}
					}
					break;
				case AnswersKey when entry.IsBlock:
					foreach (ClausewitzNode answer in entry.Children)
					{
						if (answer.Key is { } key && answer.Value is { Length: > 0 } option
							&& int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out int id))
						{
							setup.Answer(id, option);
						}
						else
						{
							warn(CDiagnostics.Located(source, answer.Line,
								$"'{answer.Key ?? answer.Value}' in {AnswersKey} is not an event's id given an option; ignored"));
						}
					}
					break;
				default:
					warn(CDiagnostics.Located(source, entry.Line, $"'{entry.Key ?? entry.Value}' is not a key of {FileName}; ignored"));
					break;
			}
		}
		return setup;
	}
}
