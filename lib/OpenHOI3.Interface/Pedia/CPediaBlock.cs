using System.Collections.Generic;

namespace OpenHOI3.Interface.Pedia;

/// <summary>What a section holds, in order: paragraphs, subheadings, tables, charts and notes.</summary>
public sealed class CPediaBlock
{
	public string? Subheading { get; init; }

	public List<CPediaRun>? Paragraph { get; init; }

	/// <summary>A small grey line under a table or chart, saying what its figures are.</summary>
	public string? Note { get; init; }

	public CPediaTable? Table { get; init; }

	public CPediaChart? Chart { get; init; }
}
