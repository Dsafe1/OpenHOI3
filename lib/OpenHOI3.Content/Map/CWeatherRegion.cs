using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Content.Map;

/// <summary>
/// One region of <c>map/openhoi_weather_regions.txt</c>: the provinces it holds and the figures it gives them in the place of
/// their climate's (<see cref="CWeatherRegionReader"/>; <c>docs/mechanics/weather.md</c>, section 1a).
/// </summary>
/// <param name="Line">The line its block begins on.</param>
/// <param name="Provinces">Every number its block lists, on the map or not.</param>
public sealed record CWeatherRegion(string Name, int Line, IReadOnlyList<int> Provinces)
{
	internal CClimateFigure? Humidity { get; init; }
	internal CClimateFigure? Precipitation { get; init; }
	internal CClimateFigure? Wind { get; init; }
	internal CClimateFigure? SeaWind { get; init; }
	internal CClimateFigure? SeaPrecipitation { get; init; }
	internal CClimateFigure? FrontWind { get; init; }
	internal CClimateFigure? FrontHumidity { get; init; }
	internal CClimateFigure? SeaRainBar { get; init; }
	internal CClimateFigure? Swing { get; init; }
	internal CClimateFigure? WarmthSwing { get; init; }
	internal CClimateFigure? RainBar { get; init; }
	internal CClimateFigure? RainStrength { get; init; }
	internal CClimateFigure? SeaClearing { get; init; }
	internal CClimateFigure? SeaRainDrying { get; init; }
	internal (CFixedPoint Day, CFixedPoint Night)? Summer { get; init; }
	internal (CFixedPoint Day, CFixedPoint Night)? Winter { get; init; }

	/// <summary>Every figure of the block by its key, which the temperatures of its months are read from.</summary>
	internal Dictionary<string, CFixedPoint> Figures { get; init; } = new();

	/// <summary>Whether its provinces' temperatures are its own whatever climate they are painted with, and not their climate's.</summary>
	public bool GivesTemperatures => Summer is not null && Winter is not null;

	/// <summary>A climate with the region's figures in the place of its own.</summary>
	public CClimateSeason Over(CClimateSeason climate)
	{
		CFixedPoint summerDay = Summer?.Day ?? climate.SummerDay, summerNight = Summer?.Night ?? climate.SummerNight;
		CFixedPoint winterDay = Winter?.Day ?? climate.WinterDay, winterNight = Winter?.Night ?? climate.WinterNight;
		// The region's spring, autumn and months, else the climate's, about the region's own summer and winter.
		CClimateFigure? day = CClimateSeasonReader.YearTemperature("day", summerDay.Raw, winterDay.Raw, Figures)
			?? (climate.Day is { } climateDay ? climateDay with { Summer = summerDay.Raw, Winter = winterDay.Raw } : null);
		CClimateFigure? night = CClimateSeasonReader.YearTemperature("night", summerNight.Raw, winterNight.Raw, Figures)
			?? (climate.Night is { } climateNight ? climateNight with { Summer = summerNight.Raw, Winter = winterNight.Raw } : null);
		return climate with
		{
			Humidity = Humidity ?? climate.Humidity,
			Precipitation = Precipitation ?? climate.Precipitation,
			Wind = Wind ?? climate.Wind,
			SeaWind = SeaWind ?? climate.SeaWind,
			SeaPrecipitation = SeaPrecipitation ?? climate.SeaPrecipitation,
			FrontWind = FrontWind ?? climate.FrontWind,
			FrontHumidity = FrontHumidity ?? climate.FrontHumidity,
			SeaRainBar = SeaRainBar ?? climate.SeaRainBar,
			Swing = Swing ?? climate.Swing,
			// A region's own swing is its warmth's too, whatever its climate gives the warmth alone.
			WarmthSwing = WarmthSwing ?? (Swing is null ? climate.WarmthSwing : null),
			RainBar = RainBar ?? climate.RainBar,
			RainStrength = RainStrength ?? climate.RainStrength,
			SeaClearing = SeaClearing ?? climate.SeaClearing,
			SeaRainDrying = SeaRainDrying ?? climate.SeaRainDrying,
			SummerDay = summerDay,
			SummerNight = summerNight,
			WinterDay = winterDay,
			WinterNight = winterNight,
			Day = day,
			Night = night,
		};
	}
}
