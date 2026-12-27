using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Weather;

/// <summary>
/// An enhanced game's blend of its climates' temperatures across their borders: each province of the mod's climates is
/// given the average of the four temperatures of every such province within <c>OPENHOI_CLIMATE_BLEND</c> pixels of
/// its centre, its own among them, each weighed by the square of that reach less the square of its distance - so that
/// two climates meet in a slope rather than a step. Made once at load from the map and the climates, never kept in a
/// save (<c>docs/mechanics/weather.md</c>, section 1a).
/// </summary>
public static class CClimateBlend
{
	/// <summary>The reach, in pixels of the map; nought, or no define, keeps each province to its own climate's.</summary>
	public const string Define = "OPENHOI_CLIMATE_BLEND";

	private const int Cell = 64;

	public static void Apply(CGameState state)
	{
		if (!state.Rules.Enhanced || state.ClimateSeasons.Count == 0)
		{
			return;
		}
		long reach = state.Defines[CProvinceWeather.Section, Define].Raw / CFixedPoint.Scale;
		var painted = new List<(CProvince Province, CClimateSeason Climate, long[] Months)>();
		// Each climate's day and night in the middle of every month, the days first: one climate paints many provinces.
		var monthsOf = new Dictionary<CClimateSeason, long[]>(ReferenceEqualityComparer.Instance);
		state.Weather.Climates.Forget();
		foreach (CProvince province in state.Provinces)
		{
			province.ClimateTemperatures = null;
			if (province.Id > 0 && CProvinceWeather.ClimateOf(state, province) is { } climate)
			{
				if (!monthsOf.TryGetValue(climate, out long[]? months))
				{
					monthsOf[climate] = months = new long[24];
					CClimateFigure dayFigure = climate.DayFigure, nightFigure = climate.NightFigure;
					for (int k = 0; k < 12; k++)
					{
						months[k] = MiddleOf(dayFigure, k);
						months[12 + k] = MiddleOf(nightFigure, k);
					}
				}
				painted.Add((province, climate, months));
			}
		}
		if (reach <= 0 || painted.Count == 0)
		{
			return;
		}

		// The provinces by cells of the map, so that each looks only at those near it.
		int width = Math.Max(state.MapWidth, 1);
		int span = (int)Math.Min(reach, width / 2);
		int columns = (width + Cell - 1) / Cell;
		var cells = new Dictionary<(int, int), List<int>>();
		for (int i = 0; i < painted.Count; i++)
		{
			CProvince p = painted[i].Province;
			(int, int) key = (Mod(p.CentreX, width) / Cell, p.CentreY / Cell);
			if (!cells.TryGetValue(key, out List<int>? list))
			{
				cells[key] = list = new List<int>();
			}
			list.Add(i);
		}
		int reachCells = (span + Cell - 1) / Cell;
		long reachSquared = (long)span * span;
		foreach ((CProvince province, _, _) in painted)
		{
			long weights = 0, summerDay = 0, summerNight = 0, winterDay = 0, winterNight = 0;
			var dayMonths = new long[12];
			var nightMonths = new long[12];
			bool byMonth = false;
			int cx = Mod(province.CentreX, width) / Cell, cy = province.CentreY / Cell;
			// Across the map's edge the map goes on from the other side; where the reach spans every column, each is
			// looked at once.
			bool everyColumn = 2 * reachCells + 1 >= columns;
			for (int dy = -reachCells; dy <= reachCells; dy++)
			{
				for (int dx = everyColumn ? 0 : -reachCells; dx <= (everyColumn ? columns - 1 : reachCells); dx++)
				{
					if (!cells.TryGetValue((everyColumn ? dx : Mod(cx + dx, columns), cy + dy), out List<int>? list))
					{
						continue;
					}
					foreach (int j in list)
					{
						(CProvince other, CClimateSeason climate, long[] months) = painted[j];
						long x = Math.Abs(Mod(other.CentreX, width) - Mod(province.CentreX, width));
						x = Math.Min(x, width - x);
						long y = other.CentreY - province.CentreY;
						long weight = reachSquared - (x * x + y * y);
						if (weight <= 0)
						{
							continue;
						}
						weights += weight;
						summerDay += weight * climate.SummerDay.Raw;
						summerNight += weight * climate.SummerNight.Raw;
						winterDay += weight * climate.WinterDay.Raw;
						winterNight += weight * climate.WinterNight.Raw;
						byMonth |= climate.Day is not null || climate.Night is not null;
						for (int k = 0; k < 12; k++)
						{
							dayMonths[k] += weight * months[k];
							nightMonths[k] += weight * months[12 + k];
						}
					}
				}
			}
			long blendSummerDay = Divide(summerDay, weights), blendSummerNight = Divide(summerNight, weights);
			long blendWinterDay = Divide(winterDay, weights), blendWinterNight = Divide(winterNight, weights);
			CClimateFigure? day = null, night = null;
			// Where a climate in reach gives more of its year than summer and winter, the blend is of the middle of
			// every month, the year drawn straight between them.
			if (byMonth)
			{
				var dayFigures = new long?[12];
				var nightFigures = new long?[12];
				for (int k = 0; k < 12; k++)
				{
					dayFigures[k] = Divide(dayMonths[k], weights);
					nightFigures[k] = Divide(nightMonths[k], weights);
				}
				day = new CClimateFigure(blendSummerDay, blendWinterDay, Months: dayFigures);
				night = new CClimateFigure(blendSummerNight, blendWinterNight, Months: nightFigures);
			}
			province.ClimateTemperatures = new CClimateTemperatures(blendSummerDay, blendSummerNight, blendWinterDay, blendWinterNight, day, night);
		}
	}

	/// <summary>The temperatures a province of the mod's climates is pulled toward: its blend, or its own climate's.</summary>
	public static CClimateTemperatures Of(CProvince province, CClimateSeason climate) =>
		province.ClimateTemperatures ?? new CClimateTemperatures(climate.SummerDay.Raw, climate.SummerNight.Raw,
			climate.WinterDay.Raw, climate.WinterNight.Raw, climate.Day, climate.Night);

	/// <summary>A climate's temperature in the middle of a month, January nought, in the north's calendar.</summary>
	private static long MiddleOf(CClimateFigure figure, int month)
	{
		int day = CClimateFigure.MiddleOfMonth[month];
		return figure.At(CSeasonCurve.Cold(day), CSeasonCurve.IsWarming(day), day);
	}

	private static int Mod(int value, int by) => ((value % by) + by) % by;

	/// <summary>Rounded half away from nought, so that a blend of equal figures is that figure.</summary>
	private static long Divide(long sum, long weights) =>
		sum >= 0 ? (sum + weights / 2) / weights : -((-sum + weights / 2) / weights);
}
