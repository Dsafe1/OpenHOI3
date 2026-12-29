using System;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Tests.Sim;

/// <summary>An enhanced game's winters and summers of the century, against <c>docs/mechanics/weather.md</c>, section 1a.</summary>
public class ExtremeSeasonsTests
{
	private static CGameState World(CDate date, uint seed, bool enhanced = true, string chance = "0.2")
	{
		var state = new CGameState(date, new[] { new CProvince(0, "", isSea: false) }, Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			MapWidth = 5616, MapHeight = 2160,
		};
		state.Seed = seed;
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), new[] { EChoice.SouthernSeasons }));
		}
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.ExtremeSeasonChance, CFixedPoint.Parse(chance));
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.HardWinter, CFixedPoint.FromInt(3));
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.HotSummer, CFixedPoint.FromInt(2));
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.ExtremeSeasonCell, CFixedPoint.FromInt(900));
		return state;
	}

	private static CProvince At(int x, int y, bool north = true) => new(1, "p", isSea: false) { CentreX = x, CentreY = y, IsNorthern = north };

	private static long On(uint seed, CProvince province, CDate date) => Of(World(date, seed), province);

	private static long Of(CGameState state, CProvince province)
	{
		return CExtremeSeasons.Warmth(state, province, CSeasonDay.Of(state, province), CWeatherDefines.Of(state));
	}

	[Theory]
	[InlineData(1, -2400, 600)]
	[InlineData(7, 1600, -400)]
	public void One_winter_or_summer_in_five_is_far_from_its_climate_and_the_others_make_up_for_it(int month, long struck, long spared)
	{
		long[] all = Enumerable.Range(1, 400).SelectMany(seed => Enumerable.Range(1936, 15).Select(year =>
			On((uint)(seed * 7919), At(3000, 1500), new CDate(year, month, 15)))).ToArray();

		// Struck, less by the chance that the others are spared by, and between the two on a border.
		Assert.All(all, warmth => Assert.InRange(warmth, Math.Min(struck, spared), Math.Max(struck, spared)));
		Assert.InRange(all.Count(warmth => Math.Abs(warmth - spared) > Math.Abs(struck - spared) / 2) / (double)all.Length, 0.17, 0.23);
		Assert.Contains(struck, all);
		Assert.InRange(all.Average(), -100, 100);
	}

	[Fact]
	public void A_season_holds_from_its_start_to_its_end_across_the_new_year_and_leaves_spring_and_autumn_alone()
	{
		CProvince province = At(3000, 1500);
		for (uint seed = 1; seed < 60; seed++)
		{
			long winter = On(seed, province, new CDate(1941, 1, 15));
			Assert.Equal(winter, On(seed, province, new CDate(1940, 12, 20)));
			Assert.Equal(winter, On(seed, province, new CDate(1941, 2, 15)));
			Assert.Equal(0, On(seed, province, new CDate(1941, 4, 15)));
			Assert.Equal(0, On(seed, province, new CDate(1941, 10, 15)));
		}
	}

	[Fact]
	public void The_south_s_winter_is_its_own()
	{
		CProvince south = At(3000, 300, north: false);
		for (uint seed = 1; seed < 60; seed++)
		{
			long july = On(seed, south, new CDate(1941, 7, 15));
			Assert.InRange(july, -2400, 600);
			Assert.InRange(On(seed, south, new CDate(1941, 1, 15)), -400, 1600);
			Assert.Equal(july, On(seed, south, new CDate(1941, 6, 20)));
		}
	}

	[Fact]
	public void Without_the_defines_or_outside_an_enhanced_game_there_is_none()
	{
		Assert.Equal(0, Of(World(new CDate(1941, 1, 15), 1, enhanced: false), At(3000, 1500)));
		Assert.Equal(0, Of(World(new CDate(1941, 1, 15), 1, chance: "0"), At(3000, 1500)));
	}
}
