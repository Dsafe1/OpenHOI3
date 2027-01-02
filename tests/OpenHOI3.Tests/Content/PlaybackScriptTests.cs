using OpenHOI3.Content.Replays;
using Xunit;

namespace OpenHOI3.Tests.Content;

/// <summary>The developer switches' script in a playback: one for the run, across the sessions it goes through (docs/replay.md, section 18).</summary>
public class PlaybackScriptTests
{
	private sealed record CSession(string Name);

	[Fact]
	public void TheScriptBegunInOneSessionGoesOnInTheNextAndIsNotBegunAgain()
	{
		var first = new CSession("first");
		var second = new CSession("back at the start");
		var script = new CPlaybackScript<CSession>();
		script.TakeOver(first);
		Assert.True(script.Begin());
		Assert.Same(first, script.Session);

		script.GiveWay();
		Assert.True(script.Waits);
		Assert.Null(script.Session);

		script.TakeOver(second);
		Assert.False(script.Waits);
		Assert.Same(second, script.Session);
		Assert.False(script.Begin());
	}

	[Fact]
	public void ASessionThatCouldNotBeMadeIsNotWaitedFor()
	{
		var script = new CPlaybackScript<CSession>();
		script.TakeOver(new CSession("first"));
		script.Begin();
		script.GiveWay();
		script.Fail();
		Assert.False(script.Waits);
		Assert.Null(script.Session);
	}

	[Fact]
	public void EverySwitchIsASessionsUntilTheScriptHasBegun()
	{
		var script = new CPlaybackScript<CSession>();
		script.TakeOver(new CSession("first"));
		// Days run by a switch cross into the next recording before any step: the session after runs the switches for itself.
		script.GiveWay();
		script.TakeOver(new CSession("second"));
		Assert.True(script.Takes("--days=60"));
		Assert.True(script.Takes("--click=w2"));

		script.Begin();
		Assert.False(script.Takes("--days=60"));
		Assert.False(script.Takes("--run"));
		Assert.False(script.Takes("--click=w2"));
		Assert.False(script.Takes("--screenshot=/tmp/end.png"));
		Assert.True(script.Takes("--hash"));
		Assert.True(script.Takes("--perf=60"));
	}
}
