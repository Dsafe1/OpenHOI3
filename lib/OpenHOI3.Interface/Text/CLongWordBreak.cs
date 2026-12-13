using System;
using System.Collections.Generic;
using System.Text;

namespace OpenHOI3.Interface.Text;

/// <summary>
/// A word too wide for its box broken into pieces that fit, a newline between them - ours, for a box whose font breaks only
/// at spaces and leaves a first word of any width whole (<see cref="CFontLineBreak"/>), as an unlocalised key such as
/// <c>game_balance_tech_stage_2_cooldown</c> is one word. Each piece is cut after its last underscore or hyphen that leaves
/// it fitting, else after the last character that does; a word that fits, and every space, is left as it is. Colour
/// escapes take no room and are never cut. See <c>docs/mechanics/strategiceffects.md</c>, section 8.
/// </summary>
public static class CLongWordBreak
{
	/// <param name="text">The text, colour escapes and all.</param>
	/// <param name="width">How wide a line of the box may be.</param>
	/// <param name="measure">How wide a run of text is drawn, without its colour escapes.</param>
	public static string Break(string text, float width, Func<string, float> measure)
	{
		if (width <= 0f)
		{
			return text;
		}
		var result = new StringBuilder(text.Length + 8);
		int start = 0;
		while (start < text.Length)
		{
			int end = start;
			while (end < text.Length && text[end] is not (' ' or '\n'))
			{
				end++;
			}
			string word = text[start..end];
			result.Append(measure(CColouredText.Strip(word)) > width ? string.Join("\n", Pieces(word, width, measure)) : word);
			if (end < text.Length)
			{
				result.Append(text[end]);
			}
			start = end + 1;
		}
		return result.ToString();
	}

	/// <summary>A word too wide cut into pieces that fit, each at least a character.</summary>
	private static List<string> Pieces(string word, float width, Func<string, float> measure)
	{
		var pieces = new List<string>();
		int from = 0;
		while (from < word.Length)
		{
			int fits = from;
			int lastMark = -1;
			int at = from;
			while (at < word.Length)
			{
				// A colour escape goes with the letter after it.
				int next = word[at] == CColouredText.Escape && at + 1 < word.Length ? at + 2 : at + 1;
				if (measure(CColouredText.Strip(word[from..next])) > width && fits > from)
				{
					break;
				}
				fits = next;
				if (word[at] is '_' or '-')
				{
					lastMark = next;
				}
				at = next;
			}
			int cut = fits >= word.Length ? word.Length : lastMark > from ? lastMark : fits;
			pieces.Add(word[from..cut]);
			from = cut;
		}
		return pieces;
	}
}
