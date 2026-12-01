namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>A unit sent to a province, and whether the move was taken.</summary>
public readonly record struct CJournalSend(int Unit, int To, bool Taken);
