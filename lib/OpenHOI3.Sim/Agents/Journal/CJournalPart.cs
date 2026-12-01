namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What one part added to an attack target's weight, in thousandths.</summary>
public readonly record struct CJournalPart(EJournalWeightPart Part, long Value);
