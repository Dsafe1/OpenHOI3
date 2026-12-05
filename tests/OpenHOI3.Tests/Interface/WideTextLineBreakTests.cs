using OpenHOI3.Interface.Text;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A text of wide characters - Chinese, written with no spaces - is broken between two of them, in each of the three
/// ways a text is broken, against <c>docs/mechanics/interface.md</c>, section 6, <i>Text of another character set</i>.
/// </summary>
public class WideTextLineBreakTests
{
	private const char Wide = '中';
	private const char Comma = '，';
	private const char OpeningBracket = '（';

	private static string Run(int count) => new(Wide, count);

	private static float Ten(string text) => text.Length * 10f;

	private static float One(string text) => text.Length;

	[Fact]
	public void ALineMayBeBrokenBetweenTwoWideCharactersAndBesideOne()
	{
		Assert.True(CWideText.BreaksAfter("中文", 0));
		Assert.True(CWideText.BreaksAfter("a中", 0));
		Assert.True(CWideText.BreaksAfter("中a", 0));
		Assert.False(CWideText.BreaksAfter("ab", 0));
		// Not after the last character, and not where a space or a line break does it.
		Assert.False(CWideText.BreaksAfter("中", 0));
		Assert.False(CWideText.BreaksAfter("中 文", 0));
	}

	[Fact]
	public void NoLineBeginsWithAMarkThatClosesOrEndsWithOneThatOpens()
	{
		Assert.False(CWideText.BreaksAfter(Run(1) + Comma + Run(1), 0));
		Assert.True(CWideText.BreaksAfter(Run(1) + Comma + Run(1), 1));
		Assert.False(CWideText.BreaksAfter(Run(1) + OpeningBracket + Run(1), 1));
		// The mark is looked for past a colour escape.
		Assert.False(CWideText.BreaksAfter(Run(1) + "§!" + Comma, 0));
	}

	[Fact]
	public void ATextDrawnStraightToTheScreenFillsItsLinesWithWideCharacters()
	{
		// A box of 100 holds ten of them.
		Assert.Equal(new[] { Run(10), Run(10), Run(5) }, CFontLineBreak.Break(Run(25), 100f, 0f, Ten));
		// The comma stays with the character before it, which goes over with it.
		Assert.Equal(new[] { Run(9), Run(1) + Comma + Run(2) }, CFontLineBreak.Break(Run(10) + Comma + Run(2), 100f, 0f, Ten));
	}

	[Fact]
	public void ATextBoxsTextBreaksBeforeTheWideCharacterThatBringsTheLineToTheBox()
	{
		// As a word and its space that bring the line to the box break before the word: nine to a line of a hundred.
		Assert.Equal(new[] { Run(9), Run(9), Run(7) }, CTextBoxLineBreak.Break(Run(25), 100f, 0f, Ten));
	}

	[Fact]
	public void ATooltipsTextIsCutBetweenWideCharactersWhereThatKeepsMoreThanTheLastSpace()
	{
		// Room for ten with the spare letter: nine to a line.
		Assert.Equal(new[] { Run(9), Run(9), Run(7) }, CTextLayoutLineBreak.Break(Run(25), 10f, One));
		// A space early in the line does not end it there.
		Assert.Equal(new[] { Run(2) + " " + Run(6), Run(9), Run(5) }, CTextLayoutLineBreak.Break(Run(2) + " " + Run(20), 10f, One));
		// A colour escape takes no room and is not left at a line's end: it begins the next line with what it colours.
		Assert.Equal(new[] { Run(8) + "§Y" + Run(1), Run(3) }, CTextLayoutLineBreak.Break(Run(8) + "§Y" + Run(4), 10f, One));
		Assert.Equal(new[] { Run(9), "§Y" + Run(4) }, CTextLayoutLineBreak.Break(Run(9) + "§Y" + Run(4), 10f, One));
	}

	[Fact]
	public void ATooltipsLineOfWideCharactersKeepsToItsRoomWithTheSpareLetter()
	{
		// Characters of 13 and a spare letter of 9 in a room of 104: an eighth character reaches the limit of 95 and
		// would make 104 and the spare 113, so seven to a line, 91 and the spare 100.
		static float Measured(string text)
		{
			float width = 0f;
			foreach (char c in text)
			{
				width += CWideText.IsWide(c) ? 13f : 9f;
			}
			return width;
		}
		Assert.Equal(new[] { Run(7), Run(7), Run(7), Run(4) }, CTextLayoutLineBreak.Break(Run(25), 104f, Measured));
	}

	[Fact]
	public void ATextWithNoWideCharacterIsBrokenAsItAlwaysWas()
	{
		Assert.Equal(new[] { "aaaa bbbb ", "cc dd" }, CFontLineBreak.Break("aaaa bbbb cc dd", 100f, 0f, Ten));
		Assert.Equal(new[] { "aaa bbb", "ccc" }, CTextLayoutLineBreak.Break("aaa bbb ccc", 10f, One));
		Assert.Equal(new[] { "123456789" }, CTextLayoutLineBreak.Break("123456789", 10f, One));
	}
}
