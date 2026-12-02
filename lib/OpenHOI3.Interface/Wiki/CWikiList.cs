using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Items of a kind: <see cref="Inline"/>, one flowing line - "A, B, C and 12 more", the rest opening on a click - or
/// else a bullet each, hanging, with no space between them. Every name in it is a link, countries with their flags.
/// </summary>
public sealed class CWikiList
{
	public List<List<CWikiRun>> Items { get; } = new();

	public bool Inline { get; init; }

	/// <summary>How many items are drawn before "and N more" (inline) or "Show all" (bullets); 0 for all of them.</summary>
	public int Cap { get; init; }
}
