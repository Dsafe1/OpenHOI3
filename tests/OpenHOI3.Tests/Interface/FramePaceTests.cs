using OpenHOI3.Interface.Map;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>The camera's frame time held to its recent median: <c>docs/mechanics/mapdraw.md</c>, section 9.</summary>
public class FramePaceTests
{
	[Fact]
	public void A_slow_frame_and_the_burst_after_it_move_the_camera_about_as_the_frames_before()
	{
		var pace = new CFramePace();
		for (int i = 0; i < 40; i++)
		{
			Assert.Equal(1 / 180d, pace.Next(1 / 180d), 9);
		}
		// The frames kept ready come in a burst after the slow one, and each is shown a refresh like any other.
		foreach (double told in new[] { 0.028, 0.0043, 0.0024, 0.0024, 0.0025, 0.0027, 0.0055, 0.0055 })
		{
			Assert.InRange(pace.Next(told), 1 / 180d * (1 - CFramePace.Allowance), 1 / 180d * (1 + CFramePace.Allowance) + 1e-9);
		}
	}

	[Fact]
	public void What_a_slow_frame_lost_is_made_up()
	{
		var pace = new CFramePace();
		double told = 0, moved = 0;
		for (int i = 0; i < 200; i++)
		{
			double frame = i == 60 ? 0.04 : 1 / 180d;
			told += frame;
			moved += pace.Next(frame);
		}
		Assert.Equal(told, moved, 3);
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
		Assert.InRange(pace.Next(1 / 60d), 1 / 60d, 1 / 60d * (1 + CFramePace.Allowance) + 1e-9);
		for (int i = 0; i < 120; i++)
		{
			pace.Next(1 / 60d);
		}
		Assert.Equal(1 / 60d, pace.Next(1 / 60d), 6);
	}

	[Fact]
	public void The_first_frames_are_taken_as_they_come()
	{
		var pace = new CFramePace();
		Assert.Equal(0.02, pace.Next(0.02), 9);
	}
}
