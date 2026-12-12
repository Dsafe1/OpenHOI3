using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OpenHOI3.Interface.Tooltips.Tables;

/// <summary>
/// The tables in a tooltip's text (<see cref="CTooltipTable"/>), as the tooltip box lays the text out: each table taken
/// out and a line put in for each of its rows, which nothing breaks or colours - so that the text around it is broken
/// and coloured as it always was, a colour runs on over the table as over any line, and a row is a line of the box to
/// scroll by. See <c>docs/mechanics/builtin.md</c>, section 8.
/// </summary>
public static class CTooltipTableText
{
	/// <summary>
	/// The text with each table a line a row, each line <see cref="CTooltipTable.Start"/>, the table's number among
	/// <paramref name="tables"/>, a full stop and the row's - on lines of their own, a line break put in before and after
	/// where the text has none. A text with no table comes back as it is; one that is not a table is left in the text.
	/// </summary>
	public static string Placeholders(string text, out List<CTooltipTable> tables)
	{
		tables = new List<CTooltipTable>();
		if (text.IndexOf(CTooltipTable.Start) < 0)
		{
			return text;
		}
		var laid = new StringBuilder(text.Length);
		int at = 0;
		while (at < text.Length)
		{
			int start = text.IndexOf(CTooltipTable.Start, at);
			int end = start < 0 ? -1 : text.IndexOf(CTooltipTable.End, start + 1);
			if (start < 0 || end < 0 || CTooltipTable.Decode(text[start..(end + 1)]) is not { } table)
			{
				laid.Append(text, at, (start < 0 || end < 0 ? text.Length : end + 1) - at);
				at = start < 0 || end < 0 ? text.Length : end + 1;
				continue;
			}
			laid.Append(text, at, start - at);
			if (laid.Length > 0 && laid[^1] != '\n')
			{
				laid.Append('\n');
			}
			int number = tables.Count;
			tables.Add(table);
			for (int row = 0; row < table.Rows.Count; row++)
			{
				if (row > 0)
				{
					laid.Append('\n');
				}
				laid.Append(Placeholder(number, row));
			}
			at = end + 1;
			if (at < text.Length && text[at] != '\n')
			{
				laid.Append('\n');
			}
		}
		return laid.ToString();
	}

	/// <summary>The line that stands for a table's row.</summary>
	public static string Placeholder(int table, int row)
	{
		return CTooltipTable.Start + table.ToString(CultureInfo.InvariantCulture) + "." + row.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// Whether a laid-out line stands for a table's row, and which: the line's own, with any colour escape the layout put
	/// in front of it.
	/// </summary>
	public static bool TryRow(string line, out int table, out int row)
	{
		table = row = -1;
		int at = line.IndexOf(CTooltipTable.Start);
		if (at < 0)
		{
			return false;
		}
		string[] parts = line[(at + 1)..].Split('.');
		return parts.Length == 2
			&& int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out table)
			&& int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out row);
	}

	/// <summary>The text with each table as <see cref="CTooltipTable.Describe"/> writes it: for tests and logs.</summary>
	public static string Describe(string text)
	{
		string laid = Placeholders(text, out List<CTooltipTable> tables);
		if (tables.Count == 0)
		{
			return text;
		}
		var described = new List<string>();
		foreach (string line in laid.Split('\n'))
		{
			described.Add(TryRow(line, out int table, out int row) ? CTooltipTable.Describe(tables[table].Rows[row]) : line);
		}
		return string.Join("\n", described);
	}
}
