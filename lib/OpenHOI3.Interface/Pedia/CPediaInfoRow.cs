using System.Collections.Generic;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A row of a page's infobox: a label and its value, a band across it heading what follows, or two columns side by
/// side - a war's or a battle's two sides.
/// </summary>
public sealed class CPediaInfoRow
{
	public string Label { get; init; } = "";

	public List<CPediaRun>? Value { get; init; }

	public bool Band { get; init; }

	public List<CPediaRun>? Left { get; init; }

	public List<CPediaRun>? Right { get; init; }
}
