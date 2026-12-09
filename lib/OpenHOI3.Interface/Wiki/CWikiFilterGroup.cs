using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// One filter of a page's filter bar (<see cref="CWikiFilterBar"/>): its label, how its choices are drawn, and the choices,
/// the first "All" - each the page's address with it chosen, so that choosing one opens that address.
/// </summary>
public sealed class CWikiFilterGroup
{
	public string Label { get; init; } = "";

	public EWikiFilterStyle Style { get; init; }

	public List<CWikiFilterOption> Options { get; } = new();

	/// <summary>The choice made, or the first where none is marked.</summary>
	public CWikiFilterOption? Chosen => Options.Find(o => o.Chosen) ?? (Options.Count > 0 ? Options[0] : null);
}
