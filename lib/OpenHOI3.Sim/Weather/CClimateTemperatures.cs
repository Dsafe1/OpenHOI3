namespace OpenHOI3.Sim.Weather;

/// <summary>
/// The day's and the night's temperature, in thousandths of a degree, at the warmest and at the coldest time of the
/// year that a province of an enhanced game's climates is pulled toward: its own climate's, or a blend of the climates
/// about it (<see cref="CClimateBlend"/>). Where its climate, or one blended into it, gives its temperatures for
/// mid-spring, mid-autumn or a month as well, <paramref name="Day"/> and <paramref name="Night"/> carry the whole year;
/// otherwise none, and the year is the curve between summer and winter.
/// </summary>
public sealed record CClimateTemperatures(long SummerDay, long SummerNight, long WinterDay, long WinterNight,
	CClimateFigure? Day = null, CClimateFigure? Night = null);
