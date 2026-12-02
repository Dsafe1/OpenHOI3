using System.IO;
using System.IO.Compression;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A damaged year's block of the playthrough record (<c>docs/mechanics/playthrough.md</c>, section 5): a count larger
/// than its bytes can hold - rows, texts, a text's letters - or a figure past what a column holds leaves the year out,
/// adding nothing, rather than asking for an array it cannot have or throwing out of the load.
/// </summary>
public class PlaythroughBlockDamageTests
{
	private static void Number(Stream stream, long value)
	{
		ulong bits = (ulong)((value << 1) ^ (value >> 63));
		while (bits >= 0x80)
		{
			stream.WriteByte((byte)(bits | 0x80));
			bits >>= 7;
		}
		stream.WriteByte((byte)bits);
	}

	/// <summary>A block of the given plain numbers, packed as the record packs one: its version, then deflated.</summary>
	private static byte[] Block(params long[] numbers)
	{
		using var plain = new MemoryStream();
		foreach (long number in numbers)
		{
			Number(plain, number);
		}
		using var packed = new MemoryStream();
		packed.WriteByte(CPlaythroughBlock.Version);
		using (var deflate = new DeflateStream(packed, CompressionLevel.Fastest, leaveOpen: true))
		{
			plain.Position = 0;
			plain.CopyTo(deflate);
		}
		return packed.ToArray();
	}

	private static CPlaythroughTable Table() => new("unit_created", "*unit *$owner");

	[Fact]
	public void A_whole_block_written_by_hand_reads()
	{
		var texts = new CPlaythroughTexts();
		CPlaythroughTable table = Table();
		// One row, two columns, no texts; hour 5, unit 7, no owner.
		Assert.True(CPlaythroughBlock.Unpack(Block(1, 2, 0, 5, 7, 0), table, texts));
		Assert.Equal((5L, 7), ((long)table.Hours[0], table[0, 0]));
	}

	[Theory]
	// Rows: past an int, negative, and more than the bytes left.
	[InlineData(new long[] { 5_000_000_000, 2, 0, 5, 7, 0 })]
	[InlineData(new long[] { -3, 2, 0, 5, 7, 0 })]
	[InlineData(new long[] { 400_000_000, 2, 0, 5, 7, 0 })]
	// Texts: past an int, negative, more than the bytes left; a text's length the same.
	[InlineData(new long[] { 1, 2, int.MaxValue, 5, 7, 0 })]
	[InlineData(new long[] { 1, 2, -2, 5, 7, 0 })]
	[InlineData(new long[] { 1, 2, 1, 1_000_000_000, 65, 5, 7, 1 })]
	[InlineData(new long[] { 1, 2, 1, -1, 65, 5, 7, 1 })]
	// A figure past an int, and a text's place past the block's list or below it.
	[InlineData(new long[] { 1, 2, 0, 5, 5_000_000_000, 0 })]
	[InlineData(new long[] { 1, 2, 0, 5, 7, 3 })]
	[InlineData(new long[] { 1, 2, 0, 5, 7, -1 })]
	// Columns past an int.
	[InlineData(new long[] { 1, 5_000_000_000, 0, 5, 7, 0 })]
	public void A_damaged_count_or_figure_leaves_the_year_out_and_adds_nothing(long[] numbers)
	{
		var texts = new CPlaythroughTexts();
		CPlaythroughTable table = Table();
		Assert.False(CPlaythroughBlock.Unpack(Block(numbers), table, texts));
		Assert.Equal(0, table.Count);
	}
}
