using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Interface.Tooltips.Tables;

/// <summary>
/// Where a tooltip's table's columns stand and where each cell's text goes, in the units the text is measured in, from
/// the table's left edge (<c>docs/mechanics/builtin.md</c>, section 8). Each column is as wide as its widest cell with
/// <see cref="Padding"/> on each side; a first cell set in a step is <see cref="Step"/> wider for each. A group's caption
/// spans the table, and where it is wider than every column together the first column is widened to hold it.
/// </summary>
public sealed class CTooltipTableLayout
{
	/// <summary>The room between a cell's text and either side of its column.</summary>
	public const float Padding = 4f;

	/// <summary>How far each step sets a first cell in.</summary>
	public const float Step = 10f;

	private readonly float[] _lefts;
	private readonly float[] _widths;

	private CTooltipTableLayout(CTooltipTable table, float[] lefts, float[] widths, Func<string, float> width)
	{
		Table = table;
		_lefts = lefts;
		_widths = widths;
		_width = width;
		Width = lefts[^1] + widths[^1];
	}

	private readonly Func<string, float> _width;

	public CTooltipTable Table { get; }

	/// <summary>Each column's left edge.</summary>
	public IReadOnlyList<float> Lefts => _lefts;

	/// <summary>Each column's width, its padding with it.</summary>
	public IReadOnlyList<float> Widths => _widths;

	/// <summary>The whole table's.</summary>
	public float Width { get; }

	/// <param name="measure">How wide a text of one colour is in the font the table is drawn in.</param>
	public static CTooltipTableLayout Lay(CTooltipTable table, Func<string, float> measure)
	{
		float Text(string cell)
		{
			float sum = 0f;
			foreach (CTextRun run in CColouredText.Parse(cell))
			{
				sum += measure(run.Text);
			}
			return sum;
		}

		int columns = table.Columns.Count;
		var widths = new float[columns];
		var captions = new List<float>();
		foreach (CTooltipTableRow row in table.Rows)
		{
			if (row.Kind == ETooltipTableRow.Group)
			{
				captions.Add(Text(row.Cells.Count > 0 ? row.Cells[0] : "") + row.Level * Step);
				continue;
			}
			for (int column = 0; column < row.Cells.Count; column++)
			{
				float cell = Text(row.Cells[column]) + (column == 0 ? row.Level * Step : 0f);
				widths[column] = Math.Max(widths[column], cell);
			}
		}
		for (int column = 0; column < columns; column++)
		{
			widths[column] += 2 * Padding;
		}
		float all = 0f;
		foreach (float width in widths)
		{
			all += width;
		}
		foreach (float caption in captions)
		{
			if (caption + 2 * Padding > all)
			{
				widths[0] += caption + 2 * Padding - all;
				all = caption + 2 * Padding;
			}
		}
		var lefts = new float[columns];
		for (int column = 1; column < columns; column++)
		{
			lefts[column] = lefts[column - 1] + widths[column - 1];
		}
		return new CTooltipTableLayout(table, lefts, widths, Text);
	}

	/// <summary>
	/// Where a cell's text starts: after the column's padding and the row's steps, or against its right padding in a column
	/// of figures. A group's caption starts as a first cell does, across the whole table.
	/// </summary>
	public float TextX(int row, int column)
	{
		CTooltipTableRow cells = Table.Rows[row];
		string text = column < cells.Cells.Count ? cells.Cells[column] : "";
		if (cells.Kind == ETooltipTableRow.Group || column == 0 && Table.Columns[0] == ETooltipTableAlign.Left)
		{
			return _lefts[column] + Padding + (column == 0 ? cells.Level * Step : 0f);
		}
		return Table.Columns[column] == ETooltipTableAlign.Right
			? _lefts[column] + _widths[column] - Padding - _width(text)
			: _lefts[column] + Padding;
	}
}
