namespace OpenHOI3.Sim.Settings;

/// <summary>
/// An enhanced game's rule for what the Wiki shows of foreign countries and units: everything as the record holds it,
/// only what the country and its allies see now, or information discovered over time and through espionage.
/// </summary>
public enum EWikiIntelRule
{
	Open = 0,
	FogOfWar = 1,
	Discovery = 2,
}
