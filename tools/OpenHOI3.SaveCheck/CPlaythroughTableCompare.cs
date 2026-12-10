using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim.Playthrough;

/// <summary>
/// The playthrough record's block as a save holds it set beside the block written again from the loaded game, key by key
/// (<c>docs/savecheck.md</c>, <c>playthrough</c>): each table the same word for word; the same row for row, its years
/// packed otherwise - an older save's years, of fewer columns than the table has since, written again of them all with
/// nought in those they lacked; the save's rows kept and more told at the load's hour - a table a save from before it was
/// kept lacks, which the record's start fills (<c>CPlaythrough.Begin</c>); or different, at its first row that is. And each
/// key of the open part the same, gained - one a save from before it was kept lacks - or different. What
/// <see cref="CPlaythroughCheck"/> tells under "written again".
/// </summary>
internal static class CPlaythroughTableCompare
{
	/// <summary>Each key's verdict, printed; the number of tables and keys that do not come back row for row.</summary>
	public static int Run(string originalBlock, string writtenBlock, long loadHour)
	{
		ClausewitzNode original = ClausewitzParser.Parse(originalBlock).Children.Single();
		ClausewitzNode written = ClausewitzParser.Parse(writtenBlock).Children.Single();
		var names = new CPlaythrough().Tables.Select(table => table.Name).ToHashSet();
		var keys = original.Children.Select(child => child.Key ?? "").Concat(written.Children.Select(child => child.Key ?? "")).Distinct().ToList();
		int different = 0, wordForWord = 0, rowForRow = 0;
		var gained = new List<string>();
		var others = new List<string>();
		foreach (string key in keys)
		{
			List<ClausewitzNode> before = original.Children.Where(child => child.Key == key).ToList();
			List<ClausewitzNode> after = written.Children.Where(child => child.Key == key).ToList();
			bool same = Words(before) == Words(after);
			if (!names.Contains(key))
			{
				if (same)
				{
					continue;
				}
				if (before.Count == 0)
				{
					gained.Add(key);
				}
				else
				{
					different++;
					others.Add(key);
				}
				continue;
			}
			if (same)
			{
				wordForWord++;
				continue;
			}
			(bool back, string verdict) = Rows(key, before.SingleOrDefault(), after.SingleOrDefault(), loadHour);
			if (back)
			{
				rowForRow++;
			}
			else
			{
				different++;
			}
			Console.WriteLine($"  table {key}: {verdict}");
		}
		Console.WriteLine($"  tables word for word: {wordForWord}; row for row, written otherwise: {rowForRow}; " +
			$"open part's keys gained: {(gained.Count == 0 ? "none" : string.Join(", ", gained))}; " +
			$"different: {(others.Count == 0 ? "none" : string.Join(", ", others))}");
		return different;
	}

	/// <summary>A key's entries as one line of words, keys and braces kept.</summary>
	private static string Words(IEnumerable<ClausewitzNode> nodes)
	{
		var text = new StringBuilder();
		foreach (ClausewitzNode node in nodes)
		{
			Append(node, text);
		}
		return text.ToString();
	}

	private static void Append(ClausewitzNode node, StringBuilder text)
	{
		if (node.Key is not null)
		{
			text.Append(node.Key).Append('=');
		}
		if (!node.IsBlock)
		{
			text.Append(node.IsQuoted ? "\"" + node.Value + "\"" : node.Value).Append(' ');
			return;
		}
		text.Append("{ ");
		foreach (ClausewitzNode child in node.Children)
		{
			Append(child, text);
		}
		text.Append("} ");
	}

	/// <summary>A table's years read back as rows on each side and set beside each other: whether its rows came back, and how.</summary>
	private static (bool Back, string Verdict) Rows(string name, ClausewitzNode? before, ClausewitzNode? after, long loadHour)
	{
		var (a, aTexts, aColumns) = Read(name, before);
		var (b, bTexts, bColumns) = Read(name, after);
		string columns = aColumns.Count == 0 ? $"written of {string.Join("/", bColumns.Distinct())} columns"
			: $"the save's years of {string.Join("/", aColumns.Distinct())} columns, written of {string.Join("/", bColumns.Distinct())}";
		int differing = 0, first = -1;
		for (int row = 0; row < Math.Min(a.Count, b.Count); row++)
		{
			if (Row(a, aTexts, row) != Row(b, bTexts, row))
			{
				differing++;
				first = first < 0 ? row : first;
			}
		}
		if (differing > 0)
		{
			return (false, $"DIFFERENT, {differing:N0} of {a.Count:N0} rows, first row {first}: '{Row(a, aTexts, first)}' became " +
				$"'{Row(b, bTexts, first)}'; {columns}");
		}
		if (a.Count == b.Count)
		{
			return (true, $"the same row for row ({a.Count:N0} rows), packed otherwise: {columns}");
		}
		// More rows written than read, every one at the load's hour: told as the record began again at the load.
		if (b.Count > a.Count && Enumerable.Range(a.Count, b.Count - a.Count).All(row => b.Hours[row] == loadHour))
		{
			IEnumerable<int> told = Enumerable.Range(a.Count, Math.Min(b.Count - a.Count, 8));
			return (true, $"the save's {a.Count:N0} rows kept, {b.Count - a.Count:N0} more told at the load's hour; {columns}; " +
				$"the first: {string.Join(", ", told.Select(row => "'" + Row(b, bTexts, row) + "'"))}");
		}
		return (false, $"DIFFERENT, {a.Count:N0} rows read and {b.Count:N0} written; {columns}");
	}

	private static string Row(CPlaythroughTable table, CPlaythroughTexts texts, int row) =>
		table.Hours[row] + " " + string.Join(" ", Enumerable.Range(0, table.Columns.Length).Select(column =>
			table.IsText[column] ? "\"" + texts.Text(table[row, column]) + "\"" : table[row, column].ToString()));

	/// <summary>A table's years unpacked into a table of its own, and how many columns each year was packed with.</summary>
	private static (CPlaythroughTable Table, CPlaythroughTexts Texts, List<int> Columns) Read(string name, ClausewitzNode? node)
	{
		var record = new CPlaythrough();
		CPlaythroughTable table = record.TableNamed(name)!;
		var columns = new List<int>();
		foreach (ClausewitzNode year in node?.Children.Where(child => child.IsBlock) ?? Enumerable.Empty<ClausewitzNode>())
		{
			byte[]? bytes = year.Children.ElementAtOrDefault(2)?.Value is { } letters ? CSaveStatistics.Bytes(letters) : null;
			if (bytes is null || !CPlaythroughBlock.Unpack(bytes, table, record.Texts))
			{
				throw new InvalidDataException($"{name}: a year that does not read");
			}
			columns.Add(ColumnsOf(bytes));
		}
		return (table, record.Texts, columns);
	}

	/// <summary>The number of columns a packed year was written with: its second number.</summary>
	private static int ColumnsOf(byte[] block)
	{
		using var deflate = new DeflateStream(new MemoryStream(block, 1, block.Length - 1), CompressionMode.Decompress);
		ReadNumber(deflate);
		return (int)ReadNumber(deflate);
	}

	private static long ReadNumber(Stream stream)
	{
		ulong bits = 0;
		for (int shift = 0; ; shift += 7)
		{
			int next = stream.ReadByte();
			if (next < 0)
			{
				throw new EndOfStreamException();
			}
			bits |= (ulong)(next & 0x7F) << shift;
			if ((next & 0x80) == 0)
			{
				break;
			}
		}
		return (long)(bits >> 1) ^ -(long)(bits & 1);
	}
}
