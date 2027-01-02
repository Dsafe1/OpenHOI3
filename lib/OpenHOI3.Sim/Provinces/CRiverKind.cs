namespace OpenHOI3.Sim.Provinces;

/// <summary>
/// A kind of river a mod declares for an enhanced game (<c>docs/mechanics/movement.md</c>, section 2a): what crossing one
/// costs an attacker and what it does to the speed of whoever crosses it.
/// </summary>
/// <param name="Name">As the mod writes it, in its own file and in a row of adjacencies.csv.</param>
/// <param name="CrossingPenalty">What attacking across one costs, nought or below, before the unit's own figure and its leader's.</param>
/// <param name="Movement">Added to the unit's own movement figure for rivers; nought for the original's rule.</param>
public sealed record CRiverKind(string Name, CFixedPoint CrossingPenalty, CFixedPoint Movement);
