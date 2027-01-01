using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Weather;

/// <summary>
/// The year as a curve, for an enhanced game: how far a day is from the warmest of the year toward the coldest, in
/// thousandths - nought on 15 July, a thousand on 15 January in the north - eased at both ends as a smoothstep, so that a
/// season's temperature turns gently and changes fastest in April and October. What the choice <c>smooth_seasons</c>
/// and the climates of <c>map/openhoi_climates.txt</c> draw a province's temperature along in place of the original's
/// five steps (<c>docs/mechanics/weather.md</c>, section 1a). Whole numbers throughout, so that every machine draws the
/// same curve.
/// </summary>
public static class CSeasonCurve
{
	/// <summary>15 January, the coldest day of the year in the north: the day of the year counted from nought.</summary>
	public const int Coldest = 14;

	/// <summary>15 July, the warmest.</summary>
	public const int Warmest = 195;

	/// <summary>The night's fall at the warmest of the year and at the coldest, as the original's summer and winter have it.</summary>
	public const long SummerNight = 2000;

	public const long WinterNight = 5000;

	/// <summary>
	/// How cold the day is in the year, 0 at the warmest to 1000 at the coldest, for a day of the year counted from nought.
	/// </summary>
	public static long Cold(int dayOfYear)
	{
		int day = ((dayOfYear % CDate.DaysPerYear) + CDate.DaysPerYear) % CDate.DaysPerYear;
		int warming = Warmest - Coldest;                       // 181 days from the coldest to the warmest
		int cooling = CDate.DaysPerYear - warming;             // 184 back
		int sinceColdest = ((day - Coldest) % CDate.DaysPerYear + CDate.DaysPerYear) % CDate.DaysPerYear;
		if (sinceColdest <= warming)
		{
			return CFixedPoint.Scale - Smooth(sinceColdest * CFixedPoint.Scale / warming);
		}
		return Smooth((sinceColdest - warming) * CFixedPoint.Scale / cooling);
	}

	/// <summary>3t² - 2t³, with t and the result in thousandths.</summary>
	public static long Smooth(long t) => t * t * (3 * CFixedPoint.Scale - 2 * t) / (CFixedPoint.Scale * CFixedPoint.Scale);

	/// <summary>
	/// How cold the province's day is in its year: the north's curve; in the south the north's turned over - coldest on
	/// 15 July, warmest on 15 January - where the choice <c>southern_seasons</c> gives the south seasons, and otherwise the
	/// middle of the year all year round, as the original keeps the south in one season. Under the choice, a mod's
	/// <c>OPENHOI_EQUATOR</c> moves the line between the two from the map's middle row to the row it names.
	/// </summary>
	public static long Cold(CGameState state, CProvince province) => Cold(state, province, state.Date.DayNumber % CDate.DaysPerYear);

	/// <inheritdoc cref="Cold(CGameState, CProvince)"/>
	/// <param name="day">The day of the calendar's year, counted from nought, in the place of the game's.</param>
	public static long Cold(CGameState state, CProvince province, int day)
	{
		bool southernSeasons = state.Rules.Chooses(Rules.EChoice.SouthernSeasons);
		if (southernSeasons ? IsNorthOfEquator(state, province) : province.IsNorthern)
		{
			return Cold(day);
		}
		return southernSeasons ? CFixedPoint.Scale - Cold(day) : CFixedPoint.Scale / 2;
	}

	/// <summary>
	/// Whether the province's day is in the half of its year that warms - from its coldest day to its warmest - or the
	/// half that cools; none in the south without <c>southern_seasons</c>, whose day stays in the middle of the year.
	/// </summary>
	public static bool? Warming(CGameState state, CProvince province) => Warming(state, province, state.Date.DayNumber % CDate.DaysPerYear);

	/// <inheritdoc cref="Warming(CGameState, CProvince)"/>
	/// <param name="day">The day of the calendar's year, counted from nought, in the place of the game's.</param>
	public static bool? Warming(CGameState state, CProvince province, int day)
	{
		bool southernSeasons = state.Rules.Chooses(Rules.EChoice.SouthernSeasons);
		bool north = southernSeasons ? IsNorthOfEquator(state, province) : province.IsNorthern;
		if (!north && !southernSeasons)
		{
			return null;
		}
		return IsWarming(day) == north;
	}

	/// <summary>
	/// The province's day in its year, counted from nought in the north's calendar: the day itself in the north; in the
	/// south under <c>southern_seasons</c> the day half a year on - from its coldest to the north's - so that its 15 July
	/// is the north's 15 January; none in the south without the choice, whose year stays in its middle.
	/// </summary>
	public static int? DayOfItsYear(CGameState state, CProvince province) => DayOfItsYear(state, province, state.Date.DayNumber % CDate.DaysPerYear);

	/// <inheritdoc cref="DayOfItsYear(CGameState, CProvince)"/>
	/// <param name="day">The day of the calendar's year, counted from nought, in the place of the game's.</param>
	public static int? DayOfItsYear(CGameState state, CProvince province, int day)
	{
		bool southernSeasons = state.Rules.Chooses(Rules.EChoice.SouthernSeasons);
		if (southernSeasons ? IsNorthOfEquator(state, province) : province.IsNorthern)
		{
			return day;
		}
		return southernSeasons ? (day + Warmest - Coldest) % CDate.DaysPerYear : null;
	}

	/// <summary>Whether a day of the year, counted from nought, is in the north's warming half: from 15 January to 15 July.</summary>
	public static bool IsWarming(int dayOfYear)
	{
		int day = ((dayOfYear % CDate.DaysPerYear) + CDate.DaysPerYear) % CDate.DaysPerYear;
		int sinceColdest = ((day - Coldest) % CDate.DaysPerYear + CDate.DaysPerYear) % CDate.DaysPerYear;
		return sinceColdest < Warmest - Coldest;
	}

	/// <summary>
	/// Under <c>southern_seasons</c>, whether the province's year is the north's: its unit point at or above the row of the
	/// map a mod's <c>OPENHOI_EQUATOR</c> names, in pixels from the bottom as the positions are, or above the middle row
	/// without one (<c>docs/mechanics/weather.md</c>, section 1).
	/// </summary>
	public static bool IsNorthOfEquator(CGameState state, CProvince province)
	{
		if (!state.Defines.Has(CProvinceWeather.Section, Equator))
		{
			return province.IsNorthern;
		}
		return province.PositionY * CFixedPoint.Scale >= state.Defines[CProvinceWeather.Section, Equator].Raw;
	}

	/// <summary>The define naming the map's row of the equator.</summary>
	public const string Equator = "OPENHOI_EQUATOR";

	/// <summary>What the night takes off, from the summer's two degrees to the winter's five along the curve.</summary>
	public static long NightFall(long cold) => SummerNight + (WinterNight - SummerNight) * cold / CFixedPoint.Scale;

	/// <summary>Between a summer's figure and a winter's, along the curve.</summary>
	public static long Between(long summer, long winter, long cold) => summer + (winter - summer) * cold / CFixedPoint.Scale;
}
