using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A newspaper's headline over a story (<c>docs/mechanics/wiki.md</c>, section 4.2): its words in a larger face than the
/// body's - a section heading's for the lead story, a smaller bold one for the rest.
/// </summary>
public sealed record CWikiHeadline(List<CWikiRun> Runs, bool Lead);
