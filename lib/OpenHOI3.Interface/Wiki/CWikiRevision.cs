using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The header of a page as it read on a past day (<c>docs/mechanics/wiki.md</c>, section 9), centred under its line as an
/// encyclopedia's old revision is: "Revision as of 20 October 1939" in bold, and under it the steps to the page's
/// revision before, its latest and its revision after - each a link, or plain where there is nothing to go to.
/// </summary>
public sealed record CWikiRevision(List<CWikiRun> Title, List<CWikiRun> Steps);
