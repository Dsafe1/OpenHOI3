using System;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Weather;

/// <summary>
/// An enhanced game's years that differ (<c>docs/mechanics/weather.md</c>, section 1a): a figure between -1 and 1 for
/// each province and hour, drawn for each 1 January on a lattice of cells over the map and blended between the cells
/// about a province and between the year's draw and the next, so that a hard or a mild year covers a region and comes
/// and goes over months. It is worked out from the game's seed, the date and the map alone, so it needs nothing in the
/// save and draws nothing from the game's generator: a loaded game, a replay and a machine following another's have the
/// same. Each stream - warmth, wetness, and the spells' warmth and wetness - is drawn apart. A spell's streams are drawn
/// for each period of so many days from the start of the calendar in place of each year, so that a hard month may come
/// in a mild year.
/// </summary>
public static class CYearAnomaly
{
	/// <summary>Streams of figures, each drawn apart.</summary>
	public const int Warmth = 1, Wetness = 2, SpellWarmth = 3, SpellWetness = 4;

	private const long One = CFixedPoint.Scale;

	/// <summary>
	/// The figure, in thousandths from -1000 to 1000, at a province this hour; nought where <paramref name="cell"/> is
	/// not above nought. Drawn for each year, or for each period of <paramref name="days"/> days where that is given.
	/// </summary>
	public static long Of(CGameState state, CProvince province, int stream, long cell, int days = 0)
	{
		if (cell <= 0)
		{
			return 0;
		}
		int width = Math.Max(state.MapWidth, 1);
		int columns = (int)Math.Max(width / cell, 1);
		int rows = (int)Math.Max(Math.Max(state.MapHeight, 1) / cell, 1);
		// Where the province stands among the cells' corners, in thousandths of a cell; across the map's edge it wraps.
		long x = (long)province.CentreX * columns * One / width;
		long y = Math.Clamp((long)province.CentreY * rows * One / Math.Max(state.MapHeight, 1), 0, rows * One);
		int x0 = (int)(x / One), y0 = (int)(y / One);
		long fx = x - x0 * One, fy = y - y0 * One;
		int dayNumber = state.Date.DayNumber;
		int period = days > 0 ? days : CDate.DaysPerYear;
		int year = Math.DivRem(dayNumber, period, out int dayOfYear);
		long ft = dayOfYear * One / period;

		long At(int t)
		{
			long Corner(int cx, int cy) => Draw(state.Seed, stream, ((cx % columns) + columns) % columns, cy, t);
			long topLeft = Corner(x0, y0), bottomLeft = Corner(x0, y0 + 1);
			long top = topLeft + (Corner(x0 + 1, y0) - topLeft) * fx / One;
			long bottom = bottomLeft + (Corner(x0 + 1, y0 + 1) - bottomLeft) * fx / One;
			return top + (bottom - top) * fy / One;
		}

		long now = At(year);
		return now + (At(year + 1) - now) * ft / One;
	}

	/// <summary>
	/// One cell's figure for one year: the mean of three even draws from -1000 to 1000, so that the middle is likelier
	/// than the ends, out of a hash of the seed, the stream, the cell and the year.
	/// </summary>
	public static long Draw(uint seed, int stream, int column, int row, int year)
	{
		long sum = 0;
		for (int i = 0; i < 3; i++)
		{
			sum += (long)(Hash(seed, stream, column, row, year, i) % 2001) - 1000;
		}
		return sum / 3;
	}

	/// <summary>One even draw for a cell and a year, from nought up to 2^31, out of the same hash.</summary>
	internal static long Even(uint seed, int stream, int column, int row, int year, int draw) =>
		(long)(Hash(seed, stream, column, row, year, draw) >> 33);

	private static ulong Hash(uint seed, int stream, int column, int row, int year, int draw) =>
		Mix(((ulong)seed << 32) ^ ((ulong)(uint)stream << 24) ^ ((ulong)(uint)column << 12)
			^ (ulong)(uint)row ^ ((ulong)(uint)year << 40) ^ ((ulong)(uint)draw << 56));

	// SplitMix64's finaliser.
	private static ulong Mix(ulong z)
	{
		z += 0x9E3779B97F4A7C15UL;
		z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
		z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
		return z ^ (z >> 31);
	}
}
