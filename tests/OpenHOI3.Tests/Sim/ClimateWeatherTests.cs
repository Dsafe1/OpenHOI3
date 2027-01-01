using System;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// An enhanced game's climate weather, against <c>docs/mechanics/weather.md</c>, section 1a: a climate's own
/// <c>humidity</c>, <c>precipitation</c> and <c>wind</c> in place of the terrain's and the calm, and the define
/// <c>OPENHOI_LAND_RAIN_BAR</c>, <c>OPENHOI_LAND_LEAST_WARMTH</c> and <c>OPENHOI_CLIMATE_BLEND</c>, on a map 1000 high on 15 July, the warmest of the year.
/// </summary>
public class ClimateWeatherTests
{
	private static readonly CTerrain Plains = new("plains", false, CColor.Gray);

	private static readonly CTerrain Ocean = new("ocean", true, CColor.Gray);

	private static CClimateSeason Climate(CClimateFigure? humidity = null, CClimateFigure? precipitation = null, CClimateFigure? wind = null,
		CClimateFigure? seaWind = null, CClimateFigure? seaPrecipitation = null) =>
		new("temperate", 120, CFixedPoint.FromInt(10), CFixedPoint.FromInt(10), CFixedPoint.FromInt(0), CFixedPoint.FromInt(0),
			humidity, precipitation, wind, seaWind, seaPrecipitation);

	private static CGameState World(CClimateSeason climate, bool enhanced = true, CDate? date = null)
	{
		var table = new CClimateSeason?[256];
		table[climate.Index] = climate;
		var state = new CGameState(date ?? new CDate(1936, 7, 15), new[] { new CProvince(0, "", isSea: false) }, Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			MapWidth = 1000, MapHeight = 1000, ClimateSeasons = table,
		};
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), Array.Empty<EChoice>()));
		}
		state.Defines.Set(CProvinceWeather.Section, "PRESSUREMIN", CFixedPoint.FromInt(870));
		state.Defines.Set(CProvinceWeather.Section, "PRESSUREMAX", CFixedPoint.FromInt(1090));
		state.Defines.Set(CProvinceWeather.Section, "MAXHUMIDITY", CFixedPoint.FromInt(100));
		return state;
	}

	/// <summary>A province at latitude 700, painted with the climate, at 10 degrees and the default pressure.</summary>
	private static CProvince At(CGameState state, bool sea = false)
	{
		var province = new CProvince(1, "p", isSea: sea)
		{
			CentreY = 850, IsNorthern = true, Terrain = sea ? Ocean : Plains, ClimateIndex = 120,
		};
		province.Weather.Temperature = CFixedPoint.FromInt(10);
		province.Weather.Pressure = CFixedPoint.FromInt(1013);
		province.Climate = CClimate.Of(state, province);
		return province;
	}

	[Fact]
	public void A_climate_s_humidity_takes_the_place_of_the_terrain_s_on_land()
	{
		// Plains have no humidity, so in the original the land gathers none of its own.
		CGameState plain = World(Climate());
		CProvince dry = At(plain);
		CProvinceWeather.Update(plain, dry);
		Assert.Equal(CFixedPoint.Zero, dry.Weather.Humidity);

		// With the climate's summer 0.3: (1000 - 650) x 10 degrees x 0.3 x 5 = 5.25 in the hour, the pressure 1013 standing
		// 650 of the way from 870 to 1090.
		CGameState wet = World(Climate(humidity: new CClimateFigure(300, 1000)));
		CProvince gathers = At(wet);
		CProvinceWeather.Update(wet, gathers);
		Assert.Equal(CFixedPoint.Parse("5.25"), gathers.Weather.Humidity);

		// Outside an enhanced game the file is not read, and the terrain's stays.
		CGameState original = World(Climate(humidity: new CClimateFigure(300, 1000)), enhanced: false);
		CProvince kept = At(original);
		CProvinceWeather.Update(original, kept);
		Assert.Equal(CFixedPoint.Zero, kept.Weather.Humidity);
	}

	[Fact]
	public void A_climate_s_precipitation_lowers_the_bar_for_cloud_on_land_and_not_at_sea()
	{
		// Humidity 10 at 10 degrees is a wetness of 10, under plains' bar of 50 - 0 - 30: the cloud thins by 0.05.
		CClimateSeason readily = Climate(precipitation: new CClimateFigure(15000, 15000));
		CGameState state = World(readily);
		CProvince land = At(state);
		land.Weather.Humidity = CFixedPoint.FromInt(10);
		land.Weather.CloudCoverage = CFixedPoint.Parse("0.1");
		CProvinceWeather.Update(state, land);
		// The climate's 15 brings the bar to 5: the cloud gathers 0.2, and away from a front rains 2 x 0.3 of it at once.
		Assert.Equal(CFixedPoint.Parse("0.6"), land.Weather.Precipitation);

		// The sea keeps its terrain's: 50 is far over its wetness, and the cloud thins.
		CProvince sea = At(state, sea: true);
		sea.Weather.Humidity = CFixedPoint.FromInt(10);
		sea.Weather.CloudCoverage = CFixedPoint.Parse("0.1");
		CProvinceWeather.Update(state, sea);
		Assert.Equal(CFixedPoint.Parse("0.05"), sea.Weather.CloudCoverage);
	}

	[Fact]
	public void A_climate_s_sea_precipitation_lowers_the_bar_at_sea_and_the_sea_rain_bar_holds_cloud_dry()
	{
		// Humidity 10 at sea at 10 degrees gathers to 13.5 - warmth 20 over 10, x 350 and the sea's cap 5 - a wetness of
		// 13.5, under the ocean's bar of 50: without a figure the cloud thins by 0.05.
		CGameState plain = World(Climate());
		CProvince thin = At(plain, sea: true);
		thin.Weather.Humidity = CFixedPoint.FromInt(10);
		thin.Weather.CloudCoverage = CFixedPoint.Parse("0.1");
		CProvinceWeather.Update(plain, thin);
		Assert.Equal(CFixedPoint.Parse("13.5"), thin.Weather.Humidity);
		Assert.Equal(CFixedPoint.Parse("0.05"), thin.Weather.CloudCoverage);

		// The climate's sea_precipitation of 45 brings the bar to 5: the cloud gathers 0.2. Its land's figure plays no part.
		CGameState state = World(Climate(precipitation: new CClimateFigure(-50000, -50000), seaPrecipitation: new CClimateFigure(45000, 45000)));
		CProvince gathers = At(state, sea: true);
		gathers.Weather.Humidity = CFixedPoint.FromInt(10);
		gathers.Weather.CloudCoverage = CFixedPoint.Parse("0.1");
		CProvinceWeather.Update(state, gathers);
		Assert.Equal(CFixedPoint.Parse("0.3"), gathers.Weather.CloudCoverage);

		// At 0.8 the sea rains 2 x (0.8 - 0.5) under the original's half; a sea rain bar of 0.9 holds it dry.
		gathers.Weather.Humidity = CFixedPoint.FromInt(10);
		gathers.Weather.CloudCoverage = CFixedPoint.Parse("0.6");
		CProvinceWeather.Update(state, gathers);
		Assert.Equal(CFixedPoint.Parse("0.6"), gathers.Weather.Precipitation);
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.SeaRainBar, CFixedPoint.Parse("0.9"));
		gathers.Weather.Humidity = CFixedPoint.FromInt(10);
		gathers.Weather.CloudCoverage = CFixedPoint.Parse("0.6");
		CProvinceWeather.Update(state, gathers);
		Assert.Equal(CFixedPoint.Zero, gathers.Weather.Precipitation);
		Assert.Equal(CFixedPoint.Parse("0.8"), gathers.Weather.CloudCoverage);
	}

	[Fact]
	public void What_falls_halves_for_each_step_of_the_define_under_nought()
	{
		Assert.Equal(800, CProvinceWeather.ColdShare(800, 0, 10000));
		Assert.Equal(400, CProvinceWeather.ColdShare(800, 10000, 10000));
		Assert.Equal(100, CProvinceWeather.ColdShare(800, 30000, 10000));
		Assert.Equal(600, CProvinceWeather.ColdShare(800, 5000, 10000));    // half way to the first halving
		Assert.Equal(0, CProvinceWeather.ColdShare(800, 400000, 10000));
	}

	[Fact]
	public void A_climate_s_sea_rain_bar_takes_the_place_of_the_define()
	{
		CGameState state = World(Climate(seaPrecipitation: new CClimateFigure(45000, 45000)) with { SeaRainBar = new CClimateFigure(700, 700) });
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.SeaRainBar, CFixedPoint.Parse("0.9"));
		CProvince sea = At(state, sea: true);
		sea.Weather.Humidity = CFixedPoint.FromInt(10);
		sea.Weather.CloudCoverage = CFixedPoint.Parse("0.6");
		CProvinceWeather.Update(state, sea);
		// The cloud gathers to 0.8 and rains 2 x (0.8 - 0.7) over the climate's 0.7, where the define's 0.9 held it dry.
		Assert.Equal(CFixedPoint.Parse("0.2"), sea.Weather.Precipitation);
	}

	[Fact]
	public void A_climate_s_rain_bar_takes_the_place_of_the_land_s_define_away_from_a_front()
	{
		// No humidity, so the cloud thins from 0.5 to 0.45: over the climate's 0.2 it rains 2 x 0.25, where the define's
		// 0.4 lets fall 0.1; under a front the bar stays a quarter.
		CGameState state = World(Climate() with { RainBar = new CClimateFigure(200, 200) });
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.LandRainBar, CFixedPoint.Parse("0.4"));
		CProvince land = At(state);
		land.Weather.CloudCoverage = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, land);
		Assert.Equal(CFixedPoint.Parse("0.5"), land.Weather.Precipitation);
	}

	[Fact]
	public void A_climate_s_rain_strength_moves_what_falls_on_land_and_not_the_cloud_it_burns_off()
	{
		CProvince Hour(CClimateFigure? strength, bool sea = false, string warmth = "10")
		{
			CGameState state = World(Climate() with { RainBar = new CClimateFigure(200, 200), SeaRainBar = new CClimateFigure(200, 200), RainStrength = strength });
			CProvince province = At(state, sea);
			province.Weather.Temperature = CFixedPoint.Parse(warmth);
			province.Weather.CloudCoverage = CFixedPoint.Parse("0.5");
			CProvinceWeather.Update(state, province);
			return province;
		}
		// The cloud thins to 0.45 and rains 2 x 0.25: no mud at 0.5, mud with four fifths more, and the cloud as before.
		CProvince plain = Hour(null), harder = Hour(new CClimateFigure(1800, 1800)), lighter = Hour(new CClimateFigure(400, 400));
		Assert.Equal(CFixedPoint.Parse("0.5"), plain.Weather.Precipitation);
		Assert.Equal(CFixedPoint.Parse("0.9"), harder.Weather.Precipitation);
		Assert.Equal(CFixedPoint.Parse("0.2"), lighter.Weather.Precipitation);
		Assert.Equal(CFixedPoint.Zero, plain.Weather.Muddyness);
		Assert.True(harder.Weather.Muddyness > CFixedPoint.Zero);
		Assert.Equal(plain.Weather.CloudCoverage, harder.Weather.CloudCoverage);
		Assert.Equal(plain.Weather.CloudCoverage, lighter.Weather.CloudCoverage);
		// Not at sea, and not where it snows.
		Assert.Equal(Hour(null, sea: true).Weather.Precipitation, Hour(new CClimateFigure(1800, 1800), sea: true).Weather.Precipitation);
		Assert.Equal(Hour(null, warmth: "-3").Weather.Precipitation, Hour(new CClimateFigure(1800, 1800), warmth: "-3").Weather.Precipitation);
	}

	[Fact]
	public void A_climate_s_sea_may_clear_more_slowly_and_its_rain_take_more_or_less_of_the_moisture()
	{
		CProvince Hour(double cloud, int humidity, CClimateFigure? clearing, CClimateFigure? drying, bool sea = true)
		{
			CGameState state = World(Climate() with { RainBar = new CClimateFigure(200, 200), SeaRainBar = new CClimateFigure(200, 200), SeaClearing = clearing, SeaRainDrying = drying });
			CProvince province = At(state, sea);
			province.Weather.CloudCoverage = new CFixedPoint((long)(cloud * CFixedPoint.Scale));
			province.Weather.Humidity = CFixedPoint.FromInt(humidity);
			CProvinceWeather.Update(state, province);
			return province;
		}
		// Dry air: the sky loses 0.05 in the hour, or a fifth of it.
		var fifth = new CClimateFigure(200, 200);
		Assert.Equal(CFixedPoint.Parse("0.1"), Hour(0.15, 0, null, null).Weather.CloudCoverage);
		Assert.Equal(CFixedPoint.Parse("0.14"), Hour(0.15, 0, fifth, null).Weather.CloudCoverage);
		Assert.Equal(CFixedPoint.Parse("0.1"), Hour(0.15, 0, fifth, null, sea: false).Weather.CloudCoverage);
		// 0.45 of cloud over a bar of 0.2 rains 0.5, which takes 5 of the moisture, or half or twice that.
		CFixedPoint one = Hour(0.5, 20, null, null).Weather.Humidity;
		Assert.Equal(CFixedPoint.Parse("2.5"), Hour(0.5, 20, null, new CClimateFigure(500, 500)).Weather.Humidity - one);
		Assert.Equal(CFixedPoint.FromInt(5), one - Hour(0.5, 20, null, new CClimateFigure(2000, 2000)).Weather.Humidity);
	}

	[Fact]
	public void Away_from_a_front_the_wind_settles_a_quarter_of_the_way_to_the_climate_s()
	{
		CGameState calm = World(Climate());
		CProvince dying = At(calm);
		dying.Weather.WindSpeed = CFixedPoint.FromInt(20);
		CProvinceWeather.Update(calm, dying);
		Assert.Equal(CFixedPoint.FromInt(15), dying.Weather.WindSpeed);

		CGameState windy = World(Climate(wind: new CClimateFigure(12000, 30000)));
		CProvince settling = At(windy);
		settling.Weather.WindSpeed = CFixedPoint.FromInt(20);
		CProvinceWeather.Update(windy, settling);
		Assert.Equal(CFixedPoint.FromInt(18), settling.Weather.WindSpeed);
		settling.Weather.WindSpeed = CFixedPoint.Zero;
		CProvinceWeather.Update(windy, settling);
		Assert.Equal(CFixedPoint.FromInt(3), settling.Weather.WindSpeed);

		// A sea zone settles to the climate's sea_wind where it gives one, and to its wind where it does not.
		CGameState coast = World(Climate(wind: new CClimateFigure(12000, 12000), seaWind: new CClimateFigure(28000, 28000)));
		CProvince offshore = At(coast, sea: true);
		CProvinceWeather.Update(coast, offshore);
		Assert.Equal(CFixedPoint.FromInt(7), offshore.Weather.WindSpeed);
		CProvince ashore = At(coast);
		CProvinceWeather.Update(coast, ashore);
		Assert.Equal(CFixedPoint.FromInt(3), ashore.Weather.WindSpeed);
		CProvince plainSea = At(windy, sea: true);
		CProvinceWeather.Update(windy, plainSea);
		Assert.Equal(CFixedPoint.FromInt(3), plainSea.Weather.WindSpeed);
	}

	[Fact]
	public void A_climate_s_winter_chills_only_by_the_wind_above_its_own()
	{
		// 15 January, frozen ground, a day's target of -10: the original's chill is 0.125 x wind + 5, and 4 more where
		// anything falls; a climate's figures hold both already but for the wind above its own.
		CClimateSeason cold = new("cold", 120, CFixedPoint.FromInt(10), CFixedPoint.FromInt(10), CFixedPoint.FromInt(-10),
			CFixedPoint.FromInt(-10), Wind: new CClimateFigure(8000, 12000));
		var table = new CClimateSeason?[256];
		table[120] = cold;
		var state = new CGameState(new CDate(1937, 1, 15), new[] { new CProvince(0, "", isSea: false) }, Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			MapWidth = 1000, MapHeight = 1000, ClimateSeasons = table,
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), Array.Empty<EChoice>()));
		var province = new CProvince(1, "p", isSea: false) { CentreY = 850, IsNorthern = true, Terrain = Plains, ClimateIndex = 120 };
		province.Weather.Frozen = CFixedPoint.One;
		province.Climate = CClimate.Of(state, province);
		Assert.Equal(5, province.Climate);

		// At the climate's own 12, nothing.
		province.Weather.WindSpeed = CFixedPoint.FromInt(12);
		Assert.Equal(-10000, CProvinceWeather.BaseTemperature(state, province));
		// At 28, the 16 above it: 2.
		province.Weather.WindSpeed = CFixedPoint.FromInt(28);
		Assert.Equal(-12000, CProvinceWeather.BaseTemperature(state, province));
		// Below it, nothing; and snow falling takes nothing off.
		province.Weather.WindSpeed = CFixedPoint.FromInt(4);
		province.Weather.Precipitation = CFixedPoint.Parse("0.5");
		Assert.Equal(-10000, CProvinceWeather.BaseTemperature(state, province));
	}

	[Fact]
	public void The_land_rain_bar_lets_cloud_stand_away_from_a_front_in_an_enhanced_game()
	{
		// No humidity, so the cloud thins from 0.5 to 0.45; at the original's bar of nought all of it rains, 0.9.
		CGameState state = World(Climate());
		CProvince land = At(state);
		land.Weather.CloudCoverage = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, land);
		Assert.Equal(CFixedPoint.Parse("0.9"), land.Weather.Precipitation);

		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.LandRainBar, CFixedPoint.Parse("0.4"));
		land.Weather.CloudCoverage = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, land);
		Assert.Equal(CFixedPoint.Parse("0.1"), land.Weather.Precipitation);

		// The define is the enhanced mode's: a faithful game rains as the original does.
		CGameState original = World(Climate(), enhanced: false);
		original.Defines.Set(CProvinceWeather.Section, CProvinceWeather.LandRainBar, CFixedPoint.Parse("0.4"));
		CProvince faithful = At(original);
		faithful.Weather.CloudCoverage = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(original, faithful);
		Assert.Equal(CFixedPoint.Parse("0.9"), faithful.Weather.Precipitation);
	}

	[Fact]
	public void The_least_warmth_lets_frozen_land_gather_humidity_in_an_enhanced_game()
	{
		// At -5 the original's land gathers nothing; with a least warmth of 3, at the default pressure's 0.35 below the
		// top and a cap of 5, it gathers 0.35 x 3 x 5.
		CGameState state = World(Climate(humidity: new CClimateFigure(1000, 1000)));
		CProvince land = At(state);
		land.Weather.Temperature = CFixedPoint.FromInt(-5);
		CProvinceWeather.Update(state, land);
		Assert.Equal(CFixedPoint.Zero, land.Weather.Humidity);

		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.LandLeastWarmth, CFixedPoint.FromInt(3));
		CProvince cold = At(state);
		cold.Weather.Temperature = CFixedPoint.FromInt(-5);
		CProvinceWeather.Update(state, cold);
		Assert.Equal(CFixedPoint.Parse("5.25"), cold.Weather.Humidity);

		// Above it, the land's own warmth as before.
		CProvince warm = At(state);
		CProvinceWeather.Update(state, warm);
		Assert.Equal(CFixedPoint.Parse("17.5"), warm.Weather.Humidity);

		// The define is the enhanced mode's.
		CGameState original = World(Climate(humidity: new CClimateFigure(1000, 1000)), enhanced: false);
		original.Defines.Set(CProvinceWeather.Section, CProvinceWeather.LandLeastWarmth, CFixedPoint.FromInt(3));
		CProvince faithful = At(original);
		faithful.Weather.Temperature = CFixedPoint.FromInt(-5);
		CProvinceWeather.Update(original, faithful);
		Assert.Equal(CFixedPoint.Zero, faithful.Weather.Humidity);
	}

	[Fact]
	public void The_blend_weighs_the_climates_about_a_province_by_the_square_of_their_distance()
	{
		CClimateSeason warm = new("warm", 120, CFixedPoint.FromInt(10), CFixedPoint.FromInt(10), CFixedPoint.FromInt(10), CFixedPoint.FromInt(10));
		CClimateSeason cold = new("cold", 121, CFixedPoint.Zero, CFixedPoint.Zero, CFixedPoint.Zero, CFixedPoint.Zero);
		var table = new CClimateSeason?[256];
		table[120] = warm;
		table[121] = cold;
		CProvince west = new(1, "west", isSea: false) { CentreX = 100, CentreY = 500, ClimateIndex = 120 };
		CProvince east = new(2, "east", isSea: false) { CentreX = 110, CentreY = 500, ClimateIndex = 121 };
		CProvince far = new(3, "far", isSea: false) { CentreX = 600, CentreY = 500, ClimateIndex = 120 };
		CProvince none = new(4, "none", isSea: false) { CentreX = 105, CentreY = 500, ClimateIndex = 7 };
		CProvince edge = new(5, "edge", isSea: false) { CentreX = 995, CentreY = 200, ClimateIndex = 121 };
		CProvince across = new(6, "across", isSea: false) { CentreX = 5, CentreY = 200, ClimateIndex = 120 };
		var state = new CGameState(new CDate(1936, 1, 15), new[] { new CProvince(0, "", isSea: false), west, east, far, none, edge, across },
			Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			MapWidth = 1000, MapHeight = 1000, ClimateSeasons = table,
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), Array.Empty<EChoice>()));

		// No define: each keeps its own climate's.
		CClimateBlend.Apply(state);
		Assert.Null(west.ClimateTemperatures);
		Assert.Equal(10000, CClimateBlend.Of(west, warm).WinterDay);

		// A reach of 20: the province itself weighs 400, one 10 away 300; a province with no climate counts for nothing.
		state.Defines.Set(CProvinceWeather.Section, CClimateBlend.Define, CFixedPoint.FromInt(20));
		CClimateBlend.Apply(state);
		Assert.Equal(new CClimateTemperatures(5714, 5714, 5714, 5714), west.ClimateTemperatures);
		Assert.Equal(new CClimateTemperatures(4286, 4286, 4286, 4286), east.ClimateTemperatures);
		Assert.Equal(new CClimateTemperatures(10000, 10000, 10000, 10000), far.ClimateTemperatures);
		Assert.Null(none.ClimateTemperatures);
		// Across the map's edge, 10 apart too.
		Assert.Equal(new CClimateTemperatures(4286, 4286, 4286, 4286), edge.ClimateTemperatures);
		Assert.Equal(new CClimateTemperatures(5714, 5714, 5714, 5714), across.ClimateTemperatures);
	}

	[Fact]
	public void A_climate_s_autumn_and_months_draw_its_day_and_night_and_are_blended_by_the_middle_of_each_month()
	{
		// Summer 30 by day and 20 by night, winter 18 and 8; a warm autumn of 28 by day, a night of 14 in mid-November.
		CClimateSeason coast = new("coast", 120, CFixedPoint.FromInt(30), CFixedPoint.FromInt(20), CFixedPoint.FromInt(18), CFixedPoint.FromInt(8),
			Day: new CClimateFigure(30000, 18000, Autumn: 28000), Night: new CClimateFigure(20000, 8000, Months: new long?[] { null, null, null, null, null, null, null, null, null, null, 14000, null }));
		CClimateSeason plain = coast with { Name = "plain", Index = 121, Day = null, Night = null };
		var table = new CClimateSeason?[256];
		table[120] = coast;
		table[121] = plain;
		CProvince own = new(1, "own", isSea: false) { CentreX = 100, CentreY = 300, IsNorthern = true, ClimateIndex = 120 };
		CProvince near = new(2, "near", isSea: false) { CentreX = 110, CentreY = 300, IsNorthern = true, ClimateIndex = 121 };
		CProvince far = new(3, "far", isSea: false) { CentreX = 600, CentreY = 300, IsNorthern = true, ClimateIndex = 121 };
		var state = new CGameState(new CDate(1936, 10, 15), new[] { new CProvince(0, "", isSea: false), own, near, far },
			Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			MapWidth = 1000, MapHeight = 1000, ClimateSeasons = table,
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), Array.Empty<EChoice>()));
		CClimateBlend.Apply(state);

		// Mid-October: the autumn's 28 by day, where the curve alone gives the plain one 24; the night is drawn straight
		// from July's 20 to November's 14, 92 days of 123 along: 15.513, and the night takes the rest of the 28 off.
		Assert.True(CProvinceWeather.AlongTheCurve(state, own, 700, out long day, out long night));
		Assert.Equal(28000, day);
		Assert.Equal(28000 - 15513, night);
		Assert.True(CProvinceWeather.AlongTheCurve(state, far, 700, out day, out night));
		Assert.Equal(24000, day);
		Assert.Null(far.ClimateTemperatures);

		// A reach of 20: the province itself weighs 400, one 10 away 300; each month's middle is blended.
		state.Defines.Set(CProvinceWeather.Section, CClimateBlend.Define, CFixedPoint.FromInt(20));
		CClimateBlend.Apply(state);
		Assert.Equal(25714, near.ClimateTemperatures!.Day!.Months![9]);       // (400 x 24 + 300 x 28) / 700
		Assert.True(CProvinceWeather.AlongTheCurve(state, near, 700, out day, out _));
		Assert.Equal(25714, day);
		// Nobody in reach gives more than summer and winter: the curve, as before.
		Assert.Null(far.ClimateTemperatures!.Day);
	}

	[Fact]
	public void Frozen_ground_gathers_thaw_mud_only_above_the_define_in_an_enhanced_game()
	{
		// Frozen ground at -2, no rain: the original gathers (1 - infrastructure) x 0.05 of mud.
		CGameState state = World(Climate());
		CProvince original = At(state);
		original.Weather.Temperature = CFixedPoint.FromInt(-2);
		original.Weather.Frozen = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, original);
		Assert.True(original.Weather.Muddyness > CFixedPoint.Zero);

		// Above nought alone: at -2 the ground dries instead, and at 1 it thaws to mud.
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.ThawMudAbove, CFixedPoint.Zero);
		CProvince frost = At(state);
		frost.Weather.Temperature = CFixedPoint.FromInt(-2);
		frost.Weather.Frozen = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, frost);
		Assert.Equal(CFixedPoint.Zero, frost.Weather.Muddyness);
		CProvince thaw = At(state);
		thaw.Weather.Temperature = CFixedPoint.FromInt(1);
		thaw.Weather.Frozen = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, thaw);
		Assert.Equal(original.Weather.Muddyness, thaw.Weather.Muddyness);
	}

	[Fact]
	public void Frozen_ground_thaws_by_the_degree_above_the_define_and_dry_cold_freezes_by_the_degree()
	{
		// The original's: any hour above nought thaws HOURLYTHAW (none set here, so nought); dry cold at -3 creeps by
		// 0.1 x HOURLYFROZENINCREASE.
		CGameState state = World(Climate());
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.HourlyThaw, CFixedPoint.Parse("0.025"));
		CProvince warm = At(state);
		warm.Weather.Temperature = CFixedPoint.FromInt(1);
		warm.Weather.Frozen = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, warm);
		Assert.Equal(CFixedPoint.Parse("0.475"), warm.Weather.Frozen);

		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.ThawAbove, CFixedPoint.FromInt(2));
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.ThawPerDegree, CFixedPoint.Parse("0.002"));
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.DryFrostPerDegree, CFixedPoint.Parse("0.003"));
		// At 1 degree, under the thaw temperature, the frost holds.
		CProvince mild = At(state);
		mild.Weather.Temperature = CFixedPoint.FromInt(1);
		mild.Weather.Frozen = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, mild);
		Assert.Equal(CFixedPoint.Parse("0.5"), mild.Weather.Frozen);
		// At 7, five degrees over it, it thaws 0.01.
		CProvince thaw = At(state);
		thaw.Weather.Temperature = CFixedPoint.FromInt(7);
		thaw.Weather.Frozen = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, thaw);
		Assert.Equal(CFixedPoint.Parse("0.49"), thaw.Weather.Frozen);
		// Dry at -3 it gains 0.009, and never past all of it.
		CProvince cold = At(state);
		cold.Weather.Temperature = CFixedPoint.FromInt(-3);
		cold.Weather.Frozen = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, cold);
		Assert.Equal(CFixedPoint.Parse("0.509"), cold.Weather.Frozen);
		CProvince full = At(state);
		full.Weather.Temperature = CFixedPoint.FromInt(-3);
		full.Weather.Frozen = CFixedPoint.Parse("0.995");
		CProvinceWeather.Update(state, full);
		Assert.Equal(CFixedPoint.One, full.Weather.Frozen);
	}

	[Fact]
	public void A_years_anomaly_comes_from_the_seed_and_the_date_lies_within_one_and_moves_the_target()
	{
		CGameState state = World(Climate());
		CProvince province = At(state);
		state.Seed = 12345;
		long first = CYearAnomaly.Of(state, province, CYearAnomaly.Warmth, 300);
		Assert.Equal(first, CYearAnomaly.Of(state, province, CYearAnomaly.Warmth, 300));   // the same again, nothing drawn
		Assert.InRange(first, -1000, 1000);
		Assert.Equal(0, CYearAnomaly.Of(state, province, CYearAnomaly.Warmth, 0));          // no cells, no anomaly
		// A cell's figure differs between years, streams and seeds, and is the mean of three draws.
		long[] years = Enumerable.Range(1936, 15).Select(y => CYearAnomaly.Draw(12345, CYearAnomaly.Warmth, 1, 1, y)).ToArray();
		Assert.True(years.Distinct().Count() > 10);
		Assert.All(years, v => Assert.InRange(v, -1000, 1000));
		Assert.NotEqual(CYearAnomaly.Draw(12345, CYearAnomaly.Warmth, 1, 1, 1940), CYearAnomaly.Draw(12345, CYearAnomaly.Wetness, 1, 1, 1940));
		Assert.NotEqual(CYearAnomaly.Draw(12345, CYearAnomaly.Warmth, 1, 1, 1940), CYearAnomaly.Draw(54321, CYearAnomaly.Warmth, 1, 1, 1940));

		// The target moves by the warmth times the anomaly.
		long without = CProvinceWeather.BaseTemperature(state, province);
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearWarmth, CFixedPoint.FromInt(4));
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearCell, CFixedPoint.FromInt(300));
		long with = CProvinceWeather.BaseTemperature(state, province);
		Assert.Equal(without + 4 * first, with);
	}

	[Fact]
	public void A_years_wetness_moves_the_climate_s_humidity_by_a_share_of_it_and_never_across_nought()
	{
		long Gathered(long figure, string wetness)
		{
			CGameState state = World(Climate(humidity: new CClimateFigure(figure, figure)));
			state.Seed = 12345;
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearWetness, CFixedPoint.Parse(wetness));
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearCell, CFixedPoint.FromInt(300));
			CProvince province = At(state);
			CProvinceWeather.Update(state, province);
			return province.Weather.Humidity.Raw;
		}

		CGameState seeded = World(Climate());
		seeded.Seed = 12345;
		long anomaly = CYearAnomaly.Of(seeded, At(seeded), CYearAnomaly.Wetness, 300);
		Assert.NotEqual(0, anomaly);
		// 0.3 gathers 5.25 in the hour (above); half of it either way: 0.3 + 0.3 x 0.5 x the anomaly, 17.5 an hour for each.
		long figure = 300 + 300 * 500 / 1000 * anomaly / 1000;
		Assert.Equal(350 * 10000 / 1000 * (figure * 5000 / 1000) / 1000, Gathered(300, "0.5"));
		// A desert's figure keeps its sign however wet the year: a share of -0.1 stays below nought.
		Assert.True(Gathered(-100, "0.5") <= 0);
		Assert.Equal(5250, Gathered(300, "0"));
	}

	[Fact]
	public void A_spell_is_drawn_for_each_period_of_its_days_and_adds_to_the_year()
	{
		CGameState state = World(Climate());
		state.Seed = 12345;
		CProvince province = At(state);
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearCell, CFixedPoint.FromInt(300));
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearWarmth, CFixedPoint.FromInt(2));
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.SpellWarmth, CFixedPoint.FromInt(3));
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.SpellDays, CFixedPoint.FromInt(42));
		long year = CYearAnomaly.Of(state, province, CYearAnomaly.Warmth, 300);
		long spell = CYearAnomaly.Of(state, province, CYearAnomaly.SpellWarmth, 300, 42);
		Assert.Equal(2 * year + 3 * spell, CProvinceWeather.Warmth(state, province, CWeatherDefines.Of(state)));
		// Each period's draw is its own: the spell moves within a year.
		long[] periods = Enumerable.Range(0, 9).Select(i => CYearAnomaly.Draw(12345, CYearAnomaly.SpellWarmth, 1, 1, 1000 + i)).ToArray();
		Assert.True(periods.Distinct().Count() > 5);
		// Not enhanced, nothing.
		CGameState plain = World(Climate(), enhanced: false);
		plain.Defines.Set(CProvinceWeather.Section, CProvinceWeather.SpellWarmth, CFixedPoint.FromInt(3));
		Assert.Equal(0, CProvinceWeather.Warmth(plain, At(plain), CWeatherDefines.Of(plain)));
	}

	[Fact]
	public void A_climate_s_swing_scales_its_years_and_spells()
	{
		long Of(CClimateFigure? swing, out long wet, CClimateFigure? warm = null)
		{
			CGameState state = World(Climate() with { Swing = swing, WarmthSwing = warm });
			state.Seed = 12345;
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearCell, CFixedPoint.FromInt(300));
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearWarmth, CFixedPoint.FromInt(4));
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearWetness, CFixedPoint.Parse("0.5"));
			CWeatherDefines defines = CWeatherDefines.Of(state);
			wet = CProvinceWeather.Wetness(state, At(state), defines);
			return CProvinceWeather.Warmth(state, At(state), defines);
		}

		long warmth = Of(null, out long wet);
		Assert.NotEqual(0, warmth);
		Assert.InRange(Of(new CClimateFigure(2000, 2000), out long wetTwice), warmth * 2 - 1, warmth * 2 + 1);
		Assert.Equal(Math.Clamp(wet * 2, -1000, 1000), wetTwice);
		Assert.InRange(Of(new CClimateFigure(500, 500), out _), warmth / 2 - 1, warmth / 2 + 1);
		Assert.Equal(0, Of(new CClimateFigure(-1000, -1000), out long none));   // never below nought
		Assert.Equal(0, none);
		// The warmth's own swing takes the place of the other for the warmth, and leaves the wetness.
		Assert.InRange(Of(new CClimateFigure(2000, 2000), out long wetStill, new CClimateFigure(500, 500)), warmth / 2 - 1, warmth / 2 + 1);
		Assert.Equal(wetTwice, wetStill);
	}

	[Fact]
	public void A_winter_swings_harder_by_how_far_it_stands_under_its_summer()
	{
		// The year's warmth on a day of a climate with a summer of 25 and a winter of 5, without and with the define.
		long Moved(CDate date, int winter, out long under)
		{
			var climate = new CClimateSeason("continental", 120, CFixedPoint.FromInt(25), CFixedPoint.FromInt(15),
				CFixedPoint.FromInt(5), CFixedPoint.FromInt(-5));
			CGameState state = World(climate, date: date);
			state.Seed = 12345;
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearCell, CFixedPoint.FromInt(300));
			CProvince province = At(state);
			long still = CProvinceWeather.BaseTemperature(state, province);
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearWarmth, CFixedPoint.FromInt(4));
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.WinterWarmth, CFixedPoint.FromInt(winter));
			CProvinceWeather.AlongTheCurve(state, province, CDaylight.Latitude(state, province), out long day, out _);
			under = 25000 - day;
			return CProvinceWeather.BaseTemperature(state, province) - still;
		}

		long january = Moved(new CDate(1937, 1, 15), 0, out long cold);
		Assert.NotEqual(0, january);
		Assert.True(cold > 15000);
		// Twenty degrees under the summer swings twice as far; in proportion between.
		Assert.Equal(january + january * cold / 20000, Moved(new CDate(1937, 1, 15), 20, out _));
		// At the height of summer it stands under by nothing, and swings as before.
		long july = Moved(new CDate(1936, 7, 15), 0, out long warm);
		Assert.Equal(july + july * Math.Max(warm, 0) / 20000, Moved(new CDate(1936, 7, 15), 20, out _));
		Assert.True(warm < 2000);
	}

	[Fact]
	public void Wetness_lowers_the_land_s_bar_for_cloud_by_the_define()
	{
		long Cloud(int wetnessCloud, out long wet)
		{
			CGameState state = World(Climate(precipitation: new CClimateFigure(0, 0)));
			state.Seed = 12345;
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearCell, CFixedPoint.FromInt(300));
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearWetness, CFixedPoint.Parse("0.5"));
			state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.WetnessCloud, CFixedPoint.FromInt(wetnessCloud));
			CProvince province = At(state);
			wet = CProvinceWeather.Wetness(state, province, CWeatherDefines.Of(state));
			// Land at nought degrees, its humidity half way from the bar of 20 to where the wet year's bar stands.
			province.Weather.Temperature = CFixedPoint.Zero;
			province.Weather.Humidity = new CFixedPoint(20000 - 40 * wet / 2);
			province.Weather.CloudCoverage = CFixedPoint.Parse("0.1");
			CProvinceWeather.Update(state, province);
			return province.Weather.CloudCoverage.Raw;
		}

		long without = Cloud(0, out long wet);
		long with = Cloud(40, out _);
		Assert.NotEqual(0, wet);
		Assert.Equal(500 * new System.Func<long>(() =>
		{
			CGameState s = World(Climate());
			s.Seed = 12345;
			return CYearAnomaly.Of(s, At(s), CYearAnomaly.Wetness, 300);
		})() / 1000, wet);
		// A wet year gathers cloud where the bar alone would not; a dry one thins it where the bar alone would gather.
		Assert.True(wet > 0 ? with > without : with < without);
	}

	[Fact]
	public void Rain_s_mud_is_capped_and_cool_ground_dries_in_an_enhanced_game()
	{
		// Heavy rain at 10 degrees on ground of no roads: the original's gain, the cap's, and thawing ground uncapped.
		CGameState state = World(Climate());
		CProvince original = At(state);
		original.Weather.CloudCoverage = CFixedPoint.One;
		CProvinceWeather.Update(state, original);
		Assert.True(original.Weather.Precipitation > CFixedPoint.Parse("0.5"));
		Assert.True(original.Weather.Muddyness > CFixedPoint.Parse("0.02"));

		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.MudRainGainCap, CFixedPoint.Parse("0.02"));
		CProvince capped = At(state);
		capped.Weather.CloudCoverage = CFixedPoint.One;
		CProvinceWeather.Update(state, capped);
		Assert.Equal(CFixedPoint.Parse("0.02"), capped.Weather.Muddyness);

		CProvince thawing = At(state);
		thawing.Weather.Temperature = CFixedPoint.FromInt(1);
		thawing.Weather.Frozen = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, thawing);
		Assert.Equal(original.Weather.Muddyness, thawing.Weather.Muddyness);

		// A dry hour at 10 degrees: the original's 0.002, and 0.002 more.
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.MudDryingCool, CFixedPoint.Parse("0.002"));
		CProvince cool = At(state);
		cool.Weather.Muddyness = CFixedPoint.Parse("0.5");
		CProvinceWeather.Update(state, cool);
		Assert.Equal(CFixedPoint.Parse("0.496"), cool.Weather.Muddyness);
	}

	[Fact]
	public void Warm_ground_dries_by_the_define_in_an_enhanced_game()
	{
		// A dry hour over 15 degrees on ground of no roads: the original's 0.002 and 0.005, then the define in the 0.005's place.
		CFixedPoint After(CGameState state)
		{
			CProvince warm = At(state);
			warm.Weather.Temperature = CFixedPoint.FromInt(20);
			warm.Weather.Muddyness = CFixedPoint.Parse("0.5");
			CProvinceWeather.Update(state, warm);
			return warm.Weather.Muddyness;
		}
		CGameState state = World(Climate());
		Assert.Equal(CFixedPoint.Parse("0.493"), After(state));
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.MudDryingWarm, CFixedPoint.Parse("0.002"));
		Assert.Equal(CFixedPoint.Parse("0.496"), After(state));

		// A faithful game keeps the original's.
		CGameState original = World(Climate(), enhanced: false);
		original.Defines.Set(CProvinceWeather.Section, CProvinceWeather.MudDryingWarm, CFixedPoint.Parse("0.002"));
		Assert.Equal(CFixedPoint.Parse("0.493"), After(original));
	}

	[Fact]
	public void Roads_above_the_define_keep_no_mud_off_in_an_enhanced_game()
	{
		// Heavy rain at 10 degrees under the cap of 0.02: roads of 0.8 make it 0.2 x 0.05 = 0.01 in the original's way; with
		// the define at 0.4 the mud forms as on roads of 0.4, 0.6 x 0.05 = 0.03, capped at 0.02.
		CProvince Rained(CGameState state, string infrastructure)
		{
			CProvince province = At(state);
			province.Modifier.Set(OpenHOI3.Sim.Supply.CSupplyFigures.Infrastructure, CFixedPoint.Parse(infrastructure));
			province.Weather.CloudCoverage = CFixedPoint.One;
			CProvinceWeather.Update(state, province);
			return province;
		}
		CProvince Dried(CGameState state, string infrastructure)
		{
			CProvince province = At(state);
			province.Modifier.Set(OpenHOI3.Sim.Supply.CSupplyFigures.Infrastructure, CFixedPoint.Parse(infrastructure));
			province.Weather.Muddyness = CFixedPoint.Parse("0.5");
			CProvinceWeather.Update(state, province);
			return province;
		}

		CGameState state = World(Climate());
		state.Defines.Set(CProvinceWeather.Section, CProvinceWeather.MudRainGainCap, CFixedPoint.Parse("0.02"));
		Assert.Equal(CFixedPoint.Parse("0.01"), Rained(state, "0.8").Weather.Muddyness);
		// A dry hour at 10 degrees: roads of 0.8 dry 0.8 x 0.005 = 0.004.
		Assert.Equal(CFixedPoint.Parse("0.496"), Dried(state, "0.8").Weather.Muddyness);

		state.Defines.Set(CWeatherEffects.WeatherSection, CWeatherEffects.MudRoadsFrom, CFixedPoint.Parse("0.4"));
		Assert.Equal(CFixedPoint.Parse("0.02"), Rained(state, "0.8").Weather.Muddyness);
		// Dried as on roads of 0.4: the least, 0.002.
		Assert.Equal(CFixedPoint.Parse("0.498"), Dried(state, "0.8").Weather.Muddyness);
		// Roads at the define or under it make and dry mud as they did.
		Assert.Equal(CFixedPoint.Parse("0.498"), Dried(state, "0.3").Weather.Muddyness);

		// A faithful game keeps the original's.
		CGameState original = World(Climate(), enhanced: false);
		original.Defines.Set(CWeatherEffects.WeatherSection, CWeatherEffects.MudRoadsFrom, CFixedPoint.Parse("0.4"));
		Assert.Equal(CFixedPoint.Parse("0.496"), Dried(original, "0.8").Weather.Muddyness);
	}

	[Fact]
	public void Roads_above_the_define_take_their_share_off_mud_s_toll_in_an_enhanced_game()
	{
		CGameState state = World(Climate());
		state.Defines.Set(CWeatherEffects.WeatherSection, CWeatherEffects.MuddynessMovementModifier, CFixedPoint.Parse("-0.75"));
		state.Defines.Set(CWeatherEffects.WeatherSection, OpenHOI3.Sim.Supply.CSupplyFigures.MudTax, CFixedPoint.Parse("0.9"));
		state.Defines.Set(OpenHOI3.Sim.Supply.CSupplyFigures.Military, OpenHOI3.Sim.Supply.CSupplyFigures.SupplyTax, CFixedPoint.Parse("0.2"));
		CProvince province = state.Province(0);
		province.Modifier.Set(OpenHOI3.Sim.Supply.CSupplyFigures.Infrastructure, CFixedPoint.Parse("0.7"));
		province.Weather.Muddyness = CFixedPoint.One;
		province.Weather.Temperature = CFixedPoint.FromInt(5);
		var country = new OpenHOI3.Sim.Countries.CCountry { Tag = new OpenHOI3.Sim.Countries.CCountryTag("GER"), Name = "Germany", DefinitionFile = "" };

		// Without the define, the whole toll: three quarters of the speed, and a load's 0.1 times 1.9.
		Assert.Equal(-750, CWeatherEffects.Movement(state, province, province.Weather, country));
		Assert.Equal(CFixedPoint.Parse("0.19"), OpenHOI3.Sim.Supply.CSupplyFigures.Loss(state, province));

		// From 0.4, roads of 0.7 stand half the way to ten levels and take half off.
		state.Defines.Set(CWeatherEffects.WeatherSection, CWeatherEffects.MudRoadsFrom, CFixedPoint.Parse("0.4"));
		Assert.Equal(500, CWeatherEffects.MudRoadRelief(state, province));
		Assert.Equal(-375, CWeatherEffects.Movement(state, province, province.Weather, country));
		Assert.Equal(CFixedPoint.Parse("0.145"), OpenHOI3.Sim.Supply.CSupplyFigures.Loss(state, province));

		// None at the define or under it, all of it at ten levels; damage to the roads counts.
		province.Modifier.Set(OpenHOI3.Sim.Supply.CSupplyFigures.Infrastructure, CFixedPoint.Parse("0.4"));
		Assert.Equal(-750, CWeatherEffects.Movement(state, province, province.Weather, country));
		province.Modifier.Set(OpenHOI3.Sim.Supply.CSupplyFigures.Infrastructure, CFixedPoint.One);
		Assert.Equal(0, CWeatherEffects.Movement(state, province, province.Weather, country));
		Assert.Equal(CFixedPoint.Parse("0.1"), OpenHOI3.Sim.Supply.CSupplyFigures.Loss(state, province));

		// A define of ten levels or more leaves no roads to relieve.
		state.Defines.Set(CWeatherEffects.WeatherSection, CWeatherEffects.MudRoadsFrom, CFixedPoint.One);
		Assert.Equal(-750, CWeatherEffects.Movement(state, province, province.Weather, country));

		// A faithful game keeps the original's.
		CGameState original = World(Climate(), enhanced: false);
		original.Defines.Set(CWeatherEffects.WeatherSection, CWeatherEffects.MuddynessMovementModifier, CFixedPoint.Parse("-0.75"));
		original.Defines.Set(CWeatherEffects.WeatherSection, CWeatherEffects.MudRoadsFrom, CFixedPoint.Parse("0.4"));
		CProvince faithful = original.Province(0);
		faithful.Modifier.Set(OpenHOI3.Sim.Supply.CSupplyFigures.Infrastructure, CFixedPoint.One);
		faithful.Weather.Muddyness = CFixedPoint.One;
		faithful.Weather.Temperature = CFixedPoint.FromInt(5);
		Assert.Equal(-750, CWeatherEffects.Movement(original, faithful, faithful.Weather, country));
	}

	[Fact]
	public void Mud_counts_on_ground_frozen_less_than_the_define_in_an_enhanced_game()
	{
		CGameState state = World(Climate());
		state.Defines.Set(CWeatherEffects.WeatherSection, CWeatherEffects.MuddynessMovementModifier, CFixedPoint.Parse("-0.75"));
		var weather = new CWeather { Muddyness = CFixedPoint.Parse("0.4"), Frozen = CFixedPoint.Parse("0.3"), Temperature = CFixedPoint.FromInt(5) };
		var country = new OpenHOI3.Sim.Countries.CCountry { Tag = new OpenHOI3.Sim.Countries.CCountryTag("GER"), Name = "Germany", DefinitionFile = "" };

		// The original's: any frost and the mud is nothing.
		Assert.True(CWeatherEffects.MudFrozen(state, weather));
		Assert.Equal(0, CWeatherEffects.Movement(state, state.Province(0), weather, country));

		// Half frozen before it counts: at 0.3 the mud slows, at 0.5 it does not.
		state.Defines.Set(CWeatherEffects.WeatherSection, CWeatherEffects.FrozenGroundAt, CFixedPoint.Parse("0.5"));
		Assert.False(CWeatherEffects.MudFrozen(state, weather));
		Assert.Equal(-300, CWeatherEffects.Movement(state, state.Province(0), weather, country));
		weather.Frozen = CFixedPoint.Parse("0.5");
		Assert.True(CWeatherEffects.MudFrozen(state, weather));

		// A faithful game keeps the original's.
		CGameState original = World(Climate(), enhanced: false);
		original.Defines.Set(CWeatherEffects.WeatherSection, CWeatherEffects.FrozenGroundAt, CFixedPoint.Parse("0.5"));
		weather.Frozen = CFixedPoint.Parse("0.3");
		Assert.True(CWeatherEffects.MudFrozen(original, weather));
	}
}
