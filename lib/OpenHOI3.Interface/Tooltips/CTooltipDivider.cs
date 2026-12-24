using System.Collections.Generic;
using System.Text;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// The dividers of a tooltip's text, where a mod declares the box's look in the interface language: a line of nothing but
/// dashes - the original's fourteen (<see cref="CTooltipText.Rule"/>), or a localisation's own - is a line drawn across
/// the box in their place. Without such a look the dashes are written, as the original writes them. See
/// <c>docs/mechanics/tooltips.md</c>, section 3.
/// </summary>
public static class CTooltipDivider
{
	/// <summary>What stands for a divider in the text as it is laid out: record separator.</summary>
	public const char Mark = '\u001E';

	/// <summary>The fewest dashes that are a divider and not words.</summary>
	public const int FewestDashes = 6;

	/// <summary>
	/// The text with each line of dashes a <see cref="Mark"/>, the line's colour escapes kept with it, since a colour runs
	/// on over a line. One divider for several under one another, and none before the first words or after the last. A text
	/// with no such line comes back as it is.
	/// </summary>
	public static string Marked(string text)
	{
		if (!text.Contains(new string('-', FewestDashes), System.StringComparison.Ordinal))
		{
			return text;
		}
		var laid = new List<string>();
		string held = "";                                   // the escapes of the dividers since the last words
		bool divided = false, any = false;
		int empty = 0;                                      // the empty lines after them
		foreach (string line in text.Split('\n'))
		{
			if (IsDashes(line))
			{
				any = true;
				held += Escapes(line);
				divided = true;
				empty = 0;
				continue;
			}
			if (divided && CColouredText.Strip(line).Trim().Length == 0)
			{
				held += Escapes(line);
				empty++;
				continue;
			}
			if (divided && laid.Count > 0)
			{
				laid.Add(Mark + held);
				held = "";
				for (; empty > 0; empty--)
				{
					laid.Add("");
				}
			}
			laid.Add(held + line);
			held = "";
			divided = false;
			empty = 0;
		}
		return any ? string.Join('\n', laid) : text;
	}

	/// <summary>Whether a laid-out line stands for a divider, whatever escapes the layout put in front of it.</summary>
	public static bool Is(string line) => line.IndexOf(Mark) >= 0;

	private static bool IsDashes(string line)
	{
		string plain = CColouredText.Strip(line).Trim();
		return plain.Length >= FewestDashes && plain.Trim('-').Length == 0;
	}

	private static string Escapes(string line)
	{
		var kept = new StringBuilder();
		for (int index = 0; index + 1 < line.Length; index++)
		{
			if (line[index] == CColouredText.Escape)
			{
				kept.Append(line, index++, 2);
			}
		}
		return kept.ToString();
	}
}
