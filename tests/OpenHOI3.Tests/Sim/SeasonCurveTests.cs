using System;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// An enhanced game's year as a curve, against <c>docs/mechanics/weather.md</c>, section 1a: the curve itself, the
/// climates of <c>map/openhoi_climates.txt</c> and the choice <c>smooth_seasons</c>, on a map 1000 high.
/// </summary>
public class SeasonCurveTests
{
	private static readonly CTerrain Mountain = new("mountain", false, CColor.Gray) { Temperature = CFixedPoint.FromInt(-10) };

	private static CGameState World(CDate date, CRules? rules, params CClimateSeason[] climates)
	{
		var table = new CClimateSeason?[256];
		foreach (CClimateSeason climate in climates)
		{
			table[climate.Index] = climate;
		}
		var state = new CGameState(date, new[] { new CProvince(0, "", isSea: false) }, Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			MapWidth = 1000, MapHeight = 1000, ClimateSeasons = table,
		};
		if (rules is not null)
		{
			state.Rules.CopyFrom(rules);
		}
		return state;
	}

	private static CRules Enhanced(params EChoice[] choices) => new(Array.Empty<EFix>(), choices);

	/// <summary>A province at a latitude, thousandths of the way from the map's middle to its top; negative for the south.</summary>
	private static CProvince At(int latitude, int climateIndex = 120, string baseTemperature = "3")
	{
		return new CProvince(1, "p", isSea: false)
		{
			CentreY = 500 + latitude / 2, IsNorthern = latitude >= 0, Terrain = Mountain, ClimateIndex = climateIndex,
			BaseTemperature = CFixedPoint.Parse(baseTemperature),
		};
	}

	private static long Target(CGameState state, CProvince province, bool night = false)
	{
		province.Climate = CClimate.Of(state, province);
		province.IsNight = night;
		return CProvinceWeather.BaseTemperature(state, province);
	}

	private static CClimateSeason Climate(string name, int index, string summerDay, string summerNight, string winterDay, string winterNight) =>
		new(name, index, CFixedPoint.Parse(summerDay), CFixedPoint.Parse(summerNight), CFixedPoint.Parse(winterDay), CFixedPoint.Parse(winterNight));

	private static readonly CClimateSeason Moscow = Climate("continental", 120, "23", "14", "-8", "-13");

	[Fact]
	public void The_year_warms_from_15_January_to_15_July_and_cools_back()
	{
		Assert.True(CSeasonCurve.IsWarming(new CDate(1936, 4, 15).DayNumber % CDate.DaysPerYear));
		Assert.False(CSeasonCurve.IsWarming(new CDate(1936, 10, 15).DayNumber % CDate.DaysPerYear));
		Assert.True(CSeasonCurve.IsWarming(new CDate(1936, 1, 15).DayNumber % CDate.DaysPerYear));
		Assert.False(CSeasonCurve.IsWarming(new CDate(1936, 7, 15).DayNumber % CDate.DaysPerYear));
		Assert.False(CSeasonCurve.IsWarming(new CDate(1936, 1, 10).DayNumber % CDate.DaysPerYear));
	}

	[Fact]
	public void The_curve_is_coldest_on_15_January_warmest_on_15_July_and_eased_at_both_ends()
	{
		Assert.Equal(1000, CSeasonCurve.Cold(new CDate(1936, 1, 15).DayNumber % CDate.DaysPerYear));
		Assert.Equal(0, CSeasonCurve.Cold(new CDate(1936, 7, 15).DayNumber % CDate.DaysPerYear));
		long last = 1001;
		for (int day = CSeasonCurve.Coldest; day <= CSeasonCurve.Warmest; day++)
		{
			long cold = CSeasonCurve.Cold(day);
			Assert.True(cold <= last, $"day {day} is colder than the day before");
			last = cold;
		}
		for (int day = CSeasonCurve.Warmest; day < CSeasonCurve.Coldest + CDate.DaysPerYear; day++)
		{
			long cold = CSeasonCurve.Cold(day);
			Assert.True(cold >= last, $"day {day} is warmer than the day before");
			last = cold;
		}
		// Eased: a day next to the coldest has barely moved, a day in the middle of the warming moves the most.
		Assert.True(1000 - CSeasonCurve.Cold(CSeasonCurve.Coldest + 1) < 2);
		int middle = CSeasonCurve.Coldest + (CSeasonCurve.Warmest - CSeasonCurve.Coldest) / 2;
		Assert.True(CSeasonCurve.Cold(middle) - CSeasonCurve.Cold(middle + 1) >= 6);
		// No day is more than about a tenth of a degree's worth of the swing from the day before, for a swing of 30 degrees.
		for (int day = 0; day < CDate.DaysPerYear; day++)
		{
			Assert.True(Math.Abs(CSeasonCurve.Cold(day + 1) - CSeasonCurve.Cold(day)) <= 9);
		}
		Assert.Equal(500, CSeasonCurve.Smooth(500));
	}

	[Fact]
	public void A_climate_of_the_file_is_its_summer_in_July_and_its_winter_in_January_by_day_and_by_night()
	{
		CProvince province = At(700);
		CGameState july = World(new CDate(1936, 7, 15), Enhanced(), Moscow);
		CGameState january = World(new CDate(1937, 1, 15), Enhanced(), Moscow);

		// The day's and the night's own figures, the night's fall the climate's: 9 degrees in summer, 5 in winter.
		Assert.Equal(23000, Target(july, province));
		Assert.Equal(14000, Target(july, province, night: true));
		Assert.Equal(-8000, Target(january, province));
		Assert.Equal(-13000, Target(january, province, night: true));
		// The terrain's temperature and the original's base play no part: the climate is the place's own.
		Assert.Equal(-10000, Mountain.Temperature.Raw);

		// In between, between: mid-April lies between the two, and turns no step from one day to the next.
		long april = Target(World(new CDate(1936, 4, 15), Enhanced(), Moscow), province);
		Assert.InRange(april, -8000, 23000);
		long next = Target(World(new CDate(1936, 4, 16), Enhanced(), Moscow), province);
		Assert.InRange(next - april, 0, 300);
		long aprilNight = Target(World(new CDate(1936, 4, 15), Enhanced(), Moscow), province, night: true);
		Assert.InRange(aprilNight, -13000, 14000);
	}

	[Fact]
	public void A_climate_rides_the_curve_where_the_original_has_no_season_and_the_south_takes_its_year_s_middle()
	{
		CClimateSeason tropics = Climate("subtropical", 200, "34", "22", "18", "6");
		CProvince cairo = At(100, climateIndex: 200);
		Assert.Equal(34000, Target(World(new CDate(1936, 7, 15), Enhanced(), tropics), cairo));
		Assert.Equal(6000, Target(World(new CDate(1936, 1, 15), Enhanced(), tropics), cairo, night: true));

		// The south has no season in the original, so a climate there is the middle of its year all year round ...
		CProvince sydney = At(-500, climateIndex: 200);
		Assert.Equal(26000, Target(World(new CDate(1936, 7, 15), Enhanced(), tropics), sydney));
		Assert.Equal(26000, Target(World(new CDate(1936, 1, 15), Enhanced(), tropics), sydney));
		Assert.Equal(14000, Target(World(new CDate(1936, 1, 15), Enhanced(), tropics), sydney, night: true));
		// ... and turned over under southern_seasons.
		Assert.Equal(34000, Target(World(new CDate(1936, 1, 15), Enhanced(EChoice.SouthernSeasons), tropics), sydney));
		Assert.Equal(18000, Target(World(new CDate(1936, 7, 15), Enhanced(EChoice.SouthernSeasons), tropics), sydney));
	}

	[Fact]
	public void Under_southern_seasons_the_equator_define_moves_the_line_between_the_two_years_from_the_map_s_middle()
	{
		CClimateSeason tropics = Climate("tropical", 200, "34", "22", "18", "6");
		// A unit point at row 450 of 1000, below the middle: the south's year, warmest on 15 January.
		var lagos = new CProvince(1, "p", isSea: false) { CentreY = 450, PositionY = 450, IsNorthern = false, Terrain = Mountain, ClimateIndex = 200 };
		CGameState south = World(new CDate(1936, 1, 15), Enhanced(EChoice.SouthernSeasons), tropics);
		Assert.Equal(34000, Target(south, lagos));
		Assert.Equal(0, CSeasonCurve.Cold(south, lagos));

		// With the equator at row 400 it is north of it: the north's year, coldest on 15 January.
		CGameState moved = World(new CDate(1936, 1, 15), Enhanced(EChoice.SouthernSeasons), tropics);
		moved.Defines.Set(CProvinceWeather.Section, CSeasonCurve.Equator, CFixedPoint.FromInt(400));
		Assert.True(CSeasonCurve.IsNorthOfEquator(moved, lagos));
		Assert.Equal(1000, CSeasonCurve.Cold(moved, lagos));
		Assert.Equal(18000, Target(moved, lagos));
		// One below row 400 keeps the south's.
		var below = new CProvince(2, "q", isSea: false) { CentreY = 380, PositionY = 380, IsNorthern = false, Terrain = Mountain, ClimateIndex = 200 };
		Assert.Equal(0, CSeasonCurve.Cold(moved, below));

		// Without southern_seasons the define does nothing: the south of the middle is the middle of its year.
		CGameState plain = World(new CDate(1936, 1, 15), Enhanced(), tropics);
		plain.Defines.Set(CProvinceWeather.Section, CSeasonCurve.Equator, CFixedPoint.FromInt(400));
		Assert.Equal(500, CSeasonCurve.Cold(plain, lagos));
	}

	[Fact]
	public void An_index_the_file_does_not_name_and_a_faithful_game_keep_the_original_s_steps()
	{
		CProvince unnamed = At(700, climateIndex: 99);
		CProvince named = At(700);
		CGameState july = World(new CDate(1936, 7, 15), Enhanced(), Moscow);
		Assert.Equal(3000 + 5000, Target(july, unnamed));

		// A faithful game reads no climate: its base and its season's step, whatever the table holds.
		CGameState faithful = World(new CDate(1936, 7, 15), null, Moscow);
		Assert.Equal(3000 + 5000, Target(faithful, named));
		Assert.Equal(3000 - 4000 - 4000 - 5000, Target(World(new CDate(1937, 1, 15), null, Moscow), named, night: true));
	}

	[Fact]
	public void Smooth_seasons_draws_the_original_s_base_from_its_summer_to_its_winter_along_the_curve()
	{
		CProvince north = At(700);                    // over 650: the winter's term is -8
		CProvince far = At(960);                      // over 950 too: -10
		CProvince tropics = At(200);                  // 250 or less: no season in the original, and none here
		CRules smooth = Enhanced(EChoice.SmoothSeasons);
		CGameState july = World(new CDate(1936, 7, 15), smooth);
		CGameState january = World(new CDate(1937, 1, 15), smooth);

		Assert.Equal(3000 + 5000, Target(july, north));
		Assert.Equal(3000 + 5000 - 2000, Target(july, north, night: true));
		Assert.Equal(3000 - 8000, Target(january, north));
		Assert.Equal(3000 - 8000 - 5000, Target(january, north, night: true));
		Assert.Equal(3000 - 10000, Target(january, far));
		Assert.Equal(3000 + 5000, Target(january, tropics));
		Assert.Equal(3000 + 5000 - 2000, Target(january, tropics, night: true));

		// The original's step from late autumn's +1 to winter's -8 is gone: no day differs from the next by a step.
		long previous = Target(World(new CDate(1936, 10, 1), smooth), north);
		for (var date = new CDate(1936, 10, 2); date.DayNumber <= new CDate(1937, 1, 15).DayNumber; date = date.AddDays(1))
		{
			long now = Target(World(date, smooth), north);
			Assert.InRange(previous - now, 0, 150);
			previous = now;
		}

		// Without the choice an enhanced game keeps the steps.
		Assert.Equal(3000 + 1000, Target(World(new CDate(1936, 10, 1), Enhanced()), north));
	}

	[Fact]
	public void With_the_define_a_climate_goes_a_share_of_the_way_each_hour_and_any_other_province_the_original_s_step()
	{
		CGameState july = World(new CDate(1936, 7, 15), Enhanced(), Moscow);
		july.Defines.Set(CProvinceWeather.Section, CProvinceWeather.TemperatureChangeSpeed, CFixedPoint.Parse("0.075"));
		july.Defines.Set(CProvinceWeather.Section, "PRESSUREMAX", CFixedPoint.FromInt(1090));
		july.Defines.Set(CProvinceWeather.Section, "MAXHUMIDITY", CFixedPoint.FromInt(100));
		CProvince named = At(700);
		CProvince unnamed = At(700, climateIndex: 99);
		foreach (CProvince province in new[] { named, unnamed })
		{
			province.Weather.Temperature = CFixedPoint.FromInt(14);
			province.Weather.Pressure = CFixedPoint.FromInt(1013);
			province.Climate = CClimate.Of(july, province);
		}

		// Without the define, the original's step: in season 3, 2 x 10 x 0.075 = 1.5 degrees an hour.
		CProvinceWeather.Update(july, named);
		Assert.Equal(CFixedPoint.Parse("15.5"), named.Weather.Temperature);

		// With it, a third of the way from 15.5 to the day's 23; the province the file does not name still steps.
		july.Defines.Set(CProvinceWeather.Section, CProvinceWeather.ClimateCatchUp, CFixedPoint.Parse("0.333"));
		CProvinceWeather.Update(july, named);
		Assert.Equal(CFixedPoint.Parse("17.997"), named.Weather.Temperature);
		// Its target is the original's 3 + 5: cooling by over 5, x5 as well - 7.5 degrees in the hour.
		CProvinceWeather.Update(july, unnamed);
		Assert.Equal(CFixedPoint.Parse("6.5"), unnamed.Weather.Temperature);
	}
}
