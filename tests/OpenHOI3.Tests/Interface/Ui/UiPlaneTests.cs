using System;
using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Ui.Groups;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// The in-game interface's plane (<c>docs/mechanics/uilanguage.md</c>, section 15.3): it leans as the camera moves, comes to
/// rest exactly, covers the screen however it is turned, and what a window is drawn through is the perspective at its place.
/// </summary>
public class UiPlaneTests
{
	private static readonly CHudPlaneLook Look = new() { Pitch = 0.085f, PitchSway = 0.045f, YawSway = 0.06f, Push = 0.012f, Sway = 7f };

	private static CUiPlaneMotion Moved(double let = 1)
	{
		var plane = new CUiPlaneMotion(Look);
		for (int i = 0; i < 60; i++)
		{
			plane.Advance(new Vector3(i * 40, i * 10, 1 + i * 0.02f), 1 / 60.0, let, 1920, 1080);
		}
		return plane;
	}

	[Fact]
	public void It_leans_as_the_camera_moves_and_comes_to_rest_exactly()
	{
		CUiPlaneMotion plane = Moved();
		Assert.True(plane.Pose.Yaw > 0.02 && plane.Pose.Pitch > 0 && plane.Pose.X < -2, plane.Pose.ToString());
		var still = new Vector3(59 * 40, 590, 1 + 59 * 0.02f);
		int frames = 0;
		while (plane.Advance(still, 1 / 60.0, 1, 1920, 1080))
		{
			Assert.True(++frames < 400, "it never settles");
		}
		Assert.Equal(CUiPlanePose.Rest, plane.Pose);
		Assert.False(plane.Advance(still, 1 / 60.0, 1, 1920, 1080));
	}

	[Fact]
	public void A_player_who_lets_none_of_it_sees_none_and_no_camera_is_no_motion()
	{
		Assert.Equal(CUiPlanePose.Rest, Moved(let: 0).Pose);
		var plane = new CUiPlaneMotion(Look);
		Assert.False(plane.Advance(Vector3.Zero, 0.1, 1, 1920, 1080));
		Assert.False(plane.Advance(new Vector3(5000, 5000, 1), 0.1, 1, 1920, 1080));     // the camera come up: no leap felt
	}

	[Fact]
	public void It_is_the_same_at_any_frame_rate()
	{
		CUiPlanePose Run(int rate)
		{
			var plane = new CUiPlaneMotion(Look);
			for (int i = 0; i <= rate; i++)
			{
				plane.Advance(new Vector3(1200f * i / rate, 0, 1), 1.0 / rate, 1, 1920, 1080);
			}
			return plane.Pose;
		}
		Assert.Equal(Run(60).Yaw, Run(180).Yaw, 3);
	}

	[Theory]
	[InlineData(0.085, 0)]
	[InlineData(-0.1, 0.06)]
	[InlineData(0.04, -0.06)]
	public void Turned_it_covers_the_screen(double pitch, double yaw)
	{
		double push = CUiPlaneMotion.Cover(pitch, yaw, 1920, 1080);
		Assert.InRange(push, 0, 0.12);
		foreach ((float x, float y) in new[] { (-960f, -540f), (960f, -540f), (960f, 540f), (-960f, 540f) })
		{
			Vector2 seen = CHudTilt.Forward(new Vector2(x, y), 1080, (float)pitch, (float)yaw, (float)push + 0.0005f);
			Assert.True(Math.Abs(seen.X) >= 959.5 && Math.Abs(seen.Y) >= 539.5, $"{seen} for {x}, {y}");
		}
	}

	[Fact]
	public void A_window_as_wide_as_the_screen_is_within_a_unit_of_the_perspective()
	{
		var pose = new CUiPlanePose(0.06, 0.05, 0.05, -4, 2);
		CUiPlaneLean lean = CUiPlaneMotion.At(pose, 960, 50, 1920, 1080);
		foreach (double x in new List<double> { 0, 480, 960, 1440, 1920 })
		{
			(double X, double Y) at = lean.Apply(x, 50);
			Vector2 true_ = CHudTilt.Forward(new Vector2((float)x - 960, 50 - 540), 1080, 0.06f, 0.05f, 0.05f);
			Assert.InRange(at.Y - (true_.Y + 540 + 2), -1.0, 1.0);
		}
		Assert.Equal(CUiPlaneLean.None, CUiPlaneMotion.At(CUiPlanePose.Rest, 300, 300, 1920, 1080));
	}

	[Fact]
	public void A_mod_tunes_it_in_its_hud_file_and_one_that_does_not_has_none()
	{
		var warned = new List<string>();
		CHudLook look = CHudLookReader.Parse("plane = { pitch = 0.085 pitch_sway = 0.045 yaw_sway = 0.06 push = 0.012 sway = 7 }", warned.Add);
		Assert.Empty(warned);
		Assert.Equal(0.085f, look.Plane!.Pitch);
		Assert.Equal(7f, look.Plane.Sway);
		Assert.Null(CHudLookReader.Parse("short_manpower = yes", warned.Add).Plane);
	}
}
