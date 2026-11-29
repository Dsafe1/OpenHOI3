using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Map;

/// <summary>One province's allied-objective marker: the country whose flag it shows, and the frame round it.</summary>
public sealed record CObjectiveMarker(int Province, CCountryTag Flag, int Frame);
