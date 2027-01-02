using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Effects;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>The guns over a city (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public class UiGunfireTests
{
	private static readonly CUiRect Sky = new(100, 50, 1000, 400);

	private sealed class Lights : IUiLights
	{
		public List<(double X, double Y, double Radius, CUiRgba Colour)> Glows { get; } = new();

		public List<(double Y, double ToY, CUiRgba To)> Streaks { get; } = new();

		public void Glow(double x, double y, double radius, CUiRgba colour) => Glows.Add((x, y, radius, colour));

		public void Streak(double fromX, double fromY, double toX, double toY, double half, CUiRgba from, CUiRgba to) => Streaks.Add((fromY, toY, to));
	}

	private static Lights After(CUiGunfire guns, double seconds)
	{
		for (double at = 0; at < seconds; at += 0.02)
		{
			guns.Advance(0.02, Sky);
		}
		var lights = new Lights();
		guns.Draw(lights);
		return lights;
	}

	[Theory]
	[InlineData("flak")]
	[InlineData("tracers")]
	[InlineData("horizon_flashes")]
	public void One_that_opens_is_going_at_once_and_one_that_does_not_waits(string kind)
	{
		Assert.NotEmpty(After(new CUiGunfire(kind, new Random(1)) { Opens = true }, 0.12).Glows);
		Assert.Empty(After(new CUiGunfire(kind, new Random(1)) { Rate = 0.3 }, 0.12).Glows);
	}

	[Theory]
	[InlineData("flak")]
	[InlineData("tracers")]
	[InlineData("horizon_flashes")]
	public void With_no_rate_what_it_opened_with_goes_and_nothing_follows(string kind)
	{
		var guns = new CUiGunfire(kind, new Random(1)) { Opens = true, Rate = 0 };
		After(guns, 0.12);
		Assert.True(guns.Count > 0);
		After(guns, 6);
		Assert.Equal(0, guns.Count);
	}

	[Fact]
	public void The_same_dice_give_the_same_sky()
	{
		Lights one = After(new CUiGunfire("flak", new Random(7)) { Rate = 2 }, 4), other = After(new CUiGunfire("flak", new Random(7)) { Rate = 2 }, 4);
		Assert.NotEmpty(one.Glows);
		Assert.Equal(one.Glows, other.Glows);
	}

	[Fact]
	public void Rounds_climb_from_the_foot_and_a_shorter_reach_keeps_them_lower()
	{
		Lights high = After(new CUiGunfire("tracers", new Random(3)) { Opens = true, Rate = 0 }, 1), low = After(new CUiGunfire("tracers", new Random(3)) { Opens = true, Rate = 0, Reach = 220 }, 1);
		Assert.NotEmpty(high.Streaks);
		Assert.All(high.Streaks, streak => Assert.True(streak.ToY <= streak.Y));
		Assert.True(high.Streaks.ConvertAll(streak => streak.ToY).Min() < low.Streaks.ConvertAll(streak => streak.ToY).Min() - 200);
	}

	[Fact]
	public void Its_light_is_tinted_and_made_weaker_and_the_smoke_of_a_burst_is_not()
	{
		var guns = new CUiGunfire("horizon_flashes", new Random(1)) { Opens = true, Tint = new CUiRgba(0, 1, 0, 1), Amount = 0.5 };
		Assert.All(After(guns, 0.1).Glows, glow => Assert.True(glow.Colour is { R: 0, G: > 0, B: 0, A: <= 0.07 }));
	}
}
