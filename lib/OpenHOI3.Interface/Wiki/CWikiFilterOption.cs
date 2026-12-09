namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// One choice of a filter (<see cref="CWikiFilterGroup"/>): its words, how many the page would show with it chosen and the
/// other filters as they are ("" where it is not counted), the page's address with it chosen, whether it is the one
/// chosen now, and how far in a menu draws it - a headquarters under another.
/// </summary>
public sealed record CWikiFilterOption(string Label, string Count, CWikiAddress Address, bool Chosen, int Depth = 0);
