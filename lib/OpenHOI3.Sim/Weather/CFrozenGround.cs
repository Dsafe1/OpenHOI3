namespace OpenHOI3.Sim.Weather;

/// <summary>
/// <see cref="CWeatherEffects.FrozenGroundAt"/> as read at one <see cref="CDefines.Version"/>: how frozen ground must be
/// before its mud counts for nothing, or none where the mod gives no define. Never changed once made, so that any thread
/// may read it.
/// </summary>
internal sealed record CFrozenGround(int Version, CFixedPoint? At);
