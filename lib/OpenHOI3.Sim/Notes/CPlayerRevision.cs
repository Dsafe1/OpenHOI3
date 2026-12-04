namespace OpenHOI3.Sim.Notes;

/// <summary>
/// A revision of one of the player's notes (<c>docs/mechanics/wiki.md</c>, section 8.1): the text as one save of it left
/// it. Not game state.
/// </summary>
/// <param name="Number">Its number among the note's revisions, from 1; the numbers go on where older ones are dropped.</param>
/// <param name="Day">The game's day it was saved on (<see cref="CDate.DayNumber"/>).</param>
/// <param name="Text">The text as saved.</param>
public sealed record CPlayerRevision(int Number, int Day, string Text);
