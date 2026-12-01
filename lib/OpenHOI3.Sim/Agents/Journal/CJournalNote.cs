namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// A line of a part of the AI that tells its decisions in words, as its own trace writes them - the invasion planner's
/// candidates and scores, its plans and why it made none (<c>docs/mechanics/moving.md</c>, section 16): the part, and the line.
/// Headquarters 0: the country's, not an agent's.
/// </summary>
public sealed record CJournalNote(long Hour, int Headquarters, string Topic, string Text) : CJournalEntry(Hour, Headquarters);
