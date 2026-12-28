namespace OpenHOI3.Sim.Countries;

/// <summary>One place of a <see cref="COutlinerLayout"/>: a group, or the number of a unit in none.</summary>
public readonly record struct COutlinerItem(int Unit, COutlinerGroup? Group = null);
