using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// An entry of a timeline: when, in the timeline's narrow column ("4 January", "1940"), and what, as runs; with a
/// longer text it opens to - an event's - its title then drawn as a toggle that costs no line while shut.
/// </summary>
public sealed record CWikiEntry(string When, List<CWikiRun> Runs, string? Detail = null)
{
	/// <summary>The page its <see cref="When"/> names, where it has one: a year's ("1940"), <c>wiki://year/1940</c>.</summary>
	public CWikiAddress? WhenLink { get; init; }
}
