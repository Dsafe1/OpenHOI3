using System.Text;

namespace OpenHOI3.Sim.Construction;

/// <summary>
/// The player's own words about a unit he orders, an enhanced game's own: kept on its line of the build queue and then on
/// the finished unit until it is placed. Nothing in the game goes by it. See <c>docs/mechanics/buildqueue.md</c>, section 10.
/// </summary>
public static class CProductionNote
{
	/// <summary>The most characters a note holds, an edit box's own most.</summary>
	public const int MostCharacters = 250;

	/// <summary>
	/// What a note may not hold: the characters an edit box refuses, those a text is coloured and filled by among them, and
	/// the backslash, which before the closing quotation mark of a save's string would take the mark into the note.
	/// </summary>
	public const string Refused = "\"§¤£@{}\\";

	/// <summary>
	/// A note as it may be kept, whoever gives it: what it may not hold left out, a line's end or a tab made a space,
	/// nothing at either end, and no longer than the most - a note's own, unless another is given for another text of the
	/// player's.
	/// </summary>
	public static string Clean(string? note, int most = MostCharacters)
	{
		if (string.IsNullOrEmpty(note))
		{
			return "";
		}
		var kept = new StringBuilder(note.Length);
		foreach (char character in note)
		{
			if (character is '\n' or '\t')
			{
				kept.Append(' ');
			}
			// Only the first controls: 0x80 to 0x9F are characters of the game's, the dashes and curly quotes among them.
			else if (character is >= ' ' and not '\x7F' && !Refused.Contains(character))
			{
				kept.Append(character);
			}
		}
		string clean = kept.ToString().Trim(' ');
		return clean.Length <= most ? clean : clean[..most].TrimEnd(' ');
	}
}
