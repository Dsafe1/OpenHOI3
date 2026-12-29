using System;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Weather;

/// <summary>
/// An enhanced game's winters and summers of the century (<c>docs/mechanics/weather.md</c>, section 1a): each winter and
/// each summer is rolled for apart, for each of a lattice of large cells over the map, and one that comes up is colder
/// or hotter than the climate by its define all through the season. The other years are the least bit milder, by the
/// share that keeps the long-run mean where the climate has it. The lattice is laid anew for each season, so that no
/// place stands always on a border. Like the years (<see cref="CYearAnomaly"/>) it is worked out from the game's seed,
/// the date and the map alone: nothing in the save, and nothing drawn from the game's generator.
/// </summary>
public static class CExtremeSeasons
{
	/// <summary>The streams the seasons are drawn by, beside <see cref="CYearAnomaly"/>'s.</summary>
	private const int Winter = 5, Summer = 6;

	/// <summary>How cold a day of the year stands where the season begins, and how much further on it has set in whole.</summary>
	private const long Begins = 650, SetsIn = 200;

	/// <summary>The width of the border between two cells, a share of a cell.</summary>
	private const long Border = 200;

	private const long One = CFixedPoint.Scale;

	/// <summary>The warmth, in thousandths of a degree, a province's season adds to its day; nought without the defines.</summary>
	public static long Warmth(CGameState state, CProvince province, CSeasonDay season, in CWeatherDefines defines)
	{
		if (defines.ExtremeSeasonChance <= 0 || defines.ExtremeSeasonCell < One || season.Day is not { } day)
		{
			return 0;
		}
		bool winter = season.Cold > One / 2;
		long degrees = winter ? -defines.HardWinter : defines.HotSummer;
		long far = (winter ? season.Cold : One - season.Cold) - Begins;
		if (degrees == 0 || far <= 0)
		{
			return 0;
		}
		// The year of the province's own calendar; a winter belongs to the year it ends in.
		int year = (state.Date.DayNumber - day + CDate.DaysPerYear) / CDate.DaysPerYear + (winter && day > CSeasonCurve.Warmest ? 1 : 0);
		long chance = Math.Min(defines.ExtremeSeasonChance, One);
		long struck = Struck(state, province, winter ? Winter : Summer, year, defines.ExtremeSeasonCell / One, chance);
		return degrees * (struck - chance) / One * Math.Min(far * One / SetsIn, One) / One;
	}

	/// <summary>Whether the season strikes the province, a whole or nothing, and between the two on a border.</summary>
	private static long Struck(CGameState state, CProvince province, int stream, int year, long cell, long chance)
	{
		int width = Math.Max(state.MapWidth, 1);
		int columns = (int)Math.Max(width / cell, 1);
		long shiftX = CYearAnomaly.Even(state.Seed, stream, 0, 0, year, 1) % width;
		long shiftY = CYearAnomaly.Even(state.Seed, stream, 0, 0, year, 2) % cell;
		// Where the province stands among the cells, in thousandths of a cell; across the map's edge it wraps.
		long x = (province.CentreX + shiftX) % width * columns * One / width;
		long y = Math.Max(province.CentreY + shiftY, 0) * One / cell;
		int column = (int)(x / One), row = (int)(y / One);
		long across = Over(x % One), down = Over(y % One);

		long At(int cx, int cy) => CYearAnomaly.Even(state.Seed, stream, cx % columns, cy, year, 0) % One < chance ? One : 0;
		long top = At(column, row) + (At(column + 1, row) - At(column, row)) * across / One;
		long bottom = At(column, row + 1) + (At(column + 1, row + 1) - At(column, row + 1)) * across / One;
		return top + (bottom - top) * down / One;
	}

	/// <summary>How far over the border into the next cell: nought up to it, a whole past it.</summary>
	private static long Over(long along) => Math.Clamp((along - (One - Border)) * One / Border, 0, One);
}
