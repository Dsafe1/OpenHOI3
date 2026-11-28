namespace OpenHOI3.Sim.Units;

/// <summary>
/// What a level of one technology does to one unit type's build cost, the men it takes and its build time, each in
/// thousandths: the technology's <c>build_cost_ic_modifier</c>, <c>build_cost_mp_modifier</c> and
/// <c>build_time_modifier</c> at the type's place. A country's term is each times its level of the technology, summed
/// over the type's terms (<c>docs/mechanics/upkeep.md</c>, section 6).
/// </summary>
public sealed record CBuildTerm(string Technology, long Cost, long Manpower, long Time);
