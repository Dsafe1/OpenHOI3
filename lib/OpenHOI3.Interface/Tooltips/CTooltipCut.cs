using System;
using System.Text;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// The whole of words that are drawn cut, in the tooltip of what is under the mouse (<c>docs/mechanics/tooltips.md</c>,
/// section 5; <c>uilanguage.md</c>, section 16): by themselves where nothing else is said there, over what is said where
/// that has them not already.
/// </summary>
public static class CTooltipCut
{
	/// <summary>The tooltip with the whole words over it: as a heading where they are one line, else as they are written over a divider.</summary>
	public static CTooltip Over(CTooltip tooltip, string whole)
	{
		whole = CTooltipText.Trim(whole);
		if (CColouredText.Strip(whole).Trim().Length == 0 || Says(tooltip.Text, whole) || Says(tooltip.Delayed, whole))
		{
			return tooltip;
		}
		if (tooltip.Text.Length == 0)
		{
			return tooltip with { Text = whole };
		}
		return tooltip with
		{
			Text = whole.Contains('\n') ? whole + "§W\n" + CTooltipText.Rule + "\n" + tooltip.Text
				: "§Y" + CColouredText.Strip(whole) + "§W\n" + tooltip.Text,
		};
	}

	/// <summary>Whether a text has the words in it already, whatever their case, their colours and where their lines are broken.</summary>
	public static bool Says(string text, string words) => Plain(text).Contains(Plain(words), StringComparison.OrdinalIgnoreCase);

	private static string Plain(string text)
	{
		var plain = new StringBuilder(text.Length);
		bool space = false;
		foreach (char c in CColouredText.Strip(text))
		{
			if (char.IsWhiteSpace(c))
			{
				space = plain.Length > 0;
				continue;
			}
			if (space)
			{
				plain.Append(' ');
				space = false;
			}
			plain.Append(c);
		}
		return plain.ToString();
	}
}
