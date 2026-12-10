using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The record's columns hold a save's rows exactly once it is read (<see cref="CPlaythroughTable.TrimExcess"/>), and grow by
/// chunks of <see cref="CPlaythroughColumn.ChunkRows"/> rows, never copied whole (<c>playthrough.md</c>, sections 4 and 4.3).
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
	public void An_empty_column_keeps_its_room_and_a_large_one_grows_by_whole_chunks()
	{
		var empty = new CPlaythroughColumn();
		empty.TrimExcess();
		empty.Add(1);
		Assert.Equal(1, empty[0]);

		var large = new CPlaythroughColumn();
		for (int i = 0; i <= 2 * CPlaythroughColumn.ChunkRows; i++)
		{
			large.Add(i);
		}
		Assert.Equal(4L * 3 * CPlaythroughColumn.ChunkRows, large.MemoryBytes);
		Assert.Equal(CPlaythroughColumn.ChunkRows, large[CPlaythroughColumn.ChunkRows]);
		Assert.Equal(2 * CPlaythroughColumn.ChunkRows, large[2 * CPlaythroughColumn.ChunkRows]);
		large.TrimExcess();
		Assert.Equal(4L * (2 * CPlaythroughColumn.ChunkRows + 1), large.MemoryBytes);
		for (int i = 0; i <= 2 * CPlaythroughColumn.ChunkRows; i += 997)
		{
			Assert.Equal(i, large[i]);
		}
	}

	[Fact]
	public void A_row_past_the_last_is_none_and_a_column_reserved_holds_what_it_was_asked()
	{
		var column = new CPlaythroughColumn();
		column.Reserve(CPlaythroughColumn.ChunkRows + 5);
		Assert.Equal(4L * (CPlaythroughColumn.ChunkRows + 5), column.MemoryBytes);
		column.Add(9);
		Assert.Equal(9, column[0]);
		Assert.Throws<System.IndexOutOfRangeException>(() => column[1]);
		Assert.Throws<System.IndexOutOfRangeException>(() => column[-1]);
		column.Clear();
		Assert.Throws<System.IndexOutOfRangeException>(() => column[0]);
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
