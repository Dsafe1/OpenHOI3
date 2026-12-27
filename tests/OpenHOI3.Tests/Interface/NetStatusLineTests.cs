using OpenHOI3.Interface.Multiplayer;

namespace OpenHOI3.Tests.Interface;

/// <summary>When the line that says what a game between machines waits for is shown (<c>docs/multiplayer.md</c>, section 13).</summary>
public class NetStatusLineTests
{
	[Fact]
	public void AFigureThatMovesIsShownOnceTheLineHasStoodASecond()
	{
		var line = new CNetStatusLine();
		for (ulong at = 0; at < 1000; at += 100)
		{
			Assert.Equal("", line.Take($"Sending the game to First ({at / 100}%)", 5000 + at));
		}
		Assert.Equal("Sending the game to First (10%)", line.Take("Sending the game to First (10%)", 6000));
		Assert.Equal("Sending the game to First (11%)", line.Take("Sending the game to First (11%)", 6016));
		Assert.Equal("Sending the game to First (loading)", line.Take("Sending the game to First (loading)", 6032));
	}

	[Fact]
	public void AWaitOfAFewFramesIsNotShown()
	{
		var line = new CNetStatusLine();
		for (ulong at = 0; at < 5000; at += 32)
		{
			Assert.Equal("", line.Take("Waiting for First", at));
			Assert.Equal("", line.Take("", at + 16));
		}
	}

	[Fact]
	public void OtherWordsBeforeItIsShownBeginTheSecondAgain()
	{
		var line = new CNetStatusLine();
		line.Take("Waiting for First", 0);
		Assert.Equal("", line.Take("Waiting for Second", 900));
		Assert.Equal("", line.Take("Waiting for Second", 1100));
		Assert.Equal("Waiting for Second", line.Take("Waiting for Second", 1900));
	}

	[Theory]
	[InlineData("First (9%)", "First (10%)", true)]
	[InlineData("First (9%)", "First (loading)", false)]
	[InlineData("First", "Second", false)]
	[InlineData("", "First", false)]
	[InlineData("", null, false)]
	public void TheFiguresAloneAreLeftOut(string one, string? other, bool same)
	{
		Assert.Equal(same, CNetStatusLine.SameWords(one, other));
	}
}
