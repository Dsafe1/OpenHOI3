using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.MapEdit;

/// <summary>What Mend proposes for one province.</summary>
/// <param name="Terrain">What it is painted with, or null where no paint there is would put it right.</param>
/// <param name="Pixels">How many pixels that takes.</param>
/// <param name="Off">How many degrees off its neighbours it is.</param>
/// <param name="OffThen">And how many it would be.</param>
public sealed record CMendedProvince(int Province, CTerrain? Terrain, int Pixels, double Off, double OffThen);
