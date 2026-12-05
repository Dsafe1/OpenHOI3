using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>A table on a page: its columns, a figure's right-aligned, and its rows, each cell some runs; a row may be a total.</summary>
public sealed class CWikiTable
{
	/// <summary>
	/// The most columns a table has: what is made past it is not a column - a note's cells are shown as typed, in red - and
	/// the window draws no more. The drawing library takes fewer than 512, and stops the program at 512.
	/// </summary>
	public const int MostColumns = 64;

	public List<(string Header, bool Figure)> Columns { get; } = new();

	public List<(List<List<CWikiRun>> Cells, bool Total)> Rows { get; } = new();

	/// <summary>Whether its headings sort it, a click on one: by <see cref="Keys"/>, a row's key for each column.</summary>
	public bool Sortable { get; init; }

	/// <summary>Each row's keys to sort by, one a column - a number or a text - in the rows' order; for a sortable table.</summary>
	public List<IComparable[]> Keys { get; } = new();

	/// <summary>
	/// How many rows are drawn - after sorting - before "Show all N"; 0 for all of them. A total row is always drawn, and
	/// stays last however the table is sorted.
	/// </summary>
	public int Cap { get; init; }

	/// <summary>Drawn as wide as its contents ask, not across the page: a short table of few columns.</summary>
	public bool Fit { get; init; }

	/// <summary>Its rows as a gallery's boxes, drawn and saved in the table's place; null for a table drawn as one.</summary>
	public CWikiGallery? Gallery { get; init; }

	/// <summary>
	/// Whether the window draws it: one with no rows says nothing and is not drawn, not even its headings, and one of no
	/// columns is not either. One not drawn is not counted among a page's tables - a URL command's <c>n</c>, a file's
	/// "table 3" (<see cref="CWikiCommandParts.Tables"/>, <see cref="CWikiTableCsv.Captions"/>).
	/// </summary>
	public bool Drawn => Rows.Count > 0 && Columns.Count > 0;
}
