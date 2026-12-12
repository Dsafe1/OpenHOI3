namespace OpenHOI3.Sim.Settings;

/// <summary>
/// An enhanced game's rule for what the Wiki shows of foreign countries and units, fog of war on or off: everything live
/// as the record holds it, or a foreign country's pages as of the day the reader's spies know it to
/// (<c>docs/mechanics/wiki.md</c>, section 10).
/// </summary>
public enum EWikiIntelRule
{
	/// <summary>Fog of war off: every page live.</summary>
	Open = 0,

	/// <summary>Fog of war on: a foreign country's pages its revision at today less the lag its spies give.</summary>
	FogOfWar = 1,
}
