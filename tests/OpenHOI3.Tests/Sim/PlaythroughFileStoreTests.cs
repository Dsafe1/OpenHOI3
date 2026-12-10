using System;
using System.IO;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The record in a file of its game's own (<see cref="CPlaythroughFileStore"/>; <c>playthrough.md</c>, section 4.3): its
/// rows and answers those of the record in memory, through chunks given back and taken again; nothing left behind once it
/// is let go; and the sweep of a start deleting a store's file no game holds and passing by one held.
/// </summary>
public class PlaythroughFileStoreTests : IDisposable
{
	private readonly string _folder = Path.Combine(Path.GetTempPath(), "openhoi3-store-test-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_folder))
		{
			Directory.Delete(_folder, recursive: true);
		}
	}

	[Fact]
	public void A_table_in_a_file_holds_and_answers_what_one_in_memory_does()
	{
		using var store = new CPlaythroughFileStore(_folder);
		var inFile = new CPlaythroughTable("unit_moved", "*unit province", store);
		var inMemory = new CPlaythroughTable("unit_moved", "*unit province");
		Assert.Null(store.FilePath);
		var random = new Random(3);
		for (int row = 0; row < 3 * CPlaythroughColumn.ChunkRows + 17; row++)
		{
			int unit = random.Next(1, 500), province = random.Next(1, 10_000);
			inFile.Add(row / 5, unit, province);
			inMemory.Add(row / 5, unit, province);
		}
		Assert.NotNull(store.FilePath);
		Assert.Equal(CPlaythroughFileStore.PieceBytes, store.FileBytes);
		for (int row = 0; row < inMemory.Count; row++)
		{
			Assert.Equal(inMemory[row, 1], inFile[row, 1]);
		}
		for (int unit = 0; unit < 500; unit += 7)
		{
			Assert.Equal(inMemory.Where(0, unit, 100, 2_000), inFile.Where(0, unit, 100, 2_000));
		}
		// Cleared and filled again: the chunks given back are taken again, the file no larger.
		inFile.Clear();
		for (int row = 0; row < 2 * CPlaythroughColumn.ChunkRows; row++)
		{
			inFile.Add(row, row % 3 + 1, row);
		}
		Assert.Equal(CPlaythroughFileStore.PieceBytes, store.FileBytes);
		Assert.Equal(3 * (CPlaythroughColumn.ChunkRows / 3) + 1, inFile.Where(0, 2)[CPlaythroughColumn.ChunkRows / 3]);
	}

	[Fact]
	public void A_record_let_go_leaves_no_file_and_its_columns_no_rows()
	{
		var record = new CPlaythrough(new CPlaythroughFileStore(_folder));
		CPlaythroughTable table = record.TableNamed("unit_moved")!;
		table.Add(5, 1, 2);
		Assert.NotNull(record.Store.FilePath);
		record.Dispose();
		Assert.False(File.Exists(record.Store.FilePath));
		Assert.Empty(Directory.GetFiles(_folder));
		Assert.Equal(0, table.Count);
		Assert.Throws<IndexOutOfRangeException>(() => table.Hours[0]);
	}

	[Fact]
	public void A_record_held_by_a_reader_is_let_go_as_the_reader_ends()
	{
		var record = new CPlaythrough();
		CPlaythroughTable table = record.TableNamed("unit_moved")!;
		table.Add(5, 1, 2);
		IDisposable lease = record.Lease();
		record.Dispose();
		Assert.Equal(1, table.Count);
		lease.Dispose();
		Assert.Equal(0, table.Count);
	}

	[Fact]
	public void The_sweep_deletes_a_store_no_game_holds_and_passes_one_held_by()
	{
		Directory.CreateDirectory(_folder);
		string left = Path.Combine(_folder, CPlaythroughFileStore.Prefix + "1-left" + CPlaythroughFileStore.Suffix);
		string held = Path.Combine(_folder, CPlaythroughFileStore.Prefix + "2-held" + CPlaythroughFileStore.Suffix);
		string other = Path.Combine(_folder, "notes.txt");
		File.WriteAllText(left, "x");
		File.WriteAllText(other, "x");
		using (new FileStream(held, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
		{
			Assert.Equal(1, CPlaythroughStoreFolder.Sweep(_folder));
			Assert.False(File.Exists(left));
			Assert.True(File.Exists(held));
			Assert.True(File.Exists(other));
		}
	}
}
