using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// Breaks a text into lines greedily by words (<c>docs/mechanics/uilanguage.md</c>, section 10.1, step 3), for a measure
/// that has no shaping of its own - the check's and the tests': a word goes on the line while the line holds it; a word
/// wider than the whole line stands alone on its line and runs past it - but a run of more than forty letters is no word,
/// and is broken after a slash: what the console's <c>debug</c> takes; a trailing space is not counted. A newline in
/// the text breaks the line where it stands. Each line is drawn by itself, so one after a colour escape begins with the
/// colour in force where the line before it ended (<see cref="CColouredText.CarryColour"/>), an escape taking no room.
/// </summary>
public static class CUiWordWrap
{
	/// <param name="width">How wide a run of text is.</param>
	/// <param name="most">The widest a line may be; none for one line a paragraph.</param>
	public static List<string> Lines(string text, Func<string, double> width, double? most)
	{
		var lines = new List<string>();
		foreach (string paragraph in text.Split('\n'))
		{
			if (most is null)
			{
				lines.Add(paragraph.TrimEnd(' '));
				continue;
			}
			string line = "";
			foreach ((string word, bool begins) in Words(paragraph))
			{
				string tried = line.Length == 0 ? word : begins ? line + " " + word : line + word;
				if (line.Length > 0 && width(tried) > most.Value + 1e-9)
				{
					lines.Add(line);
					line = word;
				}
				else
				{
					line = tried;
				}
			}
			lines.Add(line.TrimEnd(' '));
		}
		return lines.Count > 1 && text.Contains(CColouredText.Escape) ? CColouredText.CarryColour(lines) : lines;
	}

	/// <summary>The widest word's width: a text's least.</summary>
	public static double WidestWord(string text, Func<string, double> width)
	{
		double widest = 0;
		foreach (string paragraph in text.Split('\n'))
		{
			foreach ((string word, _) in Words(paragraph))
			{
				widest = Math.Max(widest, width(word));
			}
		}
		return widest;
	}

	/// <summary>A run of letters longer than this is no word but a list or a path, and may be broken after a slash.</summary>
	private const int LongestWord = 40;

	/// <summary>A line's words, and whether each begins one: all do but the pieces of a run too long to be a word.</summary>
	private static IEnumerable<(string Word, bool Begins)> Words(string paragraph)
	{
		foreach (string word in paragraph.Split(' '))
		{
			int from = 0;
			while (word.Length > LongestWord && word.IndexOf('/', from) is var slash and >= 0 && slash + 1 < word.Length)
			{
				yield return (word[from..(slash + 1)], from == 0);
				from = slash + 1;
			}
			yield return (word[from..], from == 0);
		}
	}
}
