using System;
using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The weather's eight figures as custom map sources, each in colours of its own. See
/// <c>docs/mechanics/custommapmodes.md</c>, section 9.
/// </summary>
public static class CWeatherMapSources
{
	private const long Degree = CFixedPoint.Scale;

	private static readonly long[] Shares = { 0, 100, 200, 300, 400, 500, 600, 700, 800, 900 };
	private static readonly long[] Winds = { 1000, 2000, 5000, 10000, 15000, 20000, 30000, 45000, 70000, 100000 };

	/// <summary>Four blues, the coldest first; three greens; three reds, the hottest last.</summary>
	private static readonly CCustomMapShade[] Temperatures =
	{
		Shade(10, 20, 110, 0.62f), Shade(25, 60, 190, 0.55f), Shade(60, 120, 235, 0.48f), Shade(130, 185, 255, 0.42f),
		Shade(70, 200, 130, 0.32f), Shade(60, 185, 50, 0.32f), Shade(150, 205, 50, 0.36f),
		Shade(250, 110, 70, 0.45f), Shade(225, 50, 35, 0.55f), Shade(140, 0, 10, 0.62f),
	};

	/// <summary>Five violets, the lowest first; the pressure at rest, which lays nothing on the ground; four oranges.</summary>
	private static readonly CCustomMapShade[] Pressures =
	{
		Shade(70, 0, 110, 0.65f), Shade(115, 40, 165, 0.55f), Shade(150, 90, 205, 0.45f), Shade(185, 145, 230, 0.35f),
		Shade(215, 195, 240, 0.25f), Shade(240, 240, 240, 0f), Shade(255, 225, 160, 0.25f), Shade(250, 190, 95, 0.35f),
		Shade(235, 145, 40, 0.45f), Shade(200, 95, 0, 0.55f),
	};

	/// <summary>The eight, in their list's order.</summary>
	public static List<CCustomMapSource> Of(CGameState state) => new()
	{
		Figure("temperature", ECustomMapUnit.Degrees, TemperatureBands(state), Temperatures, sea: true, weather => weather.Temperature.Raw),
		Figure("mud", ECustomMapUnit.Percent, Shares, Ramp((205, 165, 105), (70, 35, 5), 0.2f, 0.75f), sea: false,
			// An enhanced game shows no mud on ground frozen enough that it counts for nothing.
			weather => state.Rules.Enhanced && CWeatherEffects.MudFrozen(state, weather) ? null : Some(weather.Muddyness.Raw)),
		Figure("frozen", ECustomMapUnit.Percent, Shares, Ramp((120, 190, 235), (238, 249, 255), 0.25f, 0.8f), sea: false, weather => Some(weather.Frozen.Raw)),
		Figure("precipitation", ECustomMapUnit.Percent, Shares, Ramp((150, 200, 245), (10, 30, 140), 0.25f, 0.7f), sea: true, weather => Some(weather.Precipitation.Raw)),
		Figure("overcast", ECustomMapUnit.Percent, Shares, Ramp((220, 220, 225), (70, 75, 85), 0.15f, 0.65f), sea: true, weather => Some(weather.CloudCoverage.Raw)),
		// Humidity is kept in percent, the others as shares of one.
		Figure("humidity", ECustomMapUnit.Percent, Shares, Ramp((190, 235, 225), (0, 90, 95), 0.15f, 0.6f), sea: true, weather => Some(weather.Humidity.Raw / 100)),
		Figure("wind_speed", ECustomMapUnit.Amount, Winds, Ramp((225, 205, 245), (85, 0, 130), 0.2f, 0.7f), sea: true,
			weather => weather.WindSpeed.Raw < Winds[0] ? null : weather.WindSpeed.Raw),
		Figure("pressure", ECustomMapUnit.Amount, PressureBands(state), Pressures, sea: true, weather => weather.Pressure.Raw),
	};

	private static CCustomMapSource Figure(string key, ECustomMapUnit unit, long[] bands, CCustomMapShade[] ramp, bool sea, Func<CWeather, long?> value) => new()
	{
		Kind = ECustomMapKind.Weather,
		Key = key,
		Label = CCustomMapSources.TextPrefix + key.ToUpperInvariant(),
		Explanation = CCustomMapSources.TextPrefix + key.ToUpperInvariant() + "_DESC",
		Scale = ECustomMapScale.Bands,
		Unit = unit,
		Bands = bands,
		Ramp = ramp,
		Sea = sea,
		Value = (_, province) => value(province.Weather),
	};

	private static long? Some(long value) => value <= 0 ? null : value;

	/// <summary>
	/// The blues up to the temperature the cold begins to tell on land units at, under it alone; the reds from the one the
	/// heat does, over it alone, as the rules ask (<c>CWeatherEffects</c>); and the greens in three even parts between.
	/// </summary>
	private static long[] TemperatureBands(CGameState state)
	{
		long low = state.Defines[CWeatherEffects.WeatherSection, CWeatherEffects.LandLowTemperatureThreshold].Raw;
		long high = Math.Max(low, state.Defines[CWeatherEffects.WeatherSection, CWeatherEffects.LandHighTemperatureThreshold].Raw);
		long Between(int third) => Math.Clamp((long)Math.Round((low + (high - low) * third / 3.0) / Degree) * Degree, low, high);
		return new[]
		{
			Math.Min(-50 * Degree, low - 20 * Degree), low - 20 * Degree, low - 10 * Degree, low - 5 * Degree,
			low, Between(1), Between(2),
			high + 1, high + 5 * Degree, high + 10 * Degree,
		};
	}

	/// <summary>Five even steps from the least pressure to where it rests, the step at rest, and four more to the most.</summary>
	private static long[] PressureBands(CGameState state)
	{
		CWeatherDefines defines = CWeatherDefines.Of(state);
		long least = defines.PressureMin, rest = Math.Max(least, defines.PressureDefault), most = Math.Max(rest, defines.PressureMax);
		var bands = new long[CCustomMapScale.Shades];
		for (int step = 0; step < 5; step++)
		{
			bands[step] = least + (rest - least) * step / 5;
			bands[step + 5] = rest + (most - rest) * step / 5;
		}
		return bands;
	}

	private static CCustomMapShade Shade(int r, int g, int b, float strength) => new(new CColor(r / 255f, g / 255f, b / 255f), strength);

	/// <summary>Ten even steps from one colour and strength to another.</summary>
	private static CCustomMapShade[] Ramp((int R, int G, int B) from, (int R, int G, int B) to, float weakest, float strongest)
	{
		var ramp = new CCustomMapShade[CCustomMapScale.Shades];
		for (int i = 0; i < ramp.Length; i++)
		{
			float t = i / (float)(ramp.Length - 1);
			int Mix(int a, int b) => (int)MathF.Round(a + (b - a) * t);
			ramp[i] = Shade(Mix(from.R, to.R), Mix(from.G, to.G), Mix(from.B, to.B), weakest + (strongest - weakest) * t);
		}
		return ramp;
	}
}
