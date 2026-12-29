namespace OpenHOI3.Sim.Agents;

/// <summary>
/// A command a sector is cut for: its number, its divisions, the middle of where they are and the block of land most of
/// them are on, and, once a block is cut, the place in its order along the front the command stands at and how many commands
/// with a stretch of their own are in it.
/// </summary>
public readonly record struct CSectorPart(int Id, long Strength, long X, long Y, int Land, int At = 0, int Holders = 1);
