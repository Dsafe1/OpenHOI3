namespace OpenHOI3.Sim.Notes;

/// <summary>
/// One of the player's own notes (<c>docs/mechanics/wiki.md</c>, section 8): the notes on a page of the Wiki, or an
/// article of the player's. Not game state: nothing in play reads it.
/// </summary>
/// <param name="Page">The page it is kept under, as an address's text: the page it is the talk of
/// (<c>wiki://battle/2206</c>), or for an article its own (<c>wiki://note/War plan</c>).</param>
/// <param name="Title">The page's title as it stood when the note was last written; an article's name.</param>
/// <param name="Text">What the player wrote, as typed.</param>
/// <param name="Article">Whether it is an article of the player's own, rather than the talk of a page of the Wiki's.</param>
/// <param name="Day">The game's day it was last written on (<see cref="CDate.DayNumber"/>).</param>
/// <param name="Order">The count of notes written when it was last written: the newest has the highest.</param>
public sealed record CPlayerNote(string Page, string Title, string Text, bool Article, int Day, long Order);
