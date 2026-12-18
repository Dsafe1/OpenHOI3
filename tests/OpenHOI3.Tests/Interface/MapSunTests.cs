using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>The sun and the lights of an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9).</summary>
public class MapSunTests
{
	[Fact]
	public void The_sun_is_over_Greenwich_at_noon_and_over_the_dateline_at_midnight()
	{
		Assert.Equal(0f, CMapSun.OverheadLongitude(12f), 3);
		Assert.Equal(-90f, CMapSun.OverheadLongitude(18f), 3);
		Assert.Equal(180f, System.Math.Abs(CMapSun.OverheadLongitude(0f)), 3);
	}

	[Fact]
	public void The_declination_follows_the_seasons()
	{
		Assert.InRange(CMapSun.Declination(CMapSun.DayOfYear(6, 21)), 23f, 23.5f);
		Assert.InRange(CMapSun.Declination(CMapSun.DayOfYear(12, 21)), -23.5f, -23f);
		Assert.InRange(CMapSun.Declination(CMapSun.DayOfYear(3, 21)), -0.5f, 0.5f);
	}

	[Fact]
	public void It_is_night_in_London_at_midnight_and_day_at_noon()
	{
		float declination = CMapSun.Declination(1);
		Assert.True(CMapSun.Elevation(51.5f, 0f, CMapSun.OverheadLongitude(0f), declination) < 0f);
		Assert.True(CMapSun.Elevation(51.5f, 0f, CMapSun.OverheadLongitude(12f), declination) > 0f);
	}

	[Fact]
	public void A_place_lights_the_texels_about_it_and_not_far_ones()
	{
		var places = new List<(Vector2, float, int)> { (new Vector2(200, 120), 1f, 7) };
		byte[] lights = CNightLights.Make(400, 240, places, out int w, out int h);
		Assert.Equal(200, w);
		Assert.Equal(120, h);
		Assert.True(lights[60 * w + 100] > 100);
		Assert.Equal(0, lights[5 * w + 5]);
		Assert.Equal(lights, CNightLights.Make(400, 240, places, out _, out _));
	}
}
