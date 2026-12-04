using System.Collections.Generic;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A line of a gallery's box: a cell of its row, the very runs the table holds - so that find in page marks it and a past
/// page's dated links lead from it - or words of the box's own; centred, wrapped where it must be.
/// </summary>
public sealed record CWikiGalleryLine
{
	/// <summary>The column of the row whose cell this line shows; -1 for <see cref="Runs"/>.</summary>
	public int Column { get; init; } = -1;

	/// <summary>The line's own words, where it shows no cell.</summary>
	public List<CWikiRun>? Runs { get; init; }

	/// <summary>A small square of a colour before the words: a party's.</summary>
	public CColor? Swatch { get; init; }

	/// <summary>Drawn in the muted colour, whatever its runs are.</summary>
	public bool Muted { get; init; }

	/// <summary>A longer text shown on hover: a law's whole chain of those before it.</summary>
	public string? Hover { get; init; }

	/// <summary>A line showing a cell of the row.</summary>
	public static CWikiGalleryLine Cell(int column, bool muted = false) => new() { Column = column, Muted = muted };

	/// <summary>The runs a line shows, for a row's cells: its cell's, or its own; none for a column the row has not.</summary>
	public List<CWikiRun> RunsOf(List<List<CWikiRun>> cells) =>
		Column >= 0 ? Column < cells.Count ? cells[Column] : new List<CWikiRun>() : Runs ?? new List<CWikiRun>();
}
