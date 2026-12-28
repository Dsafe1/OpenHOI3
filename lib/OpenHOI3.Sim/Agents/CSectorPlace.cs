namespace OpenHOI3.Sim.Agents;

/// <summary>A position as a sector is cut: where it is on the map, how many divisions it wants and which block of land it is of.</summary>
public readonly record struct CSectorPlace(int Province, long X, long Y, long Want, int Land);
