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

	public const string ProvincesKey = "provinces";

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
		CWeatherRegion?[] regionOf = ByProvince(root, climates, climateIndices, warn, file);
		var regional = new CClimateSeason?[climateIndices.Count];
		for (int id = 0; id < regional.Length; id++)
		{
			regional[id] = regionOf[id] is { } region && ClimateAt(climates, climateIndices[id]) is { } climate ? region.Over(climate) : null;
		}
		return regional;
	}

	/// <summary>Each province's region, by province id, null for a province in none; empty where the mod gives no file: for the map editor.</summary>
	public static IReadOnlyList<CWeatherRegion?> ByProvince(CDirectorySettings directories, IReadOnlyList<CClimateSeason?> climates,
		IReadOnlyList<int> climateIndices, Action<string> warn)
	{
		string path = directories.Resolve(FileName);
		if (!File.Exists(path) || climates.Count == 0)
		{
			return Array.Empty<CWeatherRegion?>();
		}
		try
		{
			return ByProvince(ClausewitzParser.ParseFile(path), climates, climateIndices, warn, path);
		}
		catch (Exception e)
		{
			warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			return Array.Empty<CWeatherRegion?>();
		}
	}

	private static CClimateSeason? ClimateAt(IReadOnlyList<CClimateSeason?> climates, int index) =>
		index >= 0 && index < climates.Count ? climates[index] : null;

	/// <summary>Each province's region: the first that lists it, also where it is painted with no climate and so takes nothing from it.</summary>
	private static CWeatherRegion?[] ByProvince(ClausewitzNode root, IReadOnlyList<CClimateSeason?> climates,
		IReadOnlyList<int> climateIndices, Action<string> warn, string file)
	{
		var regionOf = new CWeatherRegion?[climateIndices.Count];
		foreach (CWeatherRegion region in Regions(root, warn, file))
		{
			foreach (int id in region.Provinces)
			{
				if (id <= 0 || id >= climateIndices.Count)
				{
					warn(CDiagnostics.Located(file, region.Line, $"{region.Name}: province {id} is not on the map"));
					continue;
				}
				if (ClimateAt(climates, climateIndices[id]) is null)
				{
					warn(CDiagnostics.Located(file, region.Line, $"{region.Name}: province {id} has no climate of {CClimateSeasonReader.FileName}; it keeps the original's weather"));
					regionOf[id] ??= region;
					continue;
				}
				if (regionOf[id] is { } first)
				{
					warn(CDiagnostics.Located(file, region.Line, $"{region.Name}: province {id} is in {first.Name} already; the first is kept"));
					continue;
				}
				regionOf[id] = region;
			}
		}
		return regionOf;
	}

	private static IEnumerable<CWeatherRegion> Regions(ClausewitzNode root, Action<string> warn, string file)
	{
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
			yield return new CWeatherRegion(entry.Key!, entry.Line, members)
			{
				Humidity = humidity, Precipitation = precipitation, Wind = wind, SeaWind = seaWind, SeaPrecipitation = seaPrecipitation,
				FrontWind = frontWind, FrontHumidity = frontHumidity, SeaRainBar = seaRainBar, Swing = swing, WarmthSwing = warmthSwing,
				RainBar = rainBar, RainStrength = rainStrength, SeaClearing = seaClearing, SeaRainDrying = seaRainDrying,
				Summer = summer, Winter = winter, Figures = figures,
			};
		}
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
