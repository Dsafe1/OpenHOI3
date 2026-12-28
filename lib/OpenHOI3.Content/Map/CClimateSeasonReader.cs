using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Content.Map;

/// <summary>
/// Reads <c>map/openhoi_climates.txt</c>, an enhanced game's climates: a block for each, under a name of the mod's, the
/// palette index of <c>climate.bmp</c> it is painted with and, in degrees, the mean of its day and of its night at the
/// warmest and the coldest time of the year:
///
///     subarctic = { index = 22 summer_day = 17.0 summer_night = 11.5 winter_day = -16.5 winter_night = -19.0 }
///
/// A season may give one figure instead, <c>summer = 14.5</c> or <c>winter = -18.0</c>, the mean of day and night,
/// which the day stands half the original's night fall above and the night as far below: 2 degrees in summer, 5 in
/// winter. A day's and a night's temperature may also be given for mid-spring and mid-autumn, <c>autumn_day = 27
/// autumn_night = 16</c>, and for the middle of any month, <c>nov_night = 12</c>, which the year is then drawn through
/// as a weather figure's is - so that a coast the sea keeps warm into the autumn is warmer in October than in April.
/// The original never opens the file. A province painted with an index the file names is pulled toward that
/// climate along the year's curve, in place of the original's base, terrain and season (<c>docs/mechanics/weather.md</c>,
/// section 1a); an index it does not name keeps the original's rule. Anything else in the file is reported and passed
/// over: a key that is not one of these, an index outside 0 to 255 or given twice, a figure that is not a number, a
/// season given both ways or neither.
///
/// Figures of its weather may stand beside the temperatures, each optional and each given once for the whole year
/// or as a summer's and a winter's, drawn along the same curve - <c>humidity = 0.3</c>, or <c>summer_humidity = 0.4
/// winter_humidity = 0.1</c>: <c>humidity</c>, how fast its land gathers humidity, in the place of the terrain's key of
/// that name; <c>precipitation</c>, how readily its air gathers cloud, in the place of the terrain's; <c>wind</c>,
/// the wind it settles back to away from a front, and <c>sea_wind</c> the same for its sea zones where it differs;
/// <c>sea_precipitation</c>, how readily the air of its sea zones gathers cloud, in the place of their terrain's;
/// <c>sea_rain_bar</c>, the cloud its sea zones hold before it rains; <c>sea_clearing</c>, how
/// fast the sky over them clears where the air is dry, and <c>sea_rain_drying</c>, how much of the air's moisture their rain
/// takes, each a share of the original's; <c>rain_bar</c>, the cloud its land holds away
/// from a front before it rains; <c>rain_strength</c>, how hard it rains on its land, a share of what the cloud alone
/// would let fall; <c>front_wind</c>, the share of a front's wind its
/// provinces take; <c>front_humidity</c>, the share of a front's moisture its land takes; <c>swing</c>, how strongly
/// an enhanced game's years and spells move its warmth and wetness, a share of the defines'; and <c>warmth_swing</c>, the
/// same for its warmth alone. Any of them may add a
/// mid-spring and a mid-autumn figure, <c>spring_humidity = 0.1 autumn_humidity = 0.2</c>, which the year is drawn
/// through half way between its summer and its winter, and a figure for the middle of any month, <c>may_humidity =
/// 0.1</c>, by the months' first three letters, which the year is then drawn through straight from month to month. One
/// given both ways, by one season only, or by spring and autumn or months alone - but for months that give January and
/// July, which stand for winter and summer - is reported and left out; the climate is kept.
/// </summary>
public static class CClimateSeasonReader
{
	public const string FileName = "map/openhoi_climates.txt";

	private const string IndexKey = "index";

	/// <summary>The figures a climate may give, each a season's day, night or both.</summary>
	private static readonly string[] FigureKeys = { "summer", "summer_day", "summer_night", "winter", "winter_day", "winter_night" };

	/// <summary>The figures of a climate's weather, each for the year or by <c>summer_</c> and <c>winter_</c>.</summary>
	private static readonly string[] WeatherKeys = { "humidity", "precipitation", "wind", "sea_wind", "sea_precipitation", "front_wind", "front_humidity", "sea_rain_bar", "swing", "rain_bar", "rain_strength", "sea_clearing", "sea_rain_drying", "warmth_swing" };

	/// <summary>The seasons a weather figure may be given by, beside the year's.</summary>
	private static readonly string[] WeatherSeasons = { "summer_", "winter_", "spring_", "autumn_" };

	/// <summary>The months a weather figure may be given by, January first.</summary>
	internal static readonly string[] Months = { "jan_", "feb_", "mar_", "apr_", "may_", "jun_", "jul_", "aug_", "sep_", "oct_", "nov_", "dec_" };

	internal static bool IsWeatherKey(string key) => Array.Exists(WeatherKeys, name => name.Equals(key, StringComparison.OrdinalIgnoreCase)
		|| Array.Exists(WeatherSeasons, season => (season + name).Equals(key, StringComparison.OrdinalIgnoreCase))
		|| Array.Exists(Months, month => (month + name).Equals(key, StringComparison.OrdinalIgnoreCase)));

	/// <summary>The times of the year beside summer and winter a day's or a night's temperature may be given for.</summary>
	private static readonly string[] TemperatureTimes = { "spring_", "autumn_", "jan_", "feb_", "mar_", "apr_", "may_", "jun_", "jul_", "aug_", "sep_", "oct_", "nov_", "dec_" };

	/// <summary>Whether a key is one of a season's temperatures, or a day's or night's for mid-spring, mid-autumn or a month.</summary>
	internal static bool IsTemperatureKey(string key) => Array.Exists(FigureKeys, name => name.Equals(key, StringComparison.OrdinalIgnoreCase))
		|| IsYearTemperatureKey(key);

	private static bool IsYearTemperatureKey(string key) => Array.Exists(TemperatureTimes, time =>
		(time + "day").Equals(key, StringComparison.OrdinalIgnoreCase) || (time + "night").Equals(key, StringComparison.OrdinalIgnoreCase));

	/// <summary>
	/// A day's or a night's temperature through the year, where the climate or region gives it for mid-spring, mid-autumn
	/// or a month - <c>autumn_day = 27 oct_night = 18</c> - beside its summer's and winter's; none where it gives none.
	/// </summary>
	internal static CClimateFigure? YearTemperature(string half, long summer, long winter, Dictionary<string, CFixedPoint> figures)
	{
		long? spring = figures.TryGetValue("spring_" + half, out CFixedPoint springFigure) ? springFigure.Raw : null;
		long? autumn = figures.TryGetValue("autumn_" + half, out CFixedPoint autumnFigure) ? autumnFigure.Raw : null;
		var months = new long?[12];
		for (int k = 0; k < 12; k++)
		{
			months[k] = figures.TryGetValue(Months[k] + half, out CFixedPoint monthFigure) ? monthFigure.Raw : null;
		}
		bool anyMonth = Array.Exists(months, month => month is not null);
		if (spring is null && autumn is null && !anyMonth)
		{
			return null;
		}
		return new CClimateFigure(summer, winter, spring, autumn, anyMonth ? months : null);
	}

	/// <summary>The climates by palette index, 256 places; empty where the mod gives no file.</summary>
	public static IReadOnlyList<CClimateSeason?> Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		string path = directories.Resolve(FileName);
		if (!File.Exists(path))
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
		return Read(root, warn, path);
	}

	/// <summary>The climates of a file already parsed.</summary>
	public static IReadOnlyList<CClimateSeason?> Read(ClausewitzNode root, Action<string> warn, string file = FileName)
	{
		var climates = new CClimateSeason?[256];
		foreach (ClausewitzNode entry in root.Children)
		{
			if (!entry.IsBlock || string.IsNullOrEmpty(entry.Key))
			{
				warn(CDiagnostics.Located(file, entry.Line, $"'{entry.Key ?? entry.Value}' is not a climate: a climate is a block, name = {{ index = .. summer = .. winter = .. }}"));
				continue;
			}
			int index = -1;
			var figures = new Dictionary<string, CFixedPoint>(StringComparer.OrdinalIgnoreCase);
			bool bad = false;
			foreach (ClausewitzNode figure in entry.Children)
			{
				string key = figure.Key ?? "";
				if (key.Equals(IndexKey, StringComparison.OrdinalIgnoreCase))
				{
					if (!int.TryParse(figure.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out index) || index < 0 || index > 255)
					{
						warn(CDiagnostics.Located(file, figure.Line, $"{entry.Key}: index '{figure.Value}' is not a palette index, 0 to 255"));
						bad = true;
					}
				}
				else if (IsTemperatureKey(key))
				{
					if (!CFixedPoint.TryParse(figure.Value, out CFixedPoint degrees))
					{
						warn(CDiagnostics.Located(file, figure.Line, $"{entry.Key}: {key} '{figure.Value}' is not a number of degrees"));
						bad = true;
					}
					else
					{
						figures[key] = degrees;
					}
				}
				else if (IsWeatherKey(key))
				{
					if (!CFixedPoint.TryParse(figure.Value, out CFixedPoint amount))
					{
						warn(CDiagnostics.Located(file, figure.Line, $"{entry.Key}: {key} '{figure.Value}' is not a number; it is left out"));
					}
					else
					{
						figures[key] = amount;
					}
				}
				else
				{
					warn(CDiagnostics.Located(file, figure.Line, $"{entry.Key}: '{key}' is not read; a climate has {IndexKey}, "
						+ $"{string.Join(", ", FigureKeys)}, a day's and a night's by spring_, autumn_ and the months jan_ to dec_, and, for the year or by summer_ and winter_ with spring_, autumn_ and the months jan_ to dec_, {string.Join(", ", WeatherKeys)}"));
				}
			}
			if (bad)
			{
				continue;
			}
			if (index < 0)
			{
				warn(CDiagnostics.Located(file, entry.Line, $"{entry.Key}: a climate needs an {IndexKey}; it is passed over"));
				continue;
			}
			if (!Season(entry, "summer", CSeasonCurve.SummerNight, figures, file, warn, out CFixedPoint summerDay, out CFixedPoint summerNight)
				| !Season(entry, "winter", CSeasonCurve.WinterNight, figures, file, warn, out CFixedPoint winterDay, out CFixedPoint winterNight))
			{
				continue;
			}
			if (climates[index] is { } first)
			{
				warn(CDiagnostics.Located(file, entry.Line, $"{entry.Key}: index {index} is {first.Name}'s already; the first is kept"));
				continue;
			}
			climates[index] = new CClimateSeason(entry.Key, index, summerDay, summerNight, winterDay, winterNight,
				Weather(entry, "humidity", figures, file, warn), Weather(entry, "precipitation", figures, file, warn),
				Weather(entry, "wind", figures, file, warn), Weather(entry, "sea_wind", figures, file, warn),
				Weather(entry, "sea_precipitation", figures, file, warn), Weather(entry, "front_wind", figures, file, warn),
				Weather(entry, "front_humidity", figures, file, warn), Weather(entry, "sea_rain_bar", figures, file, warn),
				Weather(entry, "swing", figures, file, warn), Weather(entry, "rain_bar", figures, file, warn),
				YearTemperature("day", summerDay.Raw, winterDay.Raw, figures), YearTemperature("night", summerNight.Raw, winterNight.Raw, figures),
				Weather(entry, "rain_strength", figures, file, warn), Weather(entry, "sea_clearing", figures, file, warn),
				Weather(entry, "sea_rain_drying", figures, file, warn), Weather(entry, "warmth_swing", figures, file, warn));
		}
		return climates;
	}

	/// <summary>
	/// One figure of a climate's weather: the year's, or its summer's and its winter's; none where it is not given, and
	/// none, said, where it is given both ways or by one season only.
	/// </summary>
	internal static CClimateFigure? Weather(ClausewitzNode entry, string name, Dictionary<string, CFixedPoint> figures,
		string file, Action<string> warn)
	{
		bool year = figures.TryGetValue(name, out CFixedPoint both);
		bool hasSummer = figures.TryGetValue("summer_" + name, out CFixedPoint summer);
		bool hasWinter = figures.TryGetValue("winter_" + name, out CFixedPoint winter);
		long? spring = figures.TryGetValue("spring_" + name, out CFixedPoint springFigure) ? springFigure.Raw : null;
		long? autumn = figures.TryGetValue("autumn_" + name, out CFixedPoint autumnFigure) ? autumnFigure.Raw : null;
		long?[] months = new long?[12];
		for (int k = 0; k < 12; k++)
		{
			months[k] = figures.TryGetValue(Months[k] + name, out CFixedPoint monthFigure) ? monthFigure.Raw : null;
		}
		bool anyMonth = Array.Exists(months, month => month is not null);
		long?[]? byMonth = anyMonth ? months : null;
		if (!year && !hasSummer && !hasWinter && spring is null && autumn is null && !anyMonth)
		{
			return null;
		}
		if (year && !hasSummer && !hasWinter)
		{
			return new CClimateFigure(both.Raw, both.Raw, spring, autumn, byMonth);
		}
		if (!year && hasSummer && hasWinter)
		{
			return new CClimateFigure(summer.Raw, winter.Raw, spring, autumn, byMonth);
		}
		// Months alone stand for themselves where January's and July's are among them.
		if (!year && !hasSummer && !hasWinter && months[0] is { } january && months[6] is { } july)
		{
			return new CClimateFigure(july, january, spring, autumn, byMonth);
		}
		if (!year && !hasSummer && !hasWinter)
		{
			warn(CDiagnostics.Located(file, entry.Line, $"{entry.Key}: spring_{name}, autumn_{name} and a month's {name} go with {name} = .., summer_{name} and winter_{name}, or jan_{name} and jul_{name}; they are left out"));
			return null;
		}
		warn(CDiagnostics.Located(file, entry.Line, $"{entry.Key}: a climate gives {name} = .. or both summer_{name} and winter_{name}; it is left out"));
		return null;
	}

	/// <summary>
	/// A season's day and night: its own two figures, or the one mean with half the original's night fall either side of
	/// it; false, said, where it is given both ways, only in part or not at all.
	/// </summary>
	internal static bool Season(ClausewitzNode entry, string season, long nightFall, Dictionary<string, CFixedPoint> figures,
		string file, Action<string> warn, out CFixedPoint day, out CFixedPoint night)
	{
		bool mean = figures.TryGetValue(season, out CFixedPoint both);
		bool hasDay = figures.TryGetValue(season + "_day", out day);
		bool hasNight = figures.TryGetValue(season + "_night", out night);
		if (mean && !hasDay && !hasNight)
		{
			day = new CFixedPoint(both.Raw + nightFall / 2);
			night = new CFixedPoint(both.Raw - nightFall / 2);
			return true;
		}
		if (!mean && hasDay && hasNight)
		{
			return true;
		}
		warn(CDiagnostics.Located(file, entry.Line, $"{entry.Key}: a climate gives {season} = .. or both {season}_day and {season}_night; it is passed over"));
		return false;
	}
}
