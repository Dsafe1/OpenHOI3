using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Content.Map;

/// <summary>
/// Reads <c>map/openhoi_weather_regions.txt</c>, an enhanced game's weather regions: a block for each, under a name of
/// the mod's, the provinces it holds and the weather figures they take in the place of their climate's - any a climate
/// gives, each for the year or by <c>summer_</c> and <c>winter_</c>:
///
///     russia_plain = { provinces = { 241 242 245 } summer_humidity = 0.3 winter_humidity = 1 winter_precipitation = 10 summer_precipitation = 0 }
///
/// A region may give a season's temperatures too, as a climate gives them - <c>winter_day = -2 winter_night = -9</c>,
/// and a day's and a night's for mid-spring, mid-autumn or a month, <c>oct_day = 29</c>, which then stand in the place
/// of all of its climate's; without them the climate's are kept, drawn about the region's own summer and winter.
/// A province keeps its climate's temperatures and whatever figure the region does not give. So the climates of
/// <c>map/openhoi_climates.txt</c>, which <c>climate.bmp</c>'s 256 palette places bound, group the map by its
/// temperatures, and the regions by its rain, without a place of the palette each. The original never opens the file
/// (<c>docs/mechanics/weather.md</c>, section 1a). Anything else is reported and passed over: a key that is not one of
/// these, a province that is not on the map, has no climate of the file's or is in a region already.
/// </summary>
public static class CWeatherRegionReader
{
	public const string FileName = "map/openhoi_weather_regions.txt";

	private const string ProvincesKey = "provinces";

	/// <summary>
	/// Each province's climate with its region's figures in the place of its own, by province id - null for a province
	/// in no region; empty where the mod gives no file.
	/// </summary>
	public static IReadOnlyList<CClimateSeason?> Read(CDirectorySettings directories, IReadOnlyList<CClimateSeason?> climates,
		IReadOnlyList<int> climateIndices, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		string path = directories.Resolve(FileName);
		if (!File.Exists(path) || climates.Count == 0)
		{
			return Array.Empty<CClimateSeason?>();
		}
		ClausewitzNode root;
		try
		{
			root = ClausewitzParser.ParseFile(path);
		}
		catch (Exception e)
		{
			warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			return Array.Empty<CClimateSeason?>();
		}
		return Read(root, climates, climateIndices, warn, path);
	}

	/// <summary>The regions of a file already parsed, laid over the climates of the provinces by their palette indices.</summary>
	public static IReadOnlyList<CClimateSeason?> Read(ClausewitzNode root, IReadOnlyList<CClimateSeason?> climates,
		IReadOnlyList<int> climateIndices, Action<string> warn, string file = FileName)
	{
		var regional = new CClimateSeason?[climateIndices.Count];
		var regionOf = new string?[climateIndices.Count];
		foreach (ClausewitzNode entry in root.Children)
		{
			if (!entry.IsBlock || string.IsNullOrEmpty(entry.Key))
			{
				warn(CDiagnostics.Located(file, entry.Line, $"'{entry.Key ?? entry.Value}' is not a weather region: a region is a block, name = {{ provinces = {{ .. }} humidity = .. }}"));
				continue;
			}
			var members = new List<int>();
			var figures = new Dictionary<string, CFixedPoint>(StringComparer.OrdinalIgnoreCase);
			foreach (ClausewitzNode figure in entry.Children)
			{
				string key = figure.Key ?? "";
				if (key.Equals(ProvincesKey, StringComparison.OrdinalIgnoreCase) && figure.IsBlock)
				{
					foreach (ClausewitzNode member in figure.Children)
					{
						string text = member.Key ?? member.Value ?? "";
						if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
						{
							members.Add(id);
						}
						else
						{
							warn(CDiagnostics.Located(file, member.Line, $"{entry.Key}: '{text}' is not a province's number"));
						}
					}
				}
				else if (CClimateSeasonReader.IsWeatherKey(key) || CClimateSeasonReader.IsTemperatureKey(key))
				{
					if (CFixedPoint.TryParse(figure.Value, out CFixedPoint amount))
					{
						figures[key] = amount;
					}
					else
					{
						warn(CDiagnostics.Located(file, figure.Line, $"{entry.Key}: {key} '{figure.Value}' is not a number; it is left out"));
					}
				}
				else
				{
					warn(CDiagnostics.Located(file, figure.Line, $"{entry.Key}: '{key}' is not read; a weather region has {ProvincesKey} = {{ .. }} and, "
						+ "a season's temperatures, a day's and a night's by spring_, autumn_ and the months jan_ to dec_, and, for the year or by summer_ and winter_ with spring_, autumn_ and the months jan_ to dec_, humidity, precipitation, "
						+ "wind, sea_wind, sea_precipitation, sea_rain_bar, rain_bar, rain_strength, sea_clearing, sea_rain_drying, front_wind, front_humidity, swing and warmth_swing"));
				}
			}
			CClimateFigure? humidity = CClimateSeasonReader.Weather(entry, "humidity", figures, file, warn);
			CClimateFigure? precipitation = CClimateSeasonReader.Weather(entry, "precipitation", figures, file, warn);
			CClimateFigure? wind = CClimateSeasonReader.Weather(entry, "wind", figures, file, warn);
			CClimateFigure? seaWind = CClimateSeasonReader.Weather(entry, "sea_wind", figures, file, warn);
			CClimateFigure? seaPrecipitation = CClimateSeasonReader.Weather(entry, "sea_precipitation", figures, file, warn);
			CClimateFigure? frontWind = CClimateSeasonReader.Weather(entry, "front_wind", figures, file, warn);
			CClimateFigure? frontHumidity = CClimateSeasonReader.Weather(entry, "front_humidity", figures, file, warn);
			CClimateFigure? seaRainBar = CClimateSeasonReader.Weather(entry, "sea_rain_bar", figures, file, warn);
			CClimateFigure? swing = CClimateSeasonReader.Weather(entry, "swing", figures, file, warn);
			CClimateFigure? warmthSwing = CClimateSeasonReader.Weather(entry, "warmth_swing", figures, file, warn);
			CClimateFigure? rainBar =CClimateSeasonReader.Weather(entry, "rain_bar", figures, file, warn);
			CClimateFigure? rainStrength = CClimateSeasonReader.Weather(entry, "rain_strength", figures, file, warn);
			CClimateFigure? seaClearing = CClimateSeasonReader.Weather(entry, "sea_clearing", figures, file, warn);
			CClimateFigure? seaRainDrying = CClimateSeasonReader.Weather(entry, "sea_rain_drying", figures, file, warn);
			(CFixedPoint Day, CFixedPoint Night)? summer = Temperatures(entry, "summer", CSeasonCurve.SummerNight, figures, file, warn);
			(CFixedPoint Day, CFixedPoint Night)? winter = Temperatures(entry, "winter", CSeasonCurve.WinterNight, figures, file, warn);
			foreach (int id in members)
			{
				if (id <= 0 || id >= climateIndices.Count)
				{
					warn(CDiagnostics.Located(file, entry.Line, $"{entry.Key}: province {id} is not on the map"));
					continue;
				}
				int index = climateIndices[id];
				if (index < 0 || index >= climates.Count || climates[index] is not { } climate)
				{
					warn(CDiagnostics.Located(file, entry.Line, $"{entry.Key}: province {id} has no climate of {CClimateSeasonReader.FileName}; it keeps the original's weather"));
					continue;
				}
				if (regionOf[id] is { } first)
				{
					warn(CDiagnostics.Located(file, entry.Line, $"{entry.Key}: province {id} is in {first} already; the first is kept"));
					continue;
				}
				regionOf[id] = entry.Key;
				CFixedPoint summerDay = summer?.Day ?? climate.SummerDay, summerNight = summer?.Night ?? climate.SummerNight;
				CFixedPoint winterDay = winter?.Day ?? climate.WinterDay, winterNight = winter?.Night ?? climate.WinterNight;
				// The region's spring, autumn and months, else the climate's, about the region's own summer and winter.
				CClimateFigure? day = CClimateSeasonReader.YearTemperature("day", summerDay.Raw, winterDay.Raw, figures)
					?? (climate.Day is { } climateDay ? climateDay with { Summer = summerDay.Raw, Winter = winterDay.Raw } : null);
				CClimateFigure? night = CClimateSeasonReader.YearTemperature("night", summerNight.Raw, winterNight.Raw, figures)
					?? (climate.Night is { } climateNight ? climateNight with { Summer = summerNight.Raw, Winter = winterNight.Raw } : null);
				regional[id] = climate with
				{
					Humidity = humidity ?? climate.Humidity,
					Precipitation = precipitation ?? climate.Precipitation,
					Wind = wind ?? climate.Wind,
					SeaWind = seaWind ?? climate.SeaWind,
					SeaPrecipitation = seaPrecipitation ?? climate.SeaPrecipitation,
					FrontWind = frontWind ?? climate.FrontWind,
					FrontHumidity = frontHumidity ?? climate.FrontHumidity,
					SeaRainBar = seaRainBar ?? climate.SeaRainBar,
					Swing = swing ?? climate.Swing,
					// A region's own swing is its warmth's too, whatever its climate gives the warmth alone.
					WarmthSwing = warmthSwing ?? (swing is null ? climate.WarmthSwing : null),
					RainBar = rainBar ?? climate.RainBar,
					RainStrength = rainStrength ?? climate.RainStrength,
					SeaClearing = seaClearing ?? climate.SeaClearing,
					SeaRainDrying = seaRainDrying ?? climate.SeaRainDrying,
					SummerDay = summerDay,
					SummerNight = summerNight,
					WinterDay = winterDay,
					WinterNight = winterNight,
					Day = day,
					Night = night,
				};
			}
		}
		return regional;
	}

	/// <summary>
	/// A season's day and night where the region gives them, as a climate gives them; none where it gives neither, keeping
	/// the climate's.
	/// </summary>
	private static (CFixedPoint Day, CFixedPoint Night)? Temperatures(ClausewitzNode entry, string season, long nightFall,
		Dictionary<string, CFixedPoint> figures, string file, Action<string> warn)
	{
		if (!figures.ContainsKey(season) && !figures.ContainsKey(season + "_day") && !figures.ContainsKey(season + "_night"))
		{
			return null;
		}
		return CClimateSeasonReader.Season(entry, season, nightFall, figures, file, warn, out CFixedPoint day, out CFixedPoint night)
			? (day, night) : null;
	}
}
