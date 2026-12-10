using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// An indexed column's index, packed (<see cref="CPlaythroughIndex"/>; <c>playthrough.md</c>, section 4.2): the rows of a
/// value are those a scan of the column finds, in row order, between any two hours - packed from a save's rows, kept beside
/// the packed as they are recorded, packed again past an eighth, and in a table cut at an hour.
/// </summary>
public class PlaythroughIndexTests
{
	/// <summary>The rows a scan finds: what the index must answer.</summary>
	private static List<int> Scan(CPlaythroughTable table, int column, int value, long from, long to)
	{
		var rows = new List<int>();
		for (int row = 0; row < table.Count; row++)
		{
			if (table[row, column] == value && value != 0 && table.Hours[row] >= from && table.Hours[row] < to)
			{
				rows.Add(row);
			}
		}
		return rows;
	}

	private static void Same(CPlaythroughTable table, Random random, int values)
	{
		long last = table.Count == 0 ? 0 : table.Hours[table.Count - 1];
		for (int i = 0; i < 40; i++)
		{
			int column = random.Next(2);
			// Half the time a value the column holds, else any - most of which it does not.
			int value = random.Next(2) == 0 && table.Count > 0 ? table[random.Next(table.Count), column] : random.Next(-2, values + 2);
			long from = random.Next(2) == 0 ? 0 : random.Next((int)last + 2);
			long to = random.Next(2) == 0 ? long.MaxValue : from + random.Next((int)last + 2);
			Assert.Equal(Scan(table, column, value, from, to), table.Where(column, value, from, to));
		}
	}

	[Theory]
	[InlineData(50, 10)]
	[InlineData(70_000, 5_000)]
	[InlineData(200_000, 3_000_000)]
	public void A_value_s_rows_are_those_a_scan_finds_as_rows_come_and_are_packed(int rows, int values)
	{
		var random = new Random(rows);
		var table = new CPlaythroughTable("unit_moved", "*unit *province plain");
		int hour = 0;
		for (int row = 0; row < rows; row++)
		{
			hour += random.Next(3);
			// Values over a range wide and narrow, some nought, which is never indexed; the second column far apart, which
			// is counted by a dictionary rather than an array over its range.
			table.Add(hour, random.Next(values + 1), random.Next(4) == 0 ? 0 : random.Next(values) * 1_000 - 7, row);
			if (row % 9_973 == 0)
			{
				Same(table, random, values);
			}
		}
		Same(table, random, values);
		CPlaythroughTable cut = table.Upto(hour / 2);
		long cutLast = cut.Count == 0 ? 0 : cut.Hours[cut.Count - 1];
		for (int i = 0; i < 100; i++)
		{
			int value = random.Next(values + 1);
			long from = random.Next((int)cutLast + 2);
			Assert.Equal(Scan(cut, 0, value, from, long.MaxValue), cut.Where(0, value, from));
		}
	}

	[Fact]
	public void A_save_s_years_read_in_are_indexed_in_one_go_and_rows_after_them_beside()
	{
		var texts = new CPlaythroughTexts();
		var written = new CPlaythroughTable("unit_moved", "*unit *province plain");
		var random = new Random(5);
		for (int row = 0; row < 100_000; row++)
		{
			written.Add(row / 7, random.Next(1, 300), random.Next(1, 20_000), row);
		}
		var read = new CPlaythroughTable("unit_moved", "*unit *province plain");
		Assert.True(CPlaythroughBlock.Unpack(CPlaythroughBlock.Pack(written, 0, 60_000, texts), read, texts));
		Assert.True(CPlaythroughBlock.Unpack(CPlaythroughBlock.Pack(written, 60_000, 100_000, texts), read, texts));
		read.TrimExcess();
		for (int value = 0; value < 300; value++)
		{
			Assert.Equal(written.Where(0, value), read.Where(0, value));
		}
		read.Add(100_000 / 7, 17, 5, 0);
		Assert.Equal(100_000, read.Where(0, 17)[^1]);
		Assert.Equal(Scan(read, 1, 5, 0, long.MaxValue), read.Where(1, 5));
	}
}
