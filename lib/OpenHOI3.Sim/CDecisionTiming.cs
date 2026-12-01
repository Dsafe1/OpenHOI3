namespace OpenHOI3.Sim;

/// <summary>
/// What a profile has of one decision's orders (<see cref="CTickProfile.Decisions"/>), in stopwatch ticks: how often an
/// order to take it was drained and how often it was then taken - the others refused, its <c>potential</c> or its
/// <c>allow</c> no longer holding - the time of them all, the part of that spent asking whether it may be taken, and
/// the longest one.
/// </summary>
public readonly record struct CDecisionTiming(string Name, int Orders, int Taken, long Ticks, long AskTicks, long Most);
