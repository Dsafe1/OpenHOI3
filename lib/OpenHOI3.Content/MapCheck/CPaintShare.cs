using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.MapCheck;

/// <summary>How many pixels of the square a province's terrain is counted in are painted as a terrain.</summary>
/// <param name="Index">The palette index most of them are painted with.</param>
public readonly record struct CPaintShare(CTerrain Terrain, int Pixels, byte Index);
