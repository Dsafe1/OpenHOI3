using System.Collections.Generic;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// A Strategic Effects row's values in a list that scrolls, an enhanced game's: the names of the two windows the mod
/// declares for it - the list, put into each row over <c>modifier_effect</c>, and a line of it - and the lines the values
/// make. See <c>docs/mechanics/strategiceffects.md</c>, section 8.
/// </summary>
public static class CModifierCardText
{
	/// <summary>The mod's window put into each row, holding the list in the values' place.</summary>
	public const string EffectsWindowName = "openhoi_modifier_effects";

	/// <summary>The list of the values, a line a row, its scrollbar shown where they do not all fit.</summary>
	public const string EffectListName = "modifier_effect_list";

	/// <summary>The mod's window that is a row of the list.</summary>
	public const string EffectLineWindowName = "openhoi_modifier_effect_line";

	/// <summary>The row's text: one value.</summary>
	public const string EffectLineName = "modifier_effect_line";

	/// <summary>
	/// The values as lines, a value a line as <c>modifier_effect</c> writes them: the text cut at each newline, with no
	/// empty line at its end. Each line carries its own colours, as every value's figure is coloured and closed again.
	/// </summary>
	public static List<string> Lines(string effect)
	{
		var lines = new List<string>(effect.Split('\n'));
		while (lines.Count > 0 && lines[^1].Length == 0)
		{
			lines.RemoveAt(lines.Count - 1);
		}
		return lines;
	}
}
