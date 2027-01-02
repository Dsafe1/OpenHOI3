using OpenHOI3.Content.Memory;
using Xunit;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// <c>docs/performance.md</c>, section 61: when the collector's spare room is given back while a game is played - nobody there for
/// a while, much to give, a rest since the last time, and once for each time away.
/// </summary>
public sealed class SpareRoomWatchTests
{
	private const long Mb = 1024 * 1024;
	private const long Much = 900 * Mb + CSpareRoomWatch.LeastSpare;

	/// <summary>A watch begun at nought with 900 MB held, its first rest over by <paramref name="later"/>.</summary>
	private static CSpareRoomWatch Begun(out double later)
	{
		later = CSpareRoomWatch.RestSeconds + 1;
		return new CSpareRoomWatch(0, 900 * Mb);
	}

	[Fact]
	public void ItIsDueOnceThePlayerHasBeenAwayForAWhile()
	{
		CSpareRoomWatch watch = Begun(out double t);
		Assert.False(watch.Due(t, true, () => Much));
		Assert.False(watch.Due(t + CSpareRoomWatch.AwaySeconds - 0.1, true, () => Much));
		Assert.True(watch.Due(t + CSpareRoomWatch.AwaySeconds, true, () => Much));
	}

	[Fact]
	public void ATouchBeginsTheWaitAgain()
	{
		CSpareRoomWatch watch = Begun(out double t);
		watch.Due(t, true, () => Much);
		Assert.False(watch.Due(t + 9, false, () => Much));
		Assert.False(watch.Due(t + 12, true, () => Much));
		Assert.False(watch.Due(t + 11 + CSpareRoomWatch.AwaySeconds, true, () => Much));
		Assert.True(watch.Due(t + 12 + CSpareRoomWatch.AwaySeconds, true, () => Much));
	}

	[Fact]
	public void NothingIsDoneForLittleAndTheCollectorIsAskedOnce()
	{
		CSpareRoomWatch watch = Begun(out double t);
		int asked = 0;
		long Little()
		{
			asked++;
			return Much - Mb;
		}
		for (int second = 0; second < 600; second++)
		{
			Assert.False(watch.Due(t + second, true, Little));
		}
		Assert.Equal(1, asked);
	}

	[Fact]
	public void OnceForEachTimeAwayAndNotBeforeARest()
	{
		CSpareRoomWatch watch = Begun(out double t);
		watch.Due(t, true, () => Much);
		Assert.True(watch.Due(t + CSpareRoomWatch.AwaySeconds, true, () => Much));
		watch.Given(t + CSpareRoomWatch.AwaySeconds + 1, 900 * Mb);
		Assert.False(watch.Due(t + 5000, true, () => Much));

		// Away again, soon after a second giving back: only as the rest is over, however long the player is away.
		watch.Given(t + 5000, 900 * Mb);
		Assert.False(watch.Due(t + 5001, false, () => Much));
		Assert.False(watch.Due(t + 5002, true, () => Much));
		Assert.False(watch.Due(t + 5000 + CSpareRoomWatch.RestSeconds - 1, true, () => Much));
		Assert.True(watch.Due(t + 5000 + CSpareRoomWatch.RestSeconds, true, () => Much));
	}

	[Fact]
	public void WhatTheLastTimeLeftIsTheMeasure()
	{
		CSpareRoomWatch watch = Begun(out double t);
		watch.Given(t, Much);
		t += CSpareRoomWatch.RestSeconds;
		watch.Due(t, true, () => Much);
		Assert.False(watch.Due(t + CSpareRoomWatch.AwaySeconds, true, () => Much));
	}
}
