using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Weather;

/// <summary>
/// A province's weather made again for the hour, the temperature it is pulled toward, the ranges it is held to and the
/// picture it shows: the original's <c>CWeather::Update</c>, <c>BaseTemperature</c>, <c>Clamp</c> and
/// <c>GraphicName</c>, step for step and in its integer arithmetic. See <c>docs/mechanics/weather.md</c>, section 2.
/// </summary>
public static class CProvinceWeather
{
	public const string Section = CWeatherEffects.WeatherSection;
	public const string PressureMin = "PRESSUREMIN";
	public const string PressureMax = "PRESSUREMAX";
	public const string PressureDefault = "PRESSUREDEFAULT";
	public const string PressureStep = "PRESSURESTEP";
	public const string MaxHumidity = "MAXHUMIDITY";
	public const string MinHumidity = "MINHUMIDITY";
	public const string HourlyFrozenIncrease = "HOURLYFROZENINCREASE";
	public const string HourlyThaw = "HOURLYTHAW";
	public const string TemperatureChangeSpeed = "TEMPERATURECHANGESPEED";
	public const string CloudTemperatureDrop = "CLOUDCOVERAGETEMPERATUREDROP";

	/// <summary>
	/// An enhanced game's: the share of the way to its target a province of the mod's climates goes each hour, in place
	/// of the original's step; nought, the original's step (<c>docs/mechanics/weather.md</c>, section 1a).
	/// </summary>
	public const string ClimateCatchUp = "OPENHOI_CLIMATE_CATCH_UP";

	/// <summary>
	/// An enhanced game's: the cloud a land province may hold away from a front before any of it falls as rain, in place
	/// of the original's nought, so that a sky can stay overcast without raining (<c>docs/mechanics/weather.md</c>,
	/// section 1a). Nought, or no define, keeps the original's.
	/// </summary>
	public const string LandRainBar = "OPENHOI_LAND_RAIN_BAR";

	/// <summary>
	/// An enhanced game's: the least warmth, in degrees, a land province's humidity gathers by, in place of the original's
	/// nought - so that land at nought degrees or below still gathers moisture, and clouds, rains and snows, where the
	/// original's gathers none (<c>docs/mechanics/weather.md</c>, section 1a). Nought, or no define, keeps the original's.
	/// </summary>
	public const string LandLeastWarmth = "OPENHOI_LAND_LEAST_WARMTH";

	/// <summary>
	/// An enhanced game's: the mud a land province's ground dries by each hour it does not rain for each degree above
	/// 15, on top of the original's drying by its infrastructure and its 0.005 above 15, so that mud is a season and not the year of a province without
	/// roads (<c>docs/mechanics/weather.md</c>, section 1a). Nought, or no define, keeps the original's.
	/// </summary>
	public const string MudDryingPerDegree = "OPENHOI_MUD_DRYING_PER_DEGREE";

	/// <summary>
	/// An enhanced game's: the temperature above which frozen land gathers mud as it thaws, rain or not, in place of the
	/// original's -5 or warmer - under which a night's frost in a mild winter makes mud of dry ground hour after hour
	/// (<c>docs/mechanics/weather.md</c>, section 1a). No define keeps the original's.
	/// </summary>
	public const string ThawMudAbove = "OPENHOI_THAW_MUD_ABOVE";

	/// <summary>
	/// An enhanced game's: the most mud an hour of heavy rain makes, in place of the original's
	/// <c>(1 - infrastructure) x 0.05</c>, so that a mild, wet winter is not a muddy one; mud from thawing ground is not
	/// capped (<c>docs/mechanics/weather.md</c>, section 1a). Nought, or no define, keeps the original's.
	/// </summary>
	public const string MudRainGainCap = "OPENHOI_MUD_RAIN_GAIN_CAP";

	/// <summary>
	/// An enhanced game's: the mud a land province's ground dries by each dry hour above nought and up to 15 degrees, on
	/// top of the original's (<c>docs/mechanics/weather.md</c>, section 1a). Nought, or no define, keeps the original's.
	/// </summary>
	public const string MudDryingCool = "OPENHOI_MUD_DRYING_COOL";

	/// <summary>
	/// An enhanced game's: the mud a land province's ground dries by each hour over 15 degrees, wet or dry, in place of
	/// the original's 0.005 (<c>docs/mechanics/weather.md</c>, section 1a). No define keeps the original's.
	/// </summary>
	public const string MudDryingWarm = "OPENHOI_MUD_DRYING_WARM";

	/// <summary>
	/// An enhanced game's: the temperature above which frozen land thaws, in place of the original's nought, so that an
	/// afternoon a degree above freezing does not undo a night's frost (<c>docs/mechanics/weather.md</c>, section 1a).
	/// No define keeps the original's.
	/// </summary>
	public const string ThawAbove = "OPENHOI_THAW_ABOVE";

	/// <summary>
	/// An enhanced game's: the frost frozen land loses each hour for each degree above <see cref="ThawAbove"/>, in place
	/// of the original's <c>HOURLYTHAW</c> whatever the warmth (<c>docs/mechanics/weather.md</c>, section 1a). Nought, or
	/// no define, keeps the original's.
	/// </summary>
	public const string ThawPerDegree = "OPENHOI_THAW_PER_DEGREE";

	/// <summary>
	/// An enhanced game's: the frost land gains each hour for each degree below nought when no snow is falling to freeze
	/// it, up to all of it, in place of the original's slow creep to a quarter under -2 and a half under -10
	/// (<c>docs/mechanics/weather.md</c>, section 1a). Nought, or no define, keeps the original's.
	/// </summary>
	public const string DryFrostPerDegree = "OPENHOI_DRY_FROST_PER_DEGREE";

	/// <summary>
	/// An enhanced game's years that differ (<see cref="CYearAnomaly"/>): the most, in degrees, a year's warmth moves a
	/// climate's province's target; the most, in the climate's humidity figure, its wetness moves its land's humidity; and
	/// the size of a cell of the anomalies' lattice, in pixels of the map (<c>docs/mechanics/weather.md</c>, section 1a).
	/// Nought, or no define, keeps every year alike.
	/// </summary>
	public const string YearWarmth = "OPENHOI_YEAR_WARMTH";

	/// <inheritdoc cref="YearWarmth"/>
	public const string YearWetness = "OPENHOI_YEAR_WETNESS";

	/// <inheritdoc cref="YearWarmth"/>
	public const string YearCell = "OPENHOI_YEAR_CELL";

	/// <summary>
	/// An enhanced game's spells (<see cref="CYearAnomaly"/>): as the year's warmth and wetness, drawn again every so
	/// many days of the third define over the same cells, so that a month may be harder or wetter than its year
	/// (<c>docs/mechanics/weather.md</c>, section 1a). Nought, or no define, for the first two adds none.
	/// </summary>
	public const string SpellWarmth = "OPENHOI_SPELL_WARMTH";

	/// <inheritdoc cref="SpellWarmth"/>
	public const string SpellWetness = "OPENHOI_SPELL_WETNESS";

	/// <inheritdoc cref="SpellWarmth"/>
	public const string SpellDays = "OPENHOI_SPELL_DAYS";

	/// <summary>
	/// An enhanced game's: how far a wet year or spell lowers its land's bar for cloud, in the climate's precipitation
	/// figure, at a wetness of a whole share (<c>docs/mechanics/weather.md</c>, section 1a).
	/// </summary>
	public const string WetnessCloud = "OPENHOI_WETNESS_CLOUD";

	/// <summary>
	/// An enhanced game's: the degrees by which a province's day stands under its climate's summer day at which its
	/// year's and spell's warmth move it twice as far, and in proportion between, so that winters stray from year to year
	/// more than summers and continents more than the tropics (<c>docs/mechanics/weather.md</c>, section 1a). Nought, or
	/// no define, swings every day alike.
	/// </summary>
	public const string WinterWarmth = "OPENHOI_WINTER_WARMTH";

	/// <summary>
	/// An enhanced game's winters and summers of the century (<see cref="CExtremeSeasons"/>): the share of winters, and of
	/// summers, that is one; the degrees such a winter is colder by and such a summer hotter, before the climate's swing
	/// and <see cref="WinterWarmth"/>; and the size, in pixels of the map, of the land one covers
	/// (<c>docs/mechanics/weather.md</c>, section 1a). Nought, or no define, for the first or the last has none.
	/// </summary>
	public const string ExtremeSeasonChance = "OPENHOI_EXTREME_SEASON_CHANCE";

	/// <inheritdoc cref="ExtremeSeasonChance"/>
	public const string HardWinter = "OPENHOI_HARD_WINTER";

	/// <inheritdoc cref="ExtremeSeasonChance"/>
	public const string HotSummer = "OPENHOI_HOT_SUMMER";

	/// <inheritdoc cref="ExtremeSeasonChance"/>
	public const string ExtremeSeasonCell = "OPENHOI_EXTREME_SEASON_CELL";

	/// <summary>
	/// An enhanced game's: the degrees under nought over which what falls halves, so that cold air, which holds little
	/// water, keeps an overcast sky with light snow or none (<c>docs/mechanics/weather.md</c>, section 1a).
	/// </summary>
	public const string ColdPrecipitationHalf = "OPENHOI_COLD_PRECIPITATION_HALF";

	/// <summary>An enhanced game's cloud a sea zone holds before it rains, in the place of the original's half.</summary>
	public const string SeaRainBar = "OPENHOI_SEA_RAIN_BAR";

	private const long One = CFixedPoint.Scale;

	/// <summary>
	/// The hour's weather, in the original's order: the wind dies where no front is; humidity rises with warmth and
	/// low pressure, five times the terrain's own; cloud gathers where the air is wet for its warmth and thins where not;
	/// rain is twice the cloud over a bar, and without a front burns cloud and humidity off; on land, mud and frost; the
	/// temperature steps toward its target; pressure fills back toward its default; and only then is all of it held to
	/// its range - so what each step reads of the steps before is unclamped.
	/// </summary>
	public static void Update(CGameState state, CProvince province)
	{
		CWeatherDefines defines = CWeatherDefines.Of(state);
		Update(state, province, defines, CClimateDay.Of(state, province, defines));
	}

	/// <summary>The hour, with the defines taken once for a pass over every province and the climate's figures once a day.</summary>
	public static void Update(CGameState state, CProvince province, in CWeatherDefines defines, in CClimateDay day)
	{
		CWeather weather = province.Weather;
		bool land = !province.IsSea;
		bool front = province.WeatherFront is not null;
		long wind = weather.WindSpeed.Raw;
		long humidity = weather.Humidity.Raw;
		long pressure = weather.Pressure.Raw;
		long temperature = weather.Temperature.Raw;
		long cloud = weather.CloudCoverage.Raw;
		long muddyness = weather.Muddyness.Raw;
		long frozen = weather.Frozen.Raw;

		if (!front)
		{
			// The original's wind dies away by a quarter an hour; a climate's settles a quarter of the way back to its own.
			wind = day.Calm is { } settled ? wind + (settled - wind) * 250 / One : wind * 750 / One;
		}

		// Humidity.
		long warmth = Math.Max(temperature, land ? Math.Max(defines.LandLeastWarmth, 0) : 0);
		long cap;
		if (land)
		{
			cap = day.Humidity * 5000 / One;
		}
		else
		{
			cap = 5000;
			warmth += 10000;
		}
		if (humidity >= One)
		{
			warmth = warmth * One / humidity;
		}
		long min = defines.PressureMin;
		long max = defines.PressureMax;
		long low = max == min ? 0 : (pressure - min) * One / (max - min);
		humidity += (One - low) * warmth / One * cap / One;

		// Cloud: this hour's humidity against last hour's temperature.
		long ratio = temperature > 0 ? humidity * One / temperature * 10 : humidity;
		long bar = 50000 - day.Precipitation - (land ? 30000 : 0);
		if (ratio >= bar && humidity > 0)
		{
			cloud += front ? 100 : 200;
		}
		else
		{
			cloud -= 50 * day.Clearing / One;
		}

		// Precipitation.
		long precipitation = 0;
		long rainBar = land && front ? 250 : day.RainBar;
		if (cloud > rainBar)
		{
			precipitation = 2000 * (cloud - rainBar) / One;
			// An enhanced game's cold air lets less fall: half for each step of the define under nought.
			if (defines.ColdPrecipitationHalf > 0 && temperature < 0)
			{
				precipitation = ColdShare(precipitation, -temperature, defines.ColdPrecipitationHalf);
			}
		}
		if (!front)
		{
			cloud -= precipitation * 200 / One;
			humidity -= 10000 * precipitation / One * day.RainDrying / One;
		}
		// A climate's rain may fall harder or lighter than its cloud alone would let it, the cloud burnt off the same; snow does not.
		if (day.RainStrength != One && temperature > 0)
		{
			precipitation = precipitation * day.RainStrength / One;
		}

		// Mud and frost, on land: last hour's temperature and frost, this hour's rain.
		if (land)
		{
			long infrastructure = CSupplyFigures.EffectiveInfrastructure(province);
			bool thawing = defines.ThawMudAbove is { } above ? temperature > above : temperature >= -5000;
			if (precipitation > 500 || (frozen > 0 && thawing))
			{
				long gain = (One - infrastructure) * 50 / One;
				// An enhanced game's rain makes mud no faster than its cap; ground thawing gathers it as the original's.
				if (defines.MudRainGainCap > 0 && !(frozen > 0 && thawing))
				{
					gain = Math.Min(gain, defines.MudRainGainCap);
				}
				muddyness += gain;
			}
			else
			{
				muddyness -= Math.Max(infrastructure * 5 / One, 2);
				// An enhanced game's mud dries faster above nought and under 15 degrees, where the original's barely dries.
				if (defines.MudDryingCool > 0 && temperature > 0 && temperature <= 15000)
				{
					muddyness -= defines.MudDryingCool;
				}
				// An enhanced game's mud dries faster the warmer it is above the 15 degrees the original dries faster from.
				if (defines.MudDryingPerDegree > 0 && temperature > 15000)
				{
					muddyness -= defines.MudDryingPerDegree * (temperature - 15000) / One;
				}
			}
			if (temperature > 15000)
			{
				muddyness -= defines.MudDryingWarm ?? 5;
			}
			else if (temperature < -5000)
			{
				muddyness = 0;
			}

			long freeze = defines.HourlyFrozenIncrease;
			if (temperature < 0 && precipitation > 250)
			{
				if (temperature < -5000)
				{
					frozen += freeze;
				}
			}
			else if (defines.DryFrostPerDegree > 0 && temperature < 0)
			{
				// An enhanced game's dry cold freezes by the degree, up to all of it.
				frozen = Math.Min(frozen + defines.DryFrostPerDegree * -temperature / One, One);
			}
			else if (defines.ThawAbove is { } thawAbove && temperature <= thawAbove)
			{
				// An enhanced game's ground under its thaw temperature keeps its frost.
			}
			else if (temperature < -10000 && frozen < 500)
			{
				frozen += 200 * freeze / One;
			}
			else if (temperature < -2000 && frozen < 250)
			{
				frozen += 100 * freeze / One;
			}
			else if (temperature > 0)
			{
				// An enhanced game's thaw may go by the degree above its thaw temperature.
				frozen -= defines.ThawPerDegree > 0
					? defines.ThawPerDegree * (temperature - Math.Max(defines.ThawAbove ?? 0, 0)) / One
					: defines.HourlyThaw;
			}
		}

		weather.WindSpeed = new CFixedPoint(wind);
		weather.Humidity = new CFixedPoint(humidity);
		weather.CloudCoverage = new CFixedPoint(cloud);
		weather.Precipitation = new CFixedPoint(precipitation);
		weather.Muddyness = new CFixedPoint(muddyness);
		weather.Frozen = new CFixedPoint(frozen);

		// Temperature, toward a target worked out from all of the above, unclamped.
		long target = BaseTemperature(state, province, defines, day);
		if (defines.ClimateCatchUp > 0 && day.HasClimate)
		{
			// An enhanced game's climate goes a share of the way each hour (weather.md, section 1a).
			temperature += (target - temperature) * Math.Min(defines.ClimateCatchUp, One) / One;
		}
		else
		{
			temperature = OriginalStep(state, province, defines, land, temperature, target);
		}
		weather.Temperature = new CFixedPoint(temperature);

		// Pressure fills back toward its default, except at sea under a front.
		if (pressure < defines.PressureDefault && (land || province.WeatherFront is null))
		{
			pressure += defines.PressureStep;
		}
		weather.Pressure = new CFixedPoint(pressure);

		Clamp(weather, defines);
	}

	/// <summary>
	/// The original's step toward the target: 2 on land and 1 at sea, x10 where the target is over 10 degrees away either
	/// way, x5 only where cooling by over 5, x10 again in season 3 while the speed is positive, x2 in season 5 while it is
	/// negative, all times <c>TEMPERATURECHANGESPEED</c>; down where it is above the target and up otherwise.
	/// </summary>
	private static long OriginalStep(CGameState state, CProvince province, in CWeatherDefines defines, bool land, long temperature, long target)
	{
		long step = land ? 2 : 1;
		if (target > temperature + 10000)
		{
			step *= 10;
		}
		if (target < temperature - 10000)
		{
			step *= 10;
		}
		else if (target < temperature - 5000)
		{
			step *= 5;
		}
		if (province.Climate == 0)
		{
			province.Climate = CClimate.Of(state, province);
		}
		long speed = defines.TemperatureChangeSpeed;
		if (speed > 0 && province.Climate == 3)
		{
			step *= 10;
		}
		if (speed < 0 && province.Climate == 5)
		{
			step *= 2;
		}
		long delta = step * One * speed / One;
		return temperature + (temperature > target ? -delta : delta);
	}

	/// <summary>
	/// The base of a province's temperature, which the map alone gives: 0.150 of a degree for each step of climate.bmp's
	/// palette index from 100, and its terrain's own temperature (<c>docs/mechanics/weather.md</c>, section 1).
	/// </summary>
	public static CFixedPoint MapBase(int climateIndex, CTerrain? terrain) =>
		new((climateIndex - 100) * 150L + (terrain?.Temperature.Raw ?? 0));

	/// <summary>
	/// The temperature a province is pulled toward: its base, and a season's term - colder still at a high latitude in
	/// winter, with a wind chill on frozen ground below -3 - and night's; then cloud's chill where it is over 10 degrees or
	/// at sea, and four degrees more where it is under 3 and anything falls.
	/// </summary>
	public static long BaseTemperature(CGameState state, CProvince province)
	{
		CWeatherDefines defines = CWeatherDefines.Of(state);
		return BaseTemperature(state, province, defines, CClimateDay.Of(state, province, defines));
	}

	public static long BaseTemperature(CGameState state, CProvince province, in CWeatherDefines defines, in CClimateDay climateDay)
	{
		CWeather weather = province.Weather;
		long target = province.BaseTemperature.Raw;
		if (province.Climate == 0)
		{
			province.Climate = CClimate.Of(state, province);
		}
		long latitude = climateDay.Latitude;
		if (climateDay.AlongTheCurve)
		{
			// An enhanced game's year as a curve (weather.md, section 1a): the day's figure, the original's wind chill in
			// its winter, then the night's fall.
			target = climateDay.Day;
			if (province.Climate == 5 && target < -3000 && weather.Frozen.Raw >= One)
			{
				// A climate's own wind is in its figures already: only what blows above it chills. And a climate's figures
				// are the real means, frozen days and snowy ones among them, so neither the chill's fixed 5 nor the cold
				// of what falls is taken off again.
				long chilling = weather.WindSpeed.Raw;
				if (climateDay.Calm is { } calm)
				{
					chilling = Math.Max(chilling - calm, 0);
				}
				target -= 125 * chilling / One + (climateDay.HasClimate ? 0 : 5000);
			}
			target -= province.IsNight ? climateDay.Night : 0;
			return AfterTheSeason(target, province, weather, defines, fallingChills: !climateDay.HasClimate);
		}
		switch (province.Climate)
		{
			case 3:
				target += 5000;
				target -= province.IsNight ? 2000 : 0;
				break;
			case 4:
			case 2:
				target += 1000;
				target -= province.IsNight ? 2000 : 0;
				break;
			case 1:
				target -= 1000;
				target -= latitude > 950 ? 1000 : 0;
				target -= latitude > 650 ? 1000 : 0;
				target -= province.IsNight ? 2000 : 0;
				break;
			case 5:
				target -= 4000;
				target -= latitude > 950 ? 2000 : 0;
				target -= latitude > 650 ? 4000 : 0;
				if (target < -3000 && weather.Frozen.Raw >= One)
				{
					target -= 125 * weather.WindSpeed.Raw / One + 5000;
				}
				target -= province.IsNight ? 5000 : 0;
				break;
		}
		return AfterTheSeason(target, province, weather, defines);
	}

	/// <summary>Cloud's chill where it is over 10 degrees or at sea, and four degrees more where it is under 3 and anything falls.</summary>
	private static long AfterTheSeason(long target, CProvince province, CWeather weather, in CWeatherDefines defines,
		bool fallingChills = true)
	{
		if (target > 10000 || province.IsSea)
		{
			target -= weather.CloudCoverage.Raw * defines.CloudTemperatureDrop / One;
		}
		if (fallingChills && target < 3000 && weather.Precipitation.Raw > 0)
		{
			target -= 4000;
		}
		return target;
	}

	/// <summary>
	/// Where an enhanced game draws the province's temperature along the year's curve (<see cref="CSeasonCurve"/>), its
	/// target by day and what the night takes off: a climate of <c>map/openhoi_climates.txt</c> under its unit point gives
	/// its day's and its night's temperature at the warmest and the coldest time, each drawn along the curve; otherwise, under the choice <c>smooth_seasons</c>, the original's base and its summer's and winter's
	/// terms, with the winter's cold of the high latitudes, along the curve - and no curve at all where the original has no
	/// season, at a latitude of 250 or less. <c>docs/mechanics/weather.md</c>, section 1a.
	/// </summary>
	public static bool AlongTheCurve(CGameState state, CProvince province, long latitude, out long day, out long night) =>
		AlongTheCurve(state, province, latitude, CSeasonDay.Of(state, province), out day, out night);

	/// <inheritdoc cref="AlongTheCurve(CGameState, CProvince, long, out long, out long)"/>
	/// <param name="season">The day of the year, in the place of the game's.</param>
	public static bool AlongTheCurve(CGameState state, CProvince province, long latitude, CSeasonDay season, out long day, out long night)
	{
		day = 0;
		night = 0;
		if (!state.Rules.Enhanced)
		{
			return false;
		}
		CClimateSeason? climate = ClimateOf(state, province);
		if (climate is not null)
		{
			ClimateTemperature(province, climate, season, out day, out night);
			return true;
		}
		if (!state.Rules.Chooses(Rules.EChoice.SmoothSeasons))
		{
			return false;
		}
		long baseTemperature = province.BaseTemperature.Raw;
		if (latitude <= 250)
		{
			day = baseTemperature + 5000;
			night = CSeasonCurve.SummerNight;
			return true;
		}
		long winter = -4000 - (latitude > 950 ? 2000 : 0) - (latitude > 650 ? 4000 : 0);
		long coldness = season.Cold;
		day = baseTemperature + CSeasonCurve.Between(5000, winter, coldness);
		night = CSeasonCurve.NightFall(coldness);
		return true;
	}

	/// <summary>A climate's target by day on a day of its year, blended where the mod blends them, and what the night takes off.</summary>
	public static void ClimateTemperature(CProvince province, CClimateSeason climate, CSeasonDay season, out long day, out long night)
	{
		CClimateTemperatures figures = CClimateBlend.Of(province, climate);
		if (figures.Day is not null || figures.Night is not null)
		{
			// Given for spring, autumn or months as well: the year through them.
			day = (figures.Day ?? new CClimateFigure(figures.SummerDay, figures.WinterDay)).At(season);
			night = day - (figures.Night ?? new CClimateFigure(figures.SummerNight, figures.WinterNight)).At(season);
			return;
		}
		day = CSeasonCurve.Between(figures.SummerDay, figures.WinterDay, season.Cold);
		night = day - CSeasonCurve.Between(figures.SummerNight, figures.WinterNight, season.Cold);
	}

	/// <summary>
	/// An enhanced game's warmth of the province's year and spell, in thousandths of a degree, and of a winter or a summer
	/// of the century: each stream's figure times its define and the climate's <c>warmth_swing</c>, else its <c>swing</c>; nought without them.
	/// </summary>
	public static long Warmth(CGameState state, CProvince province, in CWeatherDefines defines) =>
		ClimateOf(state, province) is { } climate ? Warmth(state, province, climate, CSeasonDay.Of(state, province), defines) : 0;

	/// <inheritdoc cref="Warmth(CGameState, CProvince, in CWeatherDefines)"/>
	internal static long Warmth(CGameState state, CProvince province, CClimateSeason climate, CSeasonDay season, in CWeatherDefines defines)
	{
		long cell = defines.YearCell / One;
		long warmth = 0;
		if (defines.YearWarmth != 0)
		{
			warmth += defines.YearWarmth * CYearAnomaly.Of(state, province, CYearAnomaly.Warmth, cell) / One;
		}
		if (defines.SpellWarmth != 0)
		{
			warmth += defines.SpellWarmth * CYearAnomaly.Of(state, province, CYearAnomaly.SpellWarmth, cell, (int)(defines.SpellDays / One)) / One;
		}
		warmth += CExtremeSeasons.Warmth(state, province, season, defines);
		return warmth * SwingOf(climate.WarmthSwing ?? climate.Swing, season) / One;
	}

	/// <summary>
	/// An enhanced game's wetness of the province's year and spell, a share in thousandths by which its land's humidity
	/// figure and a front's moisture over it move: each stream's figure times its define and the climate's
	/// <c>swing</c>, within a whole share either way; nought without them.
	/// </summary>
	public static long Wetness(CGameState state, CProvince province, in CWeatherDefines defines) =>
		ClimateOf(state, province) is { } climate ? Wetness(state, province, climate, CSeasonDay.Of(state, province), defines) : 0;

	/// <inheritdoc cref="Wetness(CGameState, CProvince, in CWeatherDefines)"/>
	internal static long Wetness(CGameState state, CProvince province, CClimateSeason climate, CSeasonDay season, in CWeatherDefines defines)
	{
		long cell = defines.YearCell / One;
		long wet = 0;
		if (defines.YearWetness != 0)
		{
			wet += defines.YearWetness * CYearAnomaly.Of(state, province, CYearAnomaly.Wetness, cell) / One;
		}
		if (defines.SpellWetness != 0)
		{
			wet += defines.SpellWetness * CYearAnomaly.Of(state, province, CYearAnomaly.SpellWetness, cell, (int)(defines.SpellDays / One)) / One;
		}
		// Never more than the whole of the figure either way, so that a climate's humidity never turns across nought.
		return Math.Clamp(wet * SwingOf(climate.Swing, season) / One, -One, One);
	}

	/// <summary>
	/// How strongly a climate or region lets the years and spells move its provinces: its <paramref name="swing"/> that
	/// day, never below nought; the whole without one.
	/// </summary>
	private static long SwingOf(CClimateFigure? swing, CSeasonDay season)
	{
		return swing is null ? One : Math.Max(swing.At(season), 0);
	}

	/// <summary>
	/// What falls in air <paramref name="below"/> thousandths of a degree under nought: halved for each whole
	/// <paramref name="half"/>, and between two halvings drawn along the straight line from one to the next.
	/// </summary>
	public static long ColdShare(long precipitation, long below, long half)
	{
		long steps = below / half;
		if (steps >= 30)
		{
			return 0;
		}
		long whole = precipitation >> (int)steps;
		long part = below % half;
		return whole - (whole / 2) * part / half;
	}

	/// <summary>
	/// The climate of the mod's <c>map/openhoi_climates.txt</c> the province is painted with, in an enhanced game, with
	/// its weather region's figures in the place of the climate's where <c>map/openhoi_weather_regions.txt</c> gives it
	/// one; or none.
	/// </summary>
	public static CClimateSeason? ClimateOf(CGameState state, CProvince province)
	{
		if (province.Id < state.RegionalClimates.Count && state.RegionalClimates[province.Id] is { } regional && state.Rules.Enhanced)
		{
			return regional;
		}
		IReadOnlyList<CClimateSeason?> climates = state.ClimateSeasons;
		return state.Rules.Enhanced && province.ClimateIndex >= 0 && province.ClimateIndex < climates.Count
			? climates[province.ClimateIndex]
			: null;
	}

	/// <summary>Each figure held to its range, in the original's order.</summary>
	public static void Clamp(CGameState state, CWeather weather) => Clamp(weather, CWeatherDefines.Of(state));

	public static void Clamp(CWeather weather, in CWeatherDefines defines)
	{
		weather.WindSpeed = Within(weather.WindSpeed, 0, 200000);
		weather.Temperature = Within(weather.Temperature, -50000, 50000);
		weather.Humidity = Within(weather.Humidity, defines.MinHumidity, defines.MaxHumidity);
		weather.Muddyness = Within(weather.Muddyness, 0, One);
		weather.Frozen = Within(weather.Frozen, 0, One);
		weather.Precipitation = Within(weather.Precipitation, 0, One);
		weather.Pressure = Within(weather.Pressure, defines.PressureMin, defines.PressureMax);
		weather.CloudCoverage = Within(weather.CloudCoverage, 0, One);
	}

	/// <summary>
	/// The picture the weather shows: snow, or a snowstorm in the wind, where it falls and it is under -5; else rain, or
	/// a storm; else overcast, partly cloudy or clear by the cloud - against the six <c>GFX_*_LIMIT</c> defines.
	/// </summary>
	public static EWeatherPicture Picture(CGameState state, CWeather weather) => Picture(weather, CWeatherDefines.Of(state));

	public static EWeatherPicture Picture(CWeather weather, in CWeatherDefines defines)
	{
		long rain = weather.Precipitation.Raw;
		long wind = weather.WindSpeed.Raw;
		long cloud = weather.CloudCoverage.Raw;
		if (rain > defines.SnowLimit && weather.Temperature.Raw < -5000)
		{
			return wind > defines.SnowStormLimit ? EWeatherPicture.Snowstorm : EWeatherPicture.Snow;
		}
		if (rain > defines.RainLimit)
		{
			return wind > defines.StormLimit ? EWeatherPicture.Storm : EWeatherPicture.Rain;
		}
		if (cloud > defines.CloudLimit)
		{
			return EWeatherPicture.Overcast;
		}
		return cloud > defines.PartialCloudLimit ? EWeatherPicture.PartlyCloudy : EWeatherPicture.Clear;
	}

	private static CFixedPoint Within(CFixedPoint value, long least, long most)
	{
		return new CFixedPoint(Math.Clamp(value.Raw, least, Math.Max(least, most)));
	}
}
