using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// A shade of a custom map source with colours of its own: its colour, and how much of it is laid over the map where the
/// source is only shaded over the terrain (<c>docs/mechanics/custommapmodes.md</c>, section 9).
/// </summary>
public readonly record struct CCustomMapShade(CColor Colour, float Strength);
