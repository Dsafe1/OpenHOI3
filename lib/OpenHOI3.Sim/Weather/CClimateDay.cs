using System;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Weather;

/// <summary>
/// What of a province's weather is the same in every hour of a day: its climate's figures for the day, drawn along the
/// year and moved by the year's and the spell's warmth and wetness, or its terrain's where it has none. It is made from
/// the date, the seed, the map, the defines and the rules alone, never from the weather itself, so that it may be worked
/// out once a day (<see cref="CClimateDays"/>) or at every asking, and is the same
/// (<c>docs/mechanics/weather.md</c>, section 1a; <c>docs/performance.md</c>, section 66).
/// </summary>
/// <param name="HasClimate">Whether the mod's climates name it.</param>
/// <param name="Humidity">How fast its land gathers humidity.</param>
/// <param name="Precipitation">How readily its air gathers cloud.</param>
/// <param name="RainBar">The cloud it holds before it rains, away from a front on land.</param>
/// <param name="Calm">The wind it settles back to; none for the original's calm.</param>
/// <param name="Latitude">Its latitude, as the original's season terms read it.</param>
/// <param name="AlongTheCurve">Whether its temperature is drawn along the year's curve.</param>
/// <param name="Day">Along the curve, its target by day, the year's and the spell's warmth in it.</param>
/// <param name="Night">Along the curve, what the night takes off.</param>
/// <param name="FrontHumidity">The share of a front's moisture its land takes.</param>
/// <param name="FrontWind">The share of a front's wind it takes.</param>
/// <param name="RainStrength">How hard it rains on its land, a share of what the cloud alone would let fall.</param>
/// <param name="Clearing">How fast its sky clears where the air is dry, a share of the original's rate.</param>
/// <param name="RainDrying">How much of the air's moisture its rain takes, a share of the original's.</param>
public readonly record struct CClimateDay(bool HasClimate, long Humidity, long Precipitation, long RainBar, long? Calm,
	long Latitude, bool AlongTheCurve, long Day, long Night, long FrontHumidity, long FrontWind,
	long RainStrength = CFixedPoint.Scale, long Clearing = CFixedPoint.Scale, long RainDrying = CFixedPoint.Scale)
{
	private const long One = CFixedPoint.Scale;

	public static CClimateDay Of(CGameState state, CProvince province, in CWeatherDefines defines)
	{
		bool land = !province.IsSea;
		long humidity = province.Terrain?.Humidity.Raw ?? 0;
		long precipitation = province.Terrain?.Precipitation.Raw ?? 0;
		long rainBar = land ? defines.LandRainBar : defines.SeaRainBar > 0 ? defines.SeaRainBar : 500;
		long frontHumidity = defines.FrontLandHumidity;
		long frontWind = One;
		long rainStrength = One;
		long clearing = One;
		long rainDrying = One;
		long? calm = null;
		long latitude = CDaylight.Latitude(state, province);

		CClimateSeason? climate = CProvinceWeather.ClimateOf(state, province);
		if (climate is null)
		{
			bool curve = CProvinceWeather.AlongTheCurve(state, province, latitude, out long plainDay, out long plainNight);
			return new CClimateDay(false, humidity, precipitation, rainBar, calm, latitude, curve, plainDay, plainNight,
				frontHumidity, frontWind);
		}

		// An enhanced game's climate may give its land its own humidity and cloud in place of the terrain's, and any
		// province its own wind in place of the calm (weather.md, section 1a).
		CSeasonDay season = CSeasonDay.Of(state, province);
		if (land)
		{
			// An enhanced game's year may be wetter or drier than the climate's mean, by a share of the figure, so that a
			// dry climate's year never turns to a desert's nor a desert's to a wet one.
			long wet = CProvinceWeather.Wetness(state, province, climate, season, defines);
			long? own = climate.Humidity?.At(season);
			if (own is { } gathers)
			{
				humidity = gathers + Math.Abs(gathers) * wet / One;
			}
			// A wet year or spell clouds its land over more readily, a dry one less.
			if (climate.Precipitation is { } clouds)
			{
				precipitation = clouds.At(season) + defines.WetnessCloud * wet / One;
			}
			rainBar = climate.RainBar?.At(season) ?? rainBar;
			rainStrength = Math.Max(climate.RainStrength?.At(season) ?? One, 0);
			frontHumidity = climate.FrontHumidity is { } share
				? Math.Clamp(share.At(season), 0, One)
				: defines.FrontAridHumidity is { } arid && own < 0 ? arid : defines.FrontLandHumidity;
			// And hands its land more of a front's moisture, a dry one less.
			frontHumidity = Math.Max(frontHumidity + frontHumidity * wet / One, 0);
		}
		else
		{
			precipitation = climate.SeaPrecipitation?.At(season) ?? precipitation;
			rainBar = climate.SeaRainBar?.At(season) ?? rainBar;
			clearing = Math.Max(climate.SeaClearing?.At(season) ?? One, 0);
			rainDrying = Math.Max(climate.SeaRainDrying?.At(season) ?? One, 0);
		}
		calm = climate.WindOver(!land)?.At(season);
		if (climate.FrontWind is { } wind)
		{
			frontWind = Math.Max(wind.At(season), 0);
		}

		CProvinceWeather.ClimateTemperature(province, climate, season, out long day, out long night);
		// An enhanced game's year may be warmer or colder than the climate's mean.
		long warmth = CProvinceWeather.Warmth(state, province, climate, season, defines);
		if (defines.WinterWarmth > 0)
		{
			// The further under its summer, the harder the year swings it.
			long under = Math.Max(CClimateBlend.Of(province, climate).SummerDay - day, 0);
			warmth += warmth * under / defines.WinterWarmth;
		}
		day += warmth;
		return new CClimateDay(true, humidity, precipitation, rainBar, calm, latitude, true, day, night, frontHumidity, frontWind,
			rainStrength, clearing, rainDrying);
	}
}
