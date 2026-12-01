namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// One decision of the land AI in its journal (<see cref="CAiJournal"/>): the hour it was made at, counted from the game's
/// start, and the headquarters of the agent that made it - 0 where none did.
/// </summary>
public abstract record CJournalEntry(long Hour, int Headquarters);
