namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A run of battles won, or lost, one after another (<see cref="CWikiRecordBook.Streaks"/>): how many, the first and last
/// battles of it, and the battle that ended it - 0 while it goes on.
/// </summary>
public sealed record CWikiStreak(bool Winning, int Length, int First, int Last, int EndedBy);
