using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>What a section holds, in order: paragraphs, subheadings, tables, charts, notes, timelines, lists, and blocks that fold.</summary>
public sealed class CWikiBlock
{
	public string? Subheading { get; init; }

	public List<CWikiRun>? Paragraph { get; init; }

	/// <summary>A small grey line under a table or chart, saying what its figures are.</summary>
	public string? Note { get; init; }

	public CWikiTable? Table { get; init; }

	public CWikiChart? Chart { get; init; }
	public CWikiTimeline? Timeline { get; init; }
	public CWikiList? List { get; init; }
	public CWikiFold? Fold { get; init; }
}
