using System;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Weather;

/// <summary>
/// The weather the game holds beside its provinces': the map's pressure zones, the live fronts in the order they tick,
/// and for each low pressure zone a cooldown and the heading its last front set off on. The original's
/// <c>CWeatherManager</c>; see <c>docs/mechanics/weather.md</c>, section 3.
/// </summary>
public sealed class CWeatherManager
{
	/// <summary><c>low_pressure_zones</c>, in the file's order: where fronts are born, and the climates they are born in.</summary>
	public IReadOnlyList<(int Province, int Mask)> LowPressureZones { get; set; } = Array.Empty<(int, int)>();

	/// <summary><c>high_pressure_zones</c>, in the file's order.</summary>
	public IReadOnlyList<int> HighPressureZones { get; set; } = Array.Empty<int>();

	/// <summary>The live fronts: the oldest first, a new one at the end.</summary>
	public List<CWeatherFront> Fronts { get; } = new();

	/// <summary>
	/// One a zone, hours until a front may be born there; it counts down without a floor. Empty until the first hour of
	/// weather fills it. Not saved, and never put back to nought in an ordinary game.
	/// </summary>
	public List<int> Cooldowns { get; } = new();

	/// <summary>One a zone, the direction its last front set off in, or nought for "draw one". Filled with the cooldowns.</summary>
	public List<int> Headings { get; } = new();

	/// <summary>What of the provinces' weather is the same all day, kept for the day: ours, and no part of the game.</summary>
	public CClimateDays Climates { get; } = new();

	private CFrozenGround? _frozenGround;

	/// <summary>
	/// <see cref="CWeatherEffects.FrozenGroundAt"/> as the defines have it, read again only when a define is set: supply
	/// and every march ask it of a province at a time. Asked from several threads at once, each may read it for itself.
	/// </summary>
	internal CFixedPoint? FrozenGroundAt(CDefines defines)
	{
		CFrozenGround? kept = _frozenGround;
		if (kept is null || kept.Version != defines.Version)
		{
			kept = new CFrozenGround(defines.Version, defines.Has(CWeatherEffects.WeatherSection, CWeatherEffects.FrozenGroundAt)
				? defines[CWeatherEffects.WeatherSection, CWeatherEffects.FrozenGroundAt] : null);
			_frozenGround = kept;
		}
		return kept.At;
	}

	private CMudRoads? _mudRoads;

	/// <summary>
	/// <see cref="CWeatherEffects.MudRoadsFrom"/> as the defines have it, in thousandths, read again only when a define is
	/// set: none where the mod gives no define, or one below nothing or of ten levels or more, which leaves no roads to
	/// relieve. Asked from several threads at once, each may read it for itself.
	/// </summary>
	internal long? MudRoadsFrom(CDefines defines)
	{
		CMudRoads? kept = _mudRoads;
		if (kept is null || kept.Version != defines.Version)
		{
			long? from = null;
			if (defines.Has(CWeatherEffects.WeatherSection, CWeatherEffects.MudRoadsFrom))
			{
				long raw = defines[CWeatherEffects.WeatherSection, CWeatherEffects.MudRoadsFrom].Raw;
				from = raw >= 0 && raw < CFixedPoint.Scale ? raw : null;
			}
			kept = new CMudRoads(defines.Version, from);
			_mudRoads = kept;
		}
		return kept.From;
	}
}
