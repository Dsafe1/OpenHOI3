using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Ui.Tables;

/// <summary>
/// What a screen gives a declared <c>table</c> to show (<c>docs/mechanics/uilanguage.md</c>, section 10.2): its columns, its
/// rows in the order they stand, which column they are sorted by and which way, and what a press of a head or of a row does.
/// It is taken as it is and never asked again: a table that changed is given anew.
/// </summary>
public sealed class CUiTableData
{
	public CUiTableData(IReadOnlyList<CUiTableColumn> columns, IReadOnlyList<CUiTableRow> rows)
	{
		Columns = columns;
		Rows = rows;
	}

	public IReadOnlyList<CUiTableColumn> Columns { get; }

	public IReadOnlyList<CUiTableRow> Rows { get; }

	/// <summary>The column the rows are sorted by, -1 for none.</summary>
	public int SortedBy { get; init; } = -1;

	public bool Ascending { get; init; }

	/// <summary>Whether the first column names the rows, and is written so; in a table of lists side by side it is one list like the others.</summary>
	public bool FirstNames { get; init; } = true;

	/// <summary>Whether it is another table than the one before, shown from its top, and not the same in another order.</summary>
	public bool FromTop { get; init; } = true;

	/// <summary>A head pressed, by its column.</summary>
	public Action<int>? Sort { get; init; }

	/// <summary>A row pressed that does something, by its place.</summary>
	public Action<int>? Press { get; init; }

	/// <summary>What a cell says in a tooltip, by its row and column; null or empty for nothing.</summary>
	public Func<int, int, string?>? Tip { get; init; }
}
