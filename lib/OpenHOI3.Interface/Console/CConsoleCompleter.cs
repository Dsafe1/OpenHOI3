using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Console;

/// <summary>
/// Completes the word being typed in the console on Tab - ours, the original's having nothing of the kind: a command by
/// its name or an alias, and the arguments that are one of a set of words. See <c>docs/mechanics/console.md</c>,
/// section 1.
/// </summary>
public static class CConsoleCompleter
{
	/// <summary>The words of <c>debug</c> that do something here.</summary>
	private static readonly string[] DebugWords =
	{
		"ai", "color", "fow", "minzoom", "nopopup", "render", "spy", "tooltips", "wireframe", "yesmen",
	};

	private static readonly string[] EffectWords = { "front", "hierarchy", "map", "masked3dFlag" };

	/// <summary>What Tab does with a line and the caret in it, or null where no word fits.</summary>
	public static CConsoleCompletion? Complete(CGameState state, string text, int caret)
	{
		string before = text[..caret];
		int from = before.LastIndexOf(' ') + 1;
		string word = before[from..];
		// Cut as the runner cuts the line: trimmed first, and then at every space.
		string[] earlier = before[..from].TrimStart().Split(' ')[..^1];
		string[] fitting = Words(state, earlier).Where(choice => choice.StartsWith(word, StringComparison.OrdinalIgnoreCase))
			.Distinct().Order(StringComparer.Ordinal).ToArray();
		if (fitting.Length == 0)
		{
			return null;
		}
		if (fitting.Length == 1)
		{
			bool spaced = caret < text.Length && text[caret] == ' ';
			return new CConsoleCompletion(from, fitting[0] + (spaced ? "" : " "), Array.Empty<string>());
		}
		string shared = Shared(fitting);
		return new CConsoleCompletion(from, shared, shared.Length > word.Length ? Array.Empty<string>() : fitting);
	}

	/// <summary>The choices a row at a time, as many to a row as fit its width.</summary>
	public static IReadOnlyList<string> Rows(IReadOnlyList<string> choices, Func<string, float> width, float room)
	{
		var rows = new List<string>();
		foreach (string choice in choices)
		{
			string longer = rows.Count > 0 ? rows[^1] + "  " + choice : choice;
			if (rows.Count > 0 && width(longer) <= room)
			{
				rows[^1] = longer;
			}
			else
			{
				rows.Add(choice);
			}
		}
		return rows;
	}

	/// <summary>What the words begin with in common, in the first's spelling.</summary>
	private static string Shared(string[] words)
	{
		int length = words[0].Length;
		foreach (string word in words)
		{
			int same = 0;
			while (same < length && same < word.Length && char.ToUpperInvariant(word[same]) == char.ToUpperInvariant(words[0][same]))
			{
				same++;
			}
			length = same;
		}
		return words[0][..length];
	}

	/// <summary>The words that may stand after those already typed: the commands first, then what the command's argument takes.</summary>
	private static IEnumerable<string> Words(CGameState state, string[] earlier)
	{
		if (earlier.Length == 0)
		{
			return Commands();
		}
		return (CConsoleRunner.Find(earlier[0])?.Name, earlier.Length) switch
		{
			("help", 1) => Commands(),
			("tag", 1) => Tags(state, withLand: true),
			("setnationalunity" or "conquerall" or "changeowner" or "changecontroller", 1) => Tags(state),
			("surrender" or "guarantee", 1 or 2) => Tags(state),
			("event", 2) => Tags(state),
			("aipause", 1) => Tags(state).Append("all"),
			("revolt", 1) => state.RebelTypes.Select(type => type.Name),
			("reloadfx", 1) => EffectWords,
			("printtech", 1) => new[] { "nozero" },
			("debug", 1) => DebugWords,
			("debug", 2) when earlier[1] is "ai" or "color" => Tags(state),
			("debug", 2) when earlier[1] == "render" => CConsoleRunner.RenderLayerNames,
			_ => Array.Empty<string>(),
		};
	}

	/// <summary>Every command <c>help</c> lists, its aliases with it.</summary>
	private static IEnumerable<string> Commands()
	{
		return CConsoleTable.Commands.Where(row => row.InRelease).SelectMany(row => row.Aliases.Prepend(row.Name));
	}

	/// <summary>The countries' tags the console reads as one, those with land alone for a country to be played.</summary>
	private static IEnumerable<string> Tags(CGameState state, bool withLand = false)
	{
		return state.Countries.Where(country => CCountryTag.TryParse(country.Tag.Value, out _)
			&& (!withLand || CCountryLists.OwnedCount(state, country.Tag) > 0)).Select(country => country.Tag.Value);
	}
}
