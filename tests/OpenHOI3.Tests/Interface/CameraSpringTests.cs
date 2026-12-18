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
