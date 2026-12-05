namespace OpenHOI3.Content.Saves;

/// <summary>
/// A tab of the Wiki's window as a save keeps it (<see cref="CSaveWikiTabs"/>): its page's address as the address box
/// says it - a past revision's <c>@</c> day with it - the title its bar showed, and how far down its page stood, in the
/// window's pixels.
/// </summary>
public sealed record CSavedWikiTab(string Address, string Title, int Scroll);
