using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>The camera's spring under a mod's map look (mapdraw.md, section 9).</summary>
public class CameraSpringTests
{
	private static (float Value, float Speed, int Frames) Run(float from, float to, float time, float seconds, float near)
	{
		float value = from, speed = 0f;
		int frames = 0;
		while (!CCameraSpring.Settled(value, to, speed, near) && frames < 10000)
		{
			value = CCameraSpring.Step(value, to, ref speed, time, seconds);
			frames++;
		}
		return (value, speed, frames);
	}

	[Fact]
	public void It_starts_slowly_rather_than_at_full_speed()
	{
		float speed = 0f;
		float first = CCameraSpring.Step(0f, 100f, ref speed, 0.2f, 1f / 60f);
		// The original's ease takes 0.197 of the gap in its first frame; the spring a small part of that.
		Assert.InRange(first, 0.01f, 5f);
		float second = CCameraSpring.Step(first, 100f, ref speed, 0.2f, 1f / 60f);
		Assert.True(second - first > first, "it gathers speed");
	}

	[Fact]
	public void It_never_goes_past_the_place()
	{
		float value = 0f, speed = 0f;
		for (int i = 0; i < 600; i++)
		{
			value = CCameraSpring.Step(value, 100f, ref speed, 0.16f, 1f / 144f);
			Assert.True(value <= 100f);
		}
		Assert.Equal(100f, value, 2);
	}

	/// <summary>The wheel's notches played into the zoom's law at 180 frames a second: each frame's speed.</summary>
	private static List<float> Zoomed(params (int Frame, float Wanted)[] notches)
	{
		var speeds = new List<float>();
		float at = 0f, lead = 0f, speed = 0f, wanted = 0f;
		for (int frame = 0; frame < 400; frame++)
		{
			foreach ((int when, float to) in notches)
			{
				wanted = when == frame ? to : wanted;
			}
			lead = CCameraSpring.Lead(lead, wanted, 1 / 180f);
			at = CCameraSpring.Step(at, lead, ref speed, CCameraSpring.ZoomSeconds, 1 / 180f);
			speeds.Add(speed);
		}
		Assert.Equal(wanted, at, 3);
		return speeds;
	}

	[Fact]
	public void The_wheel_turned_round_on_the_way_changes_the_zooms_speed_without_a_jerk()
	{
		List<float> speeds = Zoomed((0, 0.5f), (20, 0.1f), (40, 0.6f), (60, 0.2f));
		float most = speeds.Max(System.MathF.Abs);
		for (int frame = 1; frame < speeds.Count; frame++)
		{
			Assert.InRange(System.MathF.Abs(speeds[frame] - speeds[frame - 1]), 0f, most * 0.12f);
		}
	}

	[Fact]
	public void It_takes_about_the_same_time_at_any_frame_rate()
	{
		var slow = Run(0f, 100f, 0.2f, 1f / 30f, 0.05f);
		var fast = Run(0f, 100f, 0.2f, 1f / 240f, 0.05f);
		float slowSeconds = slow.Frames / 30f, fastSeconds = fast.Frames / 240f;
		Assert.InRange(slowSeconds, 0.6f, 1.6f);
		Assert.InRange(fastSeconds / slowSeconds, 0.8f, 1.25f);
	}
}
