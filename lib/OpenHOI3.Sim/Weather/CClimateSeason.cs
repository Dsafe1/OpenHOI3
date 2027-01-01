namespace OpenHOI3.Sim.Weather;

/// <summary>
/// One climate of an enhanced game's <c>map/openhoi_climates.txt</c>: the palette index of <c>climate.bmp</c> it is
/// painted with, and the temperature of its day and of its night at the warmest and at the coldest time of the year,
/// which a province painted with it is pulled toward along the year's curve in place of the original's base and season
/// (<c>docs/mechanics/weather.md</c>, section 1a).
/// </summary>
/// <param name="Name">The climate's key in the file, for a report and a tooltip.</param>
/// <param name="Index">The palette index of <c>climate.bmp</c> it stands for, 0 to 255.</param>
/// <param name="SummerDay">The day's mean at the warmest of the year, mid-July in the north.</param>
/// <param name="SummerNight">The night's mean then.</param>
/// <param name="WinterDay">The day's mean at the coldest of the year, mid-January in the north.</param>
/// <param name="WinterNight">The night's mean then.</param>
/// <param name="Humidity">
/// How fast the climate's land gathers humidity of its own, in the place of its terrain's <c>humidity</c>; none to keep
/// the terrain's.
/// </param>
/// <param name="Precipitation">
/// How readily its air gathers cloud, in the place of its terrain's <c>precipitation</c>; none to keep the terrain's.
/// </param>
/// <param name="Wind">The wind it settles back to away from a front, in the place of the original's calm; none for calm.</param>
/// <param name="SeaWind">The same for its sea zones, where it differs from its land's; none for <paramref name="Wind"/>.</param>
/// <param name="SeaPrecipitation">
/// How readily the air of its sea zones gathers cloud, in the place of their terrain's <c>precipitation</c>; none to keep
/// the terrain's.
/// </param>
/// <param name="FrontWind">
/// The share of the wind a front hands on that its provinces take, land and sea; none for all of it.
/// </param>
/// <param name="FrontHumidity">
/// The share of the moisture a front hands on that its land takes, in the place of the defines' shares; none for theirs.
/// </param>
/// <param name="SeaRainBar">
/// The cloud its sea zones hold before it rains, in the place of the define <c>OPENHOI_SEA_RAIN_BAR</c>; none for that.
/// </param>
/// <param name="RainBar">
/// The cloud its land holds away from a front before it rains, in the place of the define <c>OPENHOI_LAND_RAIN_BAR</c>;
/// none for that.
/// </param>
/// <param name="RainStrength">
/// How hard it rains on its land where it rains, as a share of what the cloud alone would let fall; none for all of it.
/// </param>
/// <param name="SeaClearing">
/// How fast the sky over its sea zones clears where the air is too dry to cloud it, as a share of the original's rate; none for that.
/// </param>
/// <param name="SeaRainDrying">
/// How much of the air's moisture rain over its sea zones takes, as a share of the original's; none for that.
/// </param>
/// <param name="Swing">
/// How strongly an enhanced game's years and spells move its provinces' warmth and wetness, as a share of the defines'
/// figures; none for all of them.
/// </param>
/// <param name="WarmthSwing">
/// How strongly they move its provinces' warmth alone, as a share of the defines' figures; none for <paramref name="Swing"/>'s.
/// </param>
/// <param name="Day">
/// The day's temperature through the year where the climate gives it for mid-spring, mid-autumn or a month as well,
/// its summer and winter <paramref name="SummerDay"/> and <paramref name="WinterDay"/>; none for the curve between those two.
/// </param>
/// <param name="Night">The same of the night's, its summer and winter <paramref name="SummerNight"/> and <paramref name="WinterNight"/>.</param>
public sealed record CClimateSeason(string Name, int Index, CFixedPoint SummerDay, CFixedPoint SummerNight,
	CFixedPoint WinterDay, CFixedPoint WinterNight, CClimateFigure? Humidity = null, CClimateFigure? Precipitation = null,
	CClimateFigure? Wind = null, CClimateFigure? SeaWind = null, CClimateFigure? SeaPrecipitation = null,
	CClimateFigure? FrontWind = null, CClimateFigure? FrontHumidity = null,
	CClimateFigure? SeaRainBar = null, CClimateFigure? Swing = null, CClimateFigure? RainBar = null,
	CClimateFigure? Day = null, CClimateFigure? Night = null, CClimateFigure? RainStrength = null,
	CClimateFigure? SeaClearing = null, CClimateFigure? SeaRainDrying = null,
	CClimateFigure? WarmthSwing = null)
{
	/// <summary>The day's temperature through the year: <see cref="Day"/>, or the curve between its summer's and winter's.</summary>
	public CClimateFigure DayFigure => Day ?? new CClimateFigure(SummerDay.Raw, WinterDay.Raw);

	/// <summary>The night's temperature through the year: <see cref="Night"/>, or the curve between its summer's and winter's.</summary>
	public CClimateFigure NightFigure => Night ?? new CClimateFigure(SummerNight.Raw, WinterNight.Raw);

	/// <summary>The wind a province of this climate settles back to away from a front, or none for the original's calm.</summary>
	public CClimateFigure? WindOver(bool sea) => sea ? SeaWind ?? Wind : Wind;
}
