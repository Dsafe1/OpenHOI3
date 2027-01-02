using System;
using System.Numerics;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>The camera taken to a place (mapdraw.md, section 9).</summary>
public class CameraGlideTests
{
	private static CCameraGlide Far(float? heightTo = null) => new(new Vector2(100, 200), new Vector2(1100, 700), 300f, heightTo, screens: 4f);

	[Fact]
	public void It_ends_on_the_place_whatever_shifted_it_on_the_way()
	{
		CCameraGlide glide = Far();
		for (int frame = 0; frame < 200 && !glide.Over; frame++)
		{
			glide.Step(1 / 60f);
			glide.Shift(new Vector2(3f, -5f));
		}
		Assert.True(glide.Over);
		Assert.Equal(new Vector2(1100, 700), glide.Place);
	}

	[Fact]
	public void It_leaves_the_height_to_a_zoom_and_lifts_what_that_has_come_to()
	{
		CCameraGlide glide = Far();
		float most = 0f;
		while (!glide.Over)
		{
			glide.Step(1 / 60f);
			glide.Height *= 0.98f;                               // a zoom going on under it
			most = MathF.Max(most, glide.Shown / glide.Height);
		}
		Assert.InRange(most, 1.3f, 1.35f);                       // 0.12 for each of the 2.8 screens past 1.2
		Assert.Equal(glide.Height, glide.Shown, 2);
		Assert.True(glide.Height < 200f);
	}

	[Fact]
	public void It_comes_to_a_height_asked_for_until_the_wheel_takes_it()
	{
		CCameraGlide glide = Far(heightTo: 100f);
		while (!glide.Over)
		{
			glide.Step(1 / 60f);
		}
		Assert.Equal(100f, glide.Shown, 2);

		glide = Far(heightTo: 100f);
		for (int frame = 0; frame < 15; frame++)
		{
			glide.Step(1 / 60f);
		}
		float left = glide.Height;
		glide.LeaveHeight();
		glide.Step(1 / 60f);
		Assert.Null(glide.HeightTo);
		Assert.Equal(left, glide.Height);
	}

	[Fact]
	public void Its_lift_starts_and_ends_without_a_knock()
	{
		CCameraGlide glide = Far();
		Assert.Equal(0f, glide.HeightSpeed(lifted: true), 3);
		while (!glide.Over)
		{
			glide.Step(1 / 60f);
		}
		Assert.Equal(0f, glide.HeightSpeed(lifted: true), 3);
	}

	[Theory]
	[InlineData(null)]
	[InlineData(100f)]
	public void The_speed_it_tells_is_that_of_the_height_it_shows(float? heightTo)
	{
		CCameraGlide glide = Far(heightTo);
		glide.Step(0.03f);
		glide.Step(0.03f);
		glide.Step(0.03f);
		for (int frame = 0; frame < 40; frame++)
		{
			float before = glide.Shown;
			float told = glide.HeightSpeed(lifted: true);
			glide.Step(0.002f);
			told = (told + glide.HeightSpeed(lifted: true)) / 2f;
			Assert.Equal(told, MathF.Log(glide.Shown / before) / 0.002f, 1);
		}
	}
}
