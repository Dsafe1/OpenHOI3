using OpenHOI3.Interface.Text;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// An enhanced game's search in the Strategic Effects window (<c>docs/mechanics/strategiceffects.md</c>, section 9): a
/// window the mod declares and the engine puts into the original's, with a box to type in. While something other than
/// spaces is typed, each view keeps only the rows whose name, or one of whose values as the row writes it, holds the
/// text - in the order the view had without the search.
/// </summary>
public static class CModifierSearch
{
	/// <summary>The search, put into <c>modifier_window</c> where it is declared.</summary>
	public const string WindowName = "openhoi_modifier_search";

	/// <summary>The box the text is typed into.</summary>
	public const string TextName = "search_text";

	/// <summary>What the box is for, in the mod's words: an element shown while nothing is typed. A mod may leave it out.</summary>
	public const string HintName = "search_hint";

	/// <summary>The keys that list the triggered modifiers in force alone, and those that are not. A mod may leave them out.</summary>
	public const string ActiveName = "only_active";
	public const string InactiveName = "only_inactive";

	/// <summary>Whether the search narrows the list: something other than spaces was typed.</summary>
	public static bool Narrows(string typed) => typed.Trim().Length != 0;

	/// <summary>
	/// Whether a row is kept: the text, its spaces at either end taken off, is found in the row's name or in its values
	/// as the row writes them - a value's own name, the colon, its sign and figure, the colours aside - with no regard to
	/// capitals or accents. Every row is kept where the search does not narrow.
	/// </summary>
	/// <param name="typed">What the box holds.</param>
	/// <param name="name">The row's <c>modifier_name</c>.</param>
	/// <param name="effect">The row's <c>modifier_effect</c>, its colour escapes in it.</param>
	public static bool Passes(string typed, string name, string effect)
	{
		if (!Narrows(typed))
		{
			return true;
		}
		string text = typed.Trim();
		return CSearchMatch.Holds(CColouredText.Strip(name), text) || CSearchMatch.Holds(CColouredText.Strip(effect), text);
	}
}
