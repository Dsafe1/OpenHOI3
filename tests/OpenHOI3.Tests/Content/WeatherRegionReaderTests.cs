using System.Collections.Generic;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Tests.Content;

/// <summary><c>map/openhoi_weather_regions.txt</c>, read as <c>docs/mechanics/weather.md</c>, section 1a, has it.</summary>
public class WeatherRegionReaderTests
{
	private static readonly CClimateSeason Temperate = new("temperate", 7, CFixedPoint.FromInt(20), CFixedPoint.FromInt(10),
		CFixedPoint.FromInt(0), CFixedPoint.FromInt(-5), new CClimateFigure(300, 1000), new CClimateFigure(10000, 0),
		new CClimateFigure(8000, 9000));

	[Fact]
	public void A_region_s_provinces_take_its_figures_and_keep_their_climate_s_temperatures_and_the_rest()
	{
		var climates = new CClimateSeason?[256];
		climates[7] = Temperate;
		// Provinces 0 to 5: 1 to 4 painted with the climate, 5 with none of the file's.
		var indices = new List<int> { 0, 7, 7, 7, 7, 3 };
		var problems = new List<string>();
		IReadOnlyList<CClimateSeason?> regional = CWeatherRegionReader.Read(ClausewitzParser.Parse(
			"russia = { provinces = { 1 2 } summer_humidity = 0.1 winter_humidity = 0.5 precipitation = -10 }\n"
			+ "britain = { provinces = { 2 3 5 9 } wind = 15 colour = blue }\n"), climates, indices, problems.Add);

		Assert.Equal(6, regional.Count);
		CClimateSeason russia = regional[1]!;
		Assert.Equal(new CClimateFigure(100, 500), russia.Humidity);
		Assert.Equal(new CClimateFigure(-10000, -10000), russia.Precipitation);
		Assert.Equal(Temperate.Wind, russia.Wind);
		Assert.Equal(Temperate.SummerDay, russia.SummerDay);
		Assert.Equal(Temperate.WinterNight, russia.WinterNight);
		Assert.Equal(Temperate.Index, russia.Index);
		// Province 2 is Russia's already, 3 takes Britain's wind and its climate's humidity.
		Assert.Equal(new CClimateFigure(100, 500), regional[2]!.Humidity);
		Assert.Equal(new CClimateFigure(15000, 15000), regional[3]!.Wind);
		Assert.Equal(Temperate.Humidity, regional[3]!.Humidity);
		// Province 4 is in no region, 5 has no climate of the file's.
		Assert.Null(regional[4]);
		Assert.Null(regional[5]);
		// Said: the key not read, province 2 twice, 5 with no climate, 9 off the map.
		Assert.Equal(4, problems.Count);
	}

	[Fact]
	public void A_region_s_warmth_swing_is_its_own_else_its_swing_s_else_its_climate_s()
	{
		var climates = new CClimateSeason?[256];
		climates[7] = Temperate with { Swing = new CClimateFigure(2000, 2000), WarmthSwing = new CClimateFigure(800, 800) };
		var problems = new List<string>();
		IReadOnlyList<CClimateSeason?> regional = CWeatherRegionReader.Read(ClausewitzParser.Parse(
			"both = { provinces = { 1 } swing = 2.5 summer_warmth_swing = 0.9 winter_warmth_swing = 1.3 }\n"
			+ "swing = { provinces = { 2 } swing = 1.5 }\n"
			+ "neither = { provinces = { 3 } wind = 5 }\n"), climates, new List<int> { 0, 7, 7, 7 }, problems.Add);

		Assert.Empty(problems);
		Assert.Equal(new CClimateFigure(2500, 2500), regional[1]!.Swing);
		Assert.Equal(new CClimateFigure(900, 1300), regional[1]!.WarmthSwing);
		// Its own swing is its warmth's too, whatever its climate gives the warmth alone.
		Assert.Equal(new CClimateFigure(1500, 1500), regional[2]!.Swing);
		Assert.Null(regional[2]!.WarmthSwing);
		Assert.Equal(new CClimateFigure(800, 800), regional[3]!.WarmthSwing);
	}

	[Fact]
	public void A_region_may_give_temperatures_spring_and_autumn_and_a_front_s_share_of_moisture()
	{
		var climates = new CClimateSeason?[256];
		climates[7] = Temperate;
		var problems = new List<string>();
		IReadOnlyList<CClimateSeason?> regional = CWeatherRegionReader.Read(ClausewitzParser.Parse(
			"cascades = { provinces = { 1 } winter_day = -2 winter_night = -9 summer_humidity = 0.3 winter_humidity = 1 autumn_humidity = 0.1 front_humidity = 0.4 }\n"
			+ "half = { provinces = { 2 } winter_day = -2 }\n"), climates, new List<int> { 0, 7, 7 }, problems.Add);

		CClimateSeason cascades = regional[1]!;
		Assert.Equal(CFixedPoint.FromInt(-2), cascades.WinterDay);
		Assert.Equal(CFixedPoint.FromInt(-9), cascades.WinterNight);
		Assert.Equal(Temperate.SummerDay, cascades.SummerDay);
		Assert.Equal(new CClimateFigure(300, 1000, null, 100), cascades.Humidity);
		Assert.Equal(new CClimateFigure(400, 400), cascades.FrontHumidity);
		// A winter's day without its night is said, and the climate's winter kept.
		Assert.Equal(Temperate.WinterDay, regional[2]!.WinterDay);
		Assert.Single(problems);
	}

	[Fact]
	public void A_region_s_autumn_and_months_stand_about_its_own_summer_and_winter_and_a_climate_s_are_moved_to_them()
	{
		CClimateSeason coast = Temperate with { Day = new CClimateFigure(20000, 0, Autumn: 15000) };
		var climates = new CClimateSeason?[256];
		climates[7] = coast;
		var indices = new List<int> { 0, 7, 7 };
		var problems = new List<string>();
		IReadOnlyList<CClimateSeason?> regional = CWeatherRegionReader.Read(ClausewitzParser.Parse(
			"egypt = { provinces = { 1 } winter_day = 4 winter_night = -5 oct_day = 18 jan_night = -1 }\n"
			+ "warmer = { provinces = { 2 } summer_day = 22 summer_night = 10 }\n"), climates, indices, problems.Add);

		Assert.Empty(problems);
		// The region's own: its October's day about its winter of 4; its night's January, its climate's summer of 10.
		CClimateSeason egypt = regional[1]!;
		Assert.Equal((20000L, 4000L, (long?)null), (egypt.Day!.Summer, egypt.Day.Winter, egypt.Day.Autumn));
		Assert.Equal(18000, egypt.Day.Months![9]);
		Assert.Equal((10000L, -5000L, (long?)-1000), (egypt.Night!.Summer, egypt.Night.Winter, egypt.Night.Months![0]));
		// None of its own: the climate's autumn, about the region's summer.
		CClimateSeason warmer = regional[2]!;
		Assert.Equal((22000L, 0L, (long?)15000), (warmer.Day!.Summer, warmer.Day.Winter, warmer.Day.Autumn));
		Assert.Null(warmer.Night);
	}
}
