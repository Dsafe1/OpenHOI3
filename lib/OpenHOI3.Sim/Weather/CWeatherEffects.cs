using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Weather;

/// <summary>
/// What the weather over a province does to what happens in it. See
/// <c>docs/mechanics/movement.md</c>, section 5.
/// </summary>
public static class CWeatherEffects
{
	public const string WeatherSection = "weather";
	public const string MuddynessMovementModifier = "MUDDYNESSMOVEMENTMODIFIER";
	public const string ColdMovementModifier = "COLDMOVEMENTMODIFIER";
	public const string LandLowTemperatureThreshold = "LANDLOWTEMPERATURETHRESHOLD";

	public const string LandRainImpactModifier = "LANDRAINIMPACTMODIFIER";
	public const string LandRainImpactCap = "LANDRAINIMPACTCAP";
	public const string LandLowTemperatureImpact = "LANDLOWTEMPERATUREIMPACT";
	public const string LandHighTemperatureThreshold = "LANDHIGHTEMPERATURETHRESHOLD";
	public const string LandHighTemperatureImpact = "LANDHIGHTEMPERATUREIMPACT";

	/// <summary>The country modifier that takes the edge off the cold.</summary>
	public const string WinterEffects = "winter_effects";

	/// <summary>The country modifier that takes the edge off the heat of humid ground.</summary>
	public const string JungleEffects = "jungle_effects";

	/// <summary>
	/// An enhanced game's: how frozen ground must be, 0 to 1, before mud stops slowing and taxing what crosses it, in place
	/// of the original's any frost at all - under which a night's frost ends an autumn's mud
	/// (<c>docs/mechanics/weather.md</c>, section 1a). No define keeps the original's.
	/// </summary>
	public const string FrozenGroundAt = "OPENHOI_FROZEN_GROUND_AT";

	/// <summary>
	/// Whether the ground is frozen enough that its mud counts for nothing: any frost in the original, and in an enhanced
	/// game with <see cref="FrozenGroundAt"/> frost of at least that.
	/// </summary>
	public static bool MudFrozen(CGameState state, CWeather weather) =>
		state.Rules.Enhanced && state.Weather.FrozenGroundAt(state.Defines) is { } least
			? weather.Frozen.Raw > 0 && weather.Frozen >= least
			: weather.Frozen != CFixedPoint.Zero;

	/// <summary>
	/// An enhanced game's: the infrastructure, 0 to under 1, above which roads stop keeping mud off a province and take
	/// its toll on a march and on supply off instead - none at the define, all of it at ten levels - in place of the
	/// original's roads that make and dry mud by every level (<c>docs/mechanics/weather.md</c>, section 1a). No define
	/// keeps the original's.
	/// </summary>
	public const string MudRoadsFrom = "OPENHOI_MUD_ROADS_FROM";

	/// <summary>
	/// The share of mud's toll on a march and on supply, in thousandths, that a province's roads take off in an enhanced
	/// game with <see cref="MudRoadsFrom"/>: how far its infrastructure - what is left of it under damage - stands above
	/// the define, of the way from there to ten levels. Nothing in a game without the define.
	/// </summary>
	public static long MudRoadRelief(CGameState state, CProvince province)
	{
		if (!state.Rules.Enhanced || state.Weather.MudRoadsFrom(state.Defines) is not { } from)
		{
			return 0;
		}
		long above = Supply.CSupplyFigures.EffectiveInfrastructure(province) - from;
		return above <= 0 ? 0 : System.Math.Min(above * Scale / (Scale - from), Scale);
	}

	/// <summary>What mud takes off, in thousandths of <paramref name="toll"/>: all of it less the roads' relief.</summary>
	public static long AfterRoads(CGameState state, CProvince province, long toll)
	{
		long relief = MudRoadRelief(state, province);
		return relief == 0 ? toll : toll * (Scale - relief) / Scale;
	}

	/// <summary>The most the weather may take off a unit's speed, in thousandths.</summary>
	public const long MovementFloor = -989;

	private const long Scale = CFixedPoint.Scale;

	/// <summary>
	/// What the weather adds to a land unit's speed in the province, in thousandths and
	/// never above nothing:
	///
	///     mud, where the ground is not frozen at all (in an enhanced game, not frozen
	///     enough - <see cref="MudFrozen"/>): muddyness times the define, less what the
	///     province's roads take off in an enhanced game (<see cref="MudRoadRelief"/>);
	///     cold, below the threshold: the define, less the share the country's
	///     winter_effects takes off it;
	///     and no lower than the floor.
	/// </summary>
	public static long Movement(CGameState state, CProvince province, CWeather weather, CCountry country)
	{
		long effect = 0;
		if (!MudFrozen(state, weather))
		{
			effect = AfterRoads(state, province,
				weather.Muddyness.Raw * state.Defines[WeatherSection, MuddynessMovementModifier].Raw / Scale);
		}
		if (weather.Temperature < state.Defines[WeatherSection, LandLowTemperatureThreshold])
		{
			effect += state.Defines[WeatherSection, ColdMovementModifier].Raw
				* (Scale - country.Modifier[WinterEffects].Raw) / Scale;
		}
		return effect < MovementFloor ? MovementFloor : effect;
	}

	/// <summary>
	/// What the weather takes off a land unit's attack and defence, in thousandths:
	///
	///     rain: precipitation, by the wind and five more, by the define - and no more
	///     than its cap;
	///     cold, below the threshold: a twentieth of the threshold and the temperature
	///     added and turned about, by the define, less the share the country's
	///     winter_effects takes off it;
	///     heat, above the other threshold: the define - less the country's
	///     jungle_effects where the ground has any humidity.
	///
	/// The cold is the original's own arithmetic, and jumps at the threshold - and with a threshold
	/// above nought is a bonus from the threshold turned about up to the threshold. An enhanced
	/// game's fix <c>land_cold_from_threshold</c> counts the cold from the threshold instead, a
	/// twentieth of how far below it the temperature is; its fix <c>land_heat_by_degrees</c> counts
	/// the heat so too, a twentieth of how far above its threshold, by the define.
	/// </summary>
	public static long LandCombat(CGameState state, CWeather weather, CTerrain? terrain, CCountry country)
	{
		CDefines defines = state.Defines;
		long rain = weather.Precipitation.Raw * (weather.WindSpeed.Raw + 5 * Scale) / Scale
			* defines[WeatherSection, LandRainImpactModifier].Raw / Scale;
		long effect = System.Math.Min(rain, defines[WeatherSection, LandRainImpactCap].Raw);

		long temperature = weather.Temperature.Raw;
		long low = defines[WeatherSection, LandLowTemperatureThreshold].Raw;
		if (temperature < low)
		{
			long below = state.Rules.Chooses(Rules.EChoice.LandColdFromThreshold) ? low - temperature : -(low + temperature);
			effect += below / 20
				* defines[WeatherSection, LandLowTemperatureImpact].Raw / Scale
				* (Scale - country.Modifier[WinterEffects].Raw) / Scale;
		}
		long high = defines[WeatherSection, LandHighTemperatureThreshold].Raw;
		if (temperature > high)
		{
			long heat = defines[WeatherSection, LandHighTemperatureImpact].Raw;
			if (state.Rules.Chooses(Rules.EChoice.LandHeatByDegrees))
			{
				heat = (temperature - high) / 20 * heat / Scale;
			}
			if (terrain is not null && terrain.Humidity > CFixedPoint.Zero)
			{
				heat = heat * (Scale - country.Modifier[JungleEffects].Raw) / Scale;
			}
			effect += heat;
		}
		return effect;
	}
}
