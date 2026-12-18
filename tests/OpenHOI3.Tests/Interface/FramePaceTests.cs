using OpenHOI3.Interface.Map;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>The camera's frame time held to its recent median: <c>docs/mechanics/mapdraw.md</c>, section 9.</summary>
public class FramePaceTests
{
	[Fact]
	public void A_burst_paid_back_after_a_slow_frame_is_held_to_the_usual_frame()
	{
		var pace = new CFramePace();
		for (int i = 0; i < 40; i++)
		{
			Assert.Equal(1 / 180d, pace.Next(1 / 180d), 9);
		}
		// The engine's smoothing pays a slow frame back over the next ones.
		double held = pace.Next(0.0216);
		Assert.Equal(1 / 180d * CFramePace.Allowance, held, 9);
		Assert.Equal(1 / 180d * CFramePace.Allowance, pace.Next(0.00833), 9);
	}

	[Fact]
	public void A_frame_rate_that_falls_and_stays_is_followed()
	{
		var pace = new CFramePace();
		for (int i = 0; i < 40; i++)
		{
			pace.Next(1 / 180d);
		}
		for (int i = 0; i < CFramePace.Window / 2 + 1; i++)
		{
			pace.Next(1 / 60d);
		}
		Assert.Equal(1 / 60d, pace.Next(1 / 60d), 9);
	}

	[Fact]
	public void The_first_frames_are_taken_as_they_come()
	{
		var pace = new CFramePace();
		Assert.Equal(0.02, pace.Next(0.02), 9);
	}
}
