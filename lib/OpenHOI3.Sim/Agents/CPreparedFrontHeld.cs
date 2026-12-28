namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An entry of a mod's prepared fronts as it stands for one country this hour (<see cref="CPreparedFronts"/>): how many
/// of its provinces the country borders, how many of its own provinces border them,
/// and its least figure - nought where it has none, or while an enemy holds land of the country's at home.
/// </summary>
public sealed record CPreparedFrontHeld(CPreparedFront Front, int Faced, int Facing, int Least);
