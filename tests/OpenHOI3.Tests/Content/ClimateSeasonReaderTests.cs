using System.Collections.Generic;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Tests.Content;

/// <summary><c>map/openhoi_climates.txt</c>, read as <c>docs/mechanics/weather.md</c>, section 1a, has it.</summary>
public class ClimateSeasonReaderTests
{
	[Fact]
	public void Each_climate_is_kept_under_its_index_with_its_day_and_night_of_summer_and_winter()
	{
		var problems = new List<string>();
		IReadOnlyList<CClimateSeason?> climates = CClimateSeasonReader.Read(ClausewitzParser.Parse(
			"# the north\n"
			+ "subarctic = { index = 22 summer_day = 17 summer_night = 11.5 winter_day = -16.5 winter_night = -19 }\n"
			+ "tropical = { index = 255 summer = 27.25 winter_day = 29 winter_night = 24 }\n"), problems.Add);

		Assert.Empty(problems);
		Assert.Equal(256, climates.Count);
		Assert.Equal(new CClimateSeason("subarctic", 22, CFixedPoint.FromInt(17), CFixedPoint.Parse("11.5"),
			CFixedPoint.Parse("-16.5"), CFixedPoint.FromInt(-19)), climates[22]);
		// A season's one figure is the mean of its day and night, the original's night fall either side: 2 in summer.
		Assert.Equal(CFixedPoint.Parse("28.25"), climates[255]!.SummerDay);
		Assert.Equal(CFixedPoint.Parse("26.25"), climates[255]!.SummerNight);
		Assert.Equal(CFixedPoint.FromInt(24), climates[255]!.WinterNight);
		Assert.Null(climates[23]);

		// And 5 in winter.
		IReadOnlyList<CClimateSeason?> mean = CClimateSeasonReader.Read(ClausewitzParser.Parse(
			"cold = { index = 3 summer = 10 winter = -10 }\n"), problems.Add);
		Assert.Equal(CFixedPoint.Parse("-7.5"), mean[3]!.WinterDay);
		Assert.Equal(CFixedPoint.Parse("-12.5"), mean[3]!.WinterNight);
	}

	[Fact]
	public void A_climate_s_weather_is_given_for_the_year_or_by_summer_and_winter_and_a_fault_leaves_the_figure_out()
	{
		var problems = new List<string>();
		IReadOnlyList<CClimateSeason?> climates = CClimateSeasonReader.Read(ClausewitzParser.Parse(
			"wet = { index = 1 summer = 20 winter = 0 humidity = 0.3 summer_precipitation = 10 winter_precipitation = -20 wind = 12 summer_sea_wind = 20 winter_sea_wind = 30 }\n"
			+ "plain = { index = 2 summer = 20 winter = 0 }\n"
			+ "both = { index = 3 summer = 20 winter = 0 humidity = 1 summer_humidity = 2 winter_humidity = 3 }\n"   // both ways
			+ "half = { index = 4 summer = 20 winter = 0 summer_wind = 5 }\n"                                     // no winter
			+ "word = { index = 5 summer = 20 winter = 0 wind = strong }\n"), problems.Add);                       // no number

		Assert.Equal(3, problems.Count);
		Assert.Equal(new CClimateFigure(300, 300), climates[1]!.Humidity);
		Assert.Equal(new CClimateFigure(10000, -20000), climates[1]!.Precipitation);
		Assert.Equal(new CClimateFigure(12000, 12000), climates[1]!.Wind);
		Assert.Equal(new CClimateFigure(20000, 30000), climates[1]!.SeaWind);
		Assert.Null(climates[2]!.Humidity);
		Assert.Null(climates[2]!.Wind);
		// The faulty figure is left out; the climate and its temperatures are kept.
		Assert.Null(climates[3]!.Humidity);
		Assert.Null(climates[4]!.Wind);
		Assert.Null(climates[5]!.Wind);
		Assert.Equal(CFixedPoint.FromInt(21), climates[5]!.SummerDay);
		// Drawn along the year's curve: halfway between summer's 10 and winter's -20.
		Assert.Equal(-5000, climates[1]!.Precipitation!.At(500));
	}

	[Fact]
	public void A_fault_is_reported_and_the_climate_passed_over_or_the_key_left_out()
	{
		var problems = new List<string>();
		IReadOnlyList<CClimateSeason?> climates = CClimateSeasonReader.Read(ClausewitzParser.Parse(
			"a = { index = 300 summer = 1 winter = 0 }\n"                       // no such palette index
			+ "b = { index = 5 summer = warm winter = 0 }\n"                    // no number
			+ "c = { index = 6 summer = 10 }\n"                                 // no winter
			+ "f = { index = 8 summer = 10 summer_day = 12 winter = 0 }\n"      // summer given both ways
			+ "g = { index = 9 summer_day = 12 winter = 0 }\n"                  // summer's night missing
			+ "d = { index = 7 summer = 10 winter = 0 colour = 3 }\n"           // a key nothing reads: reported, the climate kept
			+ "e = { index = 7 summer = 20 winter = 5 }\n"                      // the index again: the first is kept
			+ "stray = 4\n"), problems.Add);

		Assert.Equal(8, problems.Count);
		Assert.Null(climates[5]);
		Assert.Null(climates[6]);
		Assert.Null(climates[8]);
		Assert.Null(climates[9]);
		Assert.Equal("d", climates[7]!.Name);
	}

	[Fact]
	public void A_figure_may_add_a_spring_and_an_autumn_which_the_year_is_drawn_through()
	{
		var problems = new List<string>();
		IReadOnlyList<CClimateSeason?> climates = CClimateSeasonReader.Read(ClausewitzParser.Parse(
			"a = { index = 1 summer = 20 winter = 0 summer_humidity = 1 winter_humidity = 0.6 spring_humidity = 0.2 autumn_humidity = 0.4 front_humidity = 0.3 }\n"
			+ "b = { index = 2 summer = 20 winter = 0 spring_precipitation = 5 }\n"), problems.Add);

		CClimateFigure humidity = climates[1]!.Humidity!;
		Assert.Equal(new CClimateFigure(1000, 600, 200, 400), humidity);
		Assert.Equal(new CClimateFigure(300, 300), climates[1]!.FrontHumidity);
		// Mid-spring and mid-autumn take their own; between, drawn from summer's to it and on to winter's.
		Assert.Equal(200, humidity.At(500, warming: true));
		Assert.Equal(400, humidity.At(500, warming: false));
		Assert.Equal(400, humidity.At(750, warming: true));
		Assert.Equal(600, humidity.At(250, warming: true));
		Assert.Equal(1000, humidity.At(0, warming: false));
		// With no half of the year, the mean of summer and winter.
		Assert.Equal(800, humidity.At(500, warming: null));
		// Spring alone, with no summer and winter, is said and left out.
		Assert.Null(climates[2]!.Precipitation);
		Assert.Single(problems);
	}

	[Fact]
	public void A_figure_may_give_months_which_the_year_is_drawn_straight_through()
	{
		var problems = new List<string>();
		IReadOnlyList<CClimateSeason?> climates = CClimateSeasonReader.Read(ClausewitzParser.Parse(
			"a = { index = 1 summer = 20 winter = 0 summer_humidity = 1 winter_humidity = 0.6 spring_humidity = 0.2 may_humidity = 0.1 }\n"
			+ "b = { index = 2 summer = 20 winter = 0 jan_precipitation = 10 jul_precipitation = 40 jun_precipitation = 30 }\n"
			+ "c = { index = 3 summer = 20 winter = 0 may_wind = 5 swing = 1.5 }\n"), problems.Add);

		CClimateFigure humidity = climates[1]!.Humidity!;
		Assert.Equal(100, humidity.Months![4]);
		// The middle of each month that has a figure takes it: May's its own, April's the spring's, July's the summer's.
		Assert.Equal(100, humidity.At(0, null, CClimateFigure.MiddleOfMonth[4]));
		Assert.Equal(200, humidity.At(0, null, CClimateFigure.MiddleOfMonth[3]));
		Assert.Equal(1000, humidity.At(0, null, CClimateFigure.MiddleOfMonth[6]));
		Assert.Equal(600, humidity.At(0, null, CClimateFigure.MiddleOfMonth[0]));
		// Between, straight: half way from 15 May to 15 July, 61 days, is 0.1 + 0.9 x 30/61.
		Assert.Equal(100 + 900 * 30 / 61, humidity.At(0, null, CClimateFigure.MiddleOfMonth[4] + 30));
		// Round the year: from 15 July, with no autumn, straight on to 15 January.
		Assert.Equal(1000 - 400 * 100 / 184, humidity.At(0, null, CClimateFigure.MiddleOfMonth[6] + 100));
		// With no day, the curve as before.
		Assert.Equal(200, humidity.At(500, true, null));
		// January and July among the months stand for winter and summer.
		Assert.Equal(new CClimateFigure(40000, 10000, null, null, climates[2]!.Precipitation!.Months), climates[2]!.Precipitation);
		Assert.Equal(30000, climates[2]!.Precipitation!.At(0, null, CClimateFigure.MiddleOfMonth[5]));
		// A month alone, without them, is said and left out.
		Assert.Null(climates[3]!.WindOver(sea: false));
		Assert.Equal(new CClimateFigure(1500, 1500), climates[3]!.Swing);
		Assert.Single(problems);
	}

	[Fact]
	public void A_climate_may_give_its_day_and_night_for_spring_autumn_and_months_beside_summer_and_winter()
	{
		var problems = new List<string>();
		IReadOnlyList<CClimateSeason?> climates = CClimateSeasonReader.Read(ClausewitzParser.Parse(
			"coast = { index = 1 summer_day = 30 summer_night = 20 winter_day = 18 winter_night = 8 autumn_day = 28 nov_night = 14 }\n"
			+ "plain = { index = 2 summer_day = 30 summer_night = 20 winter_day = 18 winter_night = 8 }\n"), problems.Add);

		Assert.Empty(problems);
		CClimateFigure day = climates[1]!.Day!;
		Assert.Equal((30000L, 18000L, (long?)null, (long?)28000), (day.Summer, day.Winter, day.Spring, day.Autumn));
		Assert.Null(day.Months);
		CClimateFigure night = climates[1]!.Night!;
		Assert.Equal((20000L, 8000L), (night.Summer, night.Winter));
		Assert.Equal(14000, night.Months![10]);
		Assert.Null(night.Months[9]);
		// The year through them: mid-October's day is the autumn's, mid-November's night its own.
		Assert.Equal(28000, day.At(500, false, 287));
		Assert.Equal(14000, night.At(800, false, 318));
		// Without them, none, and the curve between summer and winter.
		Assert.Null(climates[2]!.Day);
		Assert.Equal(new CClimateFigure(30000, 18000), climates[2]!.DayFigure);
	}
}
