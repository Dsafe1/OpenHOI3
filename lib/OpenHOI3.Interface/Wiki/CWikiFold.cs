using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Blocks under a heading that opens and shuts them - a year of a country's history - drawn as a subheading with a
/// triangle; <see cref="Open"/> as the page first shows it. The text written by the tool holds them all.
/// </summary>
public sealed class CWikiFold
{
	public string Label { get; init; } = "";

	/// <summary>A muted word after the label: "23 entries".</summary>
	public string Count { get; init; } = "";

	public bool Open { get; init; }

	public List<CWikiBlock> Blocks { get; } = new();

	/// <summary>
	/// The page its label names, where it has one: a year's fold, the year's page (<c>wiki://year/1940</c>). Set again where a
	/// past page's links are led to their own day (<see cref="CWikiAsOf.Date"/>).
	/// </summary>
	public CWikiAddress? Link { get; set; }
}
