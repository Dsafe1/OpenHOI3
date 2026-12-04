namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A span of days shaded on a time chart - a battle, so that a dip explains itself - from its first day to its last, both
/// counted; what it is on hover, and the page it links to.
/// </summary>
public sealed record CWikiChartSpan(int From, int To, string Tip, CWikiAddress? Link = null);
