using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A row of a page's infobox: a label and its value, a band across it heading what follows, or two columns side by
/// side - a war's or a battle's two sides.
/// </summary>
public sealed class CWikiInfoRow
{
	public string Label { get; init; } = "";

	public List<CWikiRun>? Value { get; init; }

	public bool Band { get; init; }

	public List<CWikiRun>? Left { get; init; }

	public List<CWikiRun>? Right { get; init; }
}
