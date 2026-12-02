using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Pedia;

/// <summary>A table on a page: its columns, a figure's right-aligned, and its rows, each cell some runs; a row may be a total.</summary>
public sealed class CPediaTable
{
	public List<(string Header, bool Figure)> Columns { get; } = new();

	public List<(List<List<CPediaRun>> Cells, bool Total)> Rows { get; } = new();

	/// <summary>Whether its headings sort it, a click on one: by <see cref="Keys"/>, a row's key for each column.</summary>
	public bool Sortable { get; init; }

	/// <summary>Each row's keys to sort by, one a column - a number or a text - in the rows' order; for a sortable table.</summary>
	public List<IComparable[]> Keys { get; } = new();
}
