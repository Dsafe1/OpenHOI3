namespace OpenHOI3.Sim.Countries;

/// <summary>
/// Where in a <see cref="COutlinerLayout"/> something is to go: into the group of that number, or into the main list for
/// nought; before that unit or that group, or last where both are nought or the one named is not there.
/// </summary>
public readonly record struct COutlinerPlace(int Group = 0, int BeforeUnit = 0, int BeforeGroup = 0);
