namespace OpenHOI3.Interface.Text;

/// <summary>
/// Where a line may be broken in a text written without spaces - Chinese, as a game of that character set has it
/// (<c>docs/mechanics/interface.md</c>, section 6, <i>Text of another character set</i>). The original breaks at spaces
/// alone, and a Chinese paragraph has none for a hundred characters and more. *Ours*: how a patched original breaks one
/// was not read. A line may be broken between two characters where either is a wide one - an ideograph, a kana, a
/// full-width form - but not before a mark that closes or after one that opens, so that no line begins with a comma or
/// a full stop.
/// </summary>
public static class CWideText
{
	private const string Closing = "，。、；：？！）」』】》〉”’…％．";
	private const string Opening = "（「『【《〈“‘";

	/// <summary>Whether a character is a wide one: an ideograph, a kana, a full-width form or their punctuation.</summary>
	public static bool IsWide(char c)
	{
		return c >= '\u2E80' && (c <= '\u9FFF' || (c >= '\uF900' && c <= '\uFAFF') || (c >= '\uFE30' && c <= '\uFE4F')
			|| (c >= '\uFF00' && c <= '\uFFEF'));
	}

	/// <summary>
	/// Whether a text held a character a byte begins with two bytes of 0x80 or above. A Chinese game's text is held as
	/// its bytes, and a Chinese character's two are both such bytes: what words a text and would change its first
	/// letter's case leaves such a text alone, where raising or lowering the first byte would make another character of
	/// it. A Western text begins with two accented letters next to never.
	/// </summary>
	public static bool BeginsWithPair(string text)
	{
		return text.Length > 1 && text[0] is >= '\u0080' and <= 'ÿ' && text[1] is >= '\u0080' and <= 'ÿ';
	}

	/// <summary>
	/// Whether a line may be broken after the character at <paramref name="at"/>, which is one that is drawn - not a
	/// colour escape's sign or letter. The character drawn next is looked for past any colour escapes between.
	/// </summary>
	public static bool BreaksAfter(string text, int at)
	{
		char c = text[at];
		if (c is ' ' or '\n' or '\r' || Opening.Contains(c))
		{
			return false;
		}
		int next = at + 1;
		while (next + 1 < text.Length && text[next] == CColouredText.Escape)
		{
			next += 2;
		}
		if (next >= text.Length)
		{
			return false;
		}
		char following = text[next];
		if (following is ' ' or '\n' or '\r' || Closing.Contains(following))
		{
			return false;
		}
		return IsWide(c) || IsWide(following);
	}

	/// <summary>
	/// The longest stretch from a text's start, of <paramref name="most"/> characters at most and less than all of it,
	/// that a line may be broken after; nought where there is none. A colour escape is never parted from its letter, nor
	/// left at a line's end.
	/// </summary>
	public static int LastBreakWithin(string text, int most)
	{
		for (int length = System.Math.Min(most, text.Length - 1); length >= 1; length--)
		{
			if (text[length - 1] == CColouredText.Escape || (length >= 2 && text[length - 2] == CColouredText.Escape))
			{
				continue;
			}
			if (BreaksAfter(text, length - 1))
			{
				return length;
			}
		}
		return 0;
	}

	/// <summary>
	/// A line of text as the pieces a window lays out one after another and wraps between: a piece ends after each space,
	/// which it keeps, and wherever <see cref="BreaksAfter"/> lets a line be broken between two characters. A text with no
	/// wide character is cut at its spaces alone, as it always was. Empty pieces are none.
	/// </summary>
	public static string[] Pieces(string line)
	{
		var pieces = new System.Collections.Generic.List<string>();
		int start = 0;
		for (int at = 0; at < line.Length; at++)
		{
			if (line[at] == ' ' || BreaksAfter(line, at))
			{
				pieces.Add(line[start..(at + 1)]);
				start = at + 1;
			}
		}
		if (start < line.Length)
		{
			pieces.Add(line[start..]);
		}
		return pieces.ToArray();
	}
}
