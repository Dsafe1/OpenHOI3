namespace OpenHOI3.Sim.Weather;

/// <summary>
/// <see cref="CWeatherEffects.MudRoadsFrom"/> as read at one <see cref="CDefines.Version"/>: the infrastructure, in
/// thousandths, above which roads relieve mud's toll and stop keeping mud off, or none where the mod gives no define.
/// Never changed once made, so that any thread may read it.
/// </summary>
internal sealed record CMudRoads(int Version, long? From);
