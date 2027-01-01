using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Weather;

/// <summary>
/// Where a province's day stands in its year, taken once for all the climate's figures that are drawn by it: how cold
/// the day is, whether its half of the year warms, and its place in the north's calendar (<see cref="CSeasonCurve"/>).
/// </summary>
/// <param name="Cold">0 on the warmest day to 1000 on the coldest.</param>
/// <param name="Warming">Whether the year is warming; none in a south without seasons.</param>
/// <param name="Day">The day of its year, counted from nought; none in a south without seasons.</param>
public readonly record struct CSeasonDay(long Cold, bool? Warming, int? Day)
{
	public static CSeasonDay Of(CGameState state, CProvince province) => Of(state, province, state.Date.DayNumber % CDate.DaysPerYear);

	/// <summary>The same for any day of the calendar's year, counted from nought, and not the game's: for the map editor.</summary>
	public static CSeasonDay Of(CGameState state, CProvince province, int day) =>
		new(CSeasonCurve.Cold(state, province, day), CSeasonCurve.Warming(state, province, day), CSeasonCurve.DayOfItsYear(state, province, day));
}
