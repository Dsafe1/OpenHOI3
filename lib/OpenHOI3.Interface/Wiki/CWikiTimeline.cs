using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Dated entries in order, drawn as two columns - the date, muted, and the entry hanging beside it - with no space
/// between them; a date the entry before gave already is left blank. Every name in it is a link, countries with their flags.
/// </summary>
public sealed class CWikiTimeline
{
	public List<CWikiEntry> Entries { get; } = new();

	/// <summary>How many entries are drawn before "Show all"; 0 for all of them.</summary>
	public int Cap { get; init; }
}
