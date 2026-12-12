using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OpenHOI3.Interface.Tooltips.Tables;

/// <summary>
/// A table in a tooltip, drawn by the tooltip box as cells in columns on bands of the built-in table styles
/// (<c>docs/mechanics/builtin.md</c>, section 8). A tooltip is one text from the screen that answers it to the box, put
/// together, trimmed and compared every frame, so a table travels inside that text: <see cref="Encode"/> writes it between
/// two control characters no game text holds, and the box reads it back out (<see cref="CTooltipTableText"/>). An enhanced
/// game's alone; the original's tooltips have no tables.
/// </summary>
public sealed class CTooltipTable
{
	/// <summary>Where a table starts in a tooltip's text: start of text.</summary>
	public const char Start = '\u0002';

	/// <summary>Where it ends: end of text.</summary>
	public const char End = '\u0003';

	/// <summary>Before each row: the record separator.</summary>
	public const char RowMark = '\u001E';

	/// <summary>Between a row's cells: the unit separator.</summary>
	public const char CellMark = '\u001F';

	private readonly List<CTooltipTableRow> _rows = new();

	/// <param name="columns">How each column's cells stand, from the first; a table has as many columns as are given.</param>
	public CTooltipTable(params ETooltipTableAlign[] columns)
	{
		if (columns.Length == 0)
		{
			throw new ArgumentException("a table has at least one column", nameof(columns));
		}
		Columns = columns;
	}

	public IReadOnlyList<ETooltipTableAlign> Columns { get; }

	public IReadOnlyList<CTooltipTableRow> Rows => _rows;

	/// <summary>The columns' names.</summary>
	public CTooltipTable Header(params string[] cells) => Add(ETooltipTableRow.Header, 0, cells);

	/// <summary>An ordinary row.</summary>
	public CTooltipTable Row(params string[] cells) => Add(ETooltipTableRow.Row, 0, cells);

	/// <summary>An ordinary row whose first cell is set so many steps in: one under a group's caption.</summary>
	public CTooltipTable Row(int level, params string[] cells) => Add(ETooltipTableRow.Row, level, cells);

	/// <summary>A caption across the whole table, so many steps in.</summary>
	public CTooltipTable Group(string caption, int level = 0) => Add(ETooltipTableRow.Group, level, new[] { caption });

	/// <summary>What the rows above come to.</summary>
	public CTooltipTable Total(params string[] cells) => Add(ETooltipTableRow.Total, 0, cells);

	/// <summary>A row of any kind. Cells past the table's columns are left out; a line break in a cell is a space.</summary>
	public CTooltipTable Add(ETooltipTableRow kind, int level, IReadOnlyList<string> cells)
	{
		int most = kind == ETooltipTableRow.Group ? 1 : Columns.Count;
		_rows.Add(new CTooltipTableRow(kind, Math.Clamp(level, 0, 9), cells.Take(most).Select(Clean).ToArray()));
		return this;
	}

	/// <summary>The same table with every cell's text passed through a function: decoded as the box's font reads it.</summary>
	public CTooltipTable Map(Func<string, string> cell)
	{
		var mapped = new CTooltipTable(Columns.ToArray());
		foreach (CTooltipTableRow row in _rows)
		{
			mapped._rows.Add(row with { Cells = row.Cells.Select(cell).ToArray() });
		}
		return mapped;
	}

	/// <summary>
	/// The table as it goes into a tooltip's text: <see cref="Start"/>, a letter a column - <c>L</c> or <c>R</c> - and for
	/// each row <see cref="RowMark"/>, its kind's letter, its level's digit and its cells apart by <see cref="CellMark"/>;
	/// then <see cref="End"/>. It is put on lines of its own by whatever reads it.
	/// </summary>
	public string Encode()
	{
		var text = new StringBuilder();
		text.Append(Start);
		foreach (ETooltipTableAlign column in Columns)
		{
			text.Append(column == ETooltipTableAlign.Right ? 'R' : 'L');
		}
		foreach (CTooltipTableRow row in _rows)
		{
			text.Append(RowMark).Append(KindLetter(row.Kind)).Append((char)('0' + row.Level));
			text.Append(string.Join(CellMark, row.Cells));
		}
		text.Append(End);
		return text.ToString();
	}

	/// <summary>
	/// A table read back from what <see cref="Encode"/> wrote, with or without the marks at its two ends; null for a text
	/// that is not one.
	/// </summary>
	public static CTooltipTable? Decode(string encoded)
	{
		string body = encoded.Trim(Start, End);
		string[] parts = body.Split(RowMark);
		if (parts[0].Length == 0 || parts[0].Any(letter => letter is not ('L' or 'R')))
		{
			return null;
		}
		var table = new CTooltipTable(parts[0].Select(letter => letter == 'R' ? ETooltipTableAlign.Right : ETooltipTableAlign.Left).ToArray());
		foreach (string part in parts.Skip(1))
		{
			if (part.Length < 2 || Kind(part[0]) is not { } kind || part[1] is < '0' or > '9')
			{
				return null;
			}
			table.Add(kind, part[1] - '0', part[2..].Split(CellMark));
		}
		return table;
	}

	/// <summary>
	/// The table a row a line, for tests and logs: the kind's letter and the level, then each cell after a bar -
	/// <c>H0||IC|Days</c>, <c>G0|Infantry</c>, <c>R1|Base|2|100</c>.
	/// </summary>
	public string Describe()
	{
		return string.Join("\n", _rows.Select(Describe));
	}

	/// <summary>One row as <see cref="Describe()"/> writes it.</summary>
	public static string Describe(CTooltipTableRow row)
	{
		return $"{KindLetter(row.Kind)}{row.Level}|{string.Join("|", row.Cells)}";
	}

	private static char KindLetter(ETooltipTableRow kind) => kind switch
	{
		ETooltipTableRow.Header => 'H',
		ETooltipTableRow.Group => 'G',
		ETooltipTableRow.Total => 'T',
		_ => 'R',
	};

	private static ETooltipTableRow? Kind(char letter) => letter switch
	{
		'H' => ETooltipTableRow.Header,
		'R' => ETooltipTableRow.Row,
		'G' => ETooltipTableRow.Group,
		'T' => ETooltipTableRow.Total,
		_ => null,
	};

	/// <summary>A cell's text with nothing in it that would end the cell, the row or the table early.</summary>
	private static string Clean(string cell)
	{
		if (cell.IndexOfAny(Marks) < 0)
		{
			return cell;
		}
		var clean = new StringBuilder(cell.Length);
		foreach (char letter in cell)
		{
			if (letter is '\n' or '\r')
			{
				clean.Append(' ');
			}
			else if (Array.IndexOf(Marks, letter) < 0)
			{
				clean.Append(letter);
			}
		}
		return clean.ToString();
	}

	private static readonly char[] Marks = { Start, End, RowMark, CellMark, '\n', '\r' };
}
