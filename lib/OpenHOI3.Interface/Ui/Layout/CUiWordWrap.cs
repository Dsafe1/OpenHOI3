using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// Breaks a text into lines greedily by words (<c>docs/mechanics/uilanguage.md</c>, section 10.1, step 3), for a measure
/// that has no shaping of its own - the check's and the tests': a word goes on the line while the line holds it; a word
/// wider than the whole line stands alone on its line and runs past it; a trailing space is not counted. A newline in
/// the text breaks the line where it stands.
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
			foreach (string word in paragraph.Split(' '))
			{
				string tried = line.Length == 0 ? word : line + " " + word;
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
		return lines;
	}

	/// <summary>The widest word's width: a text's least.</summary>
	public static double WidestWord(string text, Func<string, double> width)
	{
		double widest = 0;
		foreach (string word in text.Split(' ', '\n'))
		{
			widest = Math.Max(widest, width(word));
		}
		return widest;
	}
}
