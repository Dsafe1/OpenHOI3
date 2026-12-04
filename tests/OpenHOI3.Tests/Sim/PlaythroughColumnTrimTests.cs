using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The record's columns hold a save's rows exactly once it is read (<see cref="CPlaythroughTable.TrimExcess"/>), and past
/// <see cref="CPlaythroughColumn.GrowsByAQuarter"/> rows grow by a quarter, not double (<c>playthrough.md</c>, section 4).
/// </summary>
public class PlaythroughColumnTrimTests
{
	[Fact]
	public void A_column_trimmed_holds_its_rows_exactly_and_grows_again()
	{
		var column = new CPlaythroughColumn();
		for (int i = 0; i < 100; i++)
		{
			column.Add(i * 3);
		}
		Assert.Equal(4L * 128, column.MemoryBytes);
		column.TrimExcess();
		Assert.Equal(4L * 100, column.MemoryBytes);
		column.Add(7);
		Assert.Equal(101, column.Count);
		Assert.Equal(297, column[99]);
		Assert.Equal(7, column[100]);
		Assert.Equal(4L * 200, column.MemoryBytes);
	}

	[Fact]
	public void An_empty_column_keeps_its_room_and_a_large_one_grows_by_a_quarter()
	{
		var empty = new CPlaythroughColumn(4);
		empty.TrimExcess();
		empty.Add(1);
		Assert.Equal(1, empty[0]);

		var large = new CPlaythroughColumn(CPlaythroughColumn.GrowsByAQuarter);
		for (int i = 0; i <= CPlaythroughColumn.GrowsByAQuarter; i++)
		{
			large.Add(i);
		}
		Assert.Equal(4L * (CPlaythroughColumn.GrowsByAQuarter + CPlaythroughColumn.GrowsByAQuarter / 4), large.MemoryBytes);
		Assert.Equal(CPlaythroughColumn.GrowsByAQuarter, large[CPlaythroughColumn.GrowsByAQuarter]);
	}

	[Fact]
	public void A_table_trimmed_reads_as_before_by_its_index_and_by_hour()
	{
		var table = new CPlaythroughTable("unit_moved", "*unit province");
		for (int row = 0; row < 300; row++)
		{
			table.Add(row / 10, row % 7 + 1, row);
		}
		long before = table.MemoryBytes();
		var rowsOfThree = table.Where(0, 3);
		table.TrimExcess();
		Assert.True(table.MemoryBytes() < before);
		Assert.Equal(rowsOfThree, table.Where(0, 3));
		Assert.Equal(table.Where(0, 3, 5, 20), rowsOfThree.FindAll(row => row / 10 >= 5 && row / 10 < 20));
		Assert.Equal(150, table.FirstAtOrAfter(15));
		table.Add(30, 3, 300);
		Assert.Equal(300, table.Where(0, 3)[^1]);
		Assert.Equal(300, table[300, 1]);
	}
}
