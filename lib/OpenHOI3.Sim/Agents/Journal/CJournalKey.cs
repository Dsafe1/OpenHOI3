namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>A key the line weighed: a position by its province for a division, or a division by its unit for a position - the lower the better.</summary>
public readonly record struct CJournalKey(int Id, float Key);
