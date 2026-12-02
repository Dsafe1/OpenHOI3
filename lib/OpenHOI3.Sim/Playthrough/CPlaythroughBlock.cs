using System.IO;
using System.IO.Compression;
using System.Text;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// A year's rows of one history table packed for the save, as the battle record packs a year (<c>CCombatReportBlock</c>;
/// <c>docs/mechanics/playthrough.md</c>, section 5): a format byte, then deflated at the smallest size - the number of rows and
/// of columns, the block's own list of texts (each its length and Latin-1 bytes, in the order first met), then column by
/// column the hours as differences from the row before, every other figure as it is and a text as its 1-based place in the
/// block's list - each number a zigzag varint, its sign in its lowest bit and seven bits to a byte.
/// </summary>
public static class CPlaythroughBlock
{
	public const byte Version = 1;

	/// <summary>The rows from <paramref name="first"/> up to <paramref name="end"/> (excluded) of a table, packed.</summary>
	public static byte[] Pack(CPlaythroughTable table, int first, int end, CPlaythroughTexts texts)
	{
		int columns = table.Columns.Length;
		var places = new System.Collections.Generic.Dictionary<int, int>();
		var order = new System.Collections.Generic.List<int>();
		for (int column = 0; column < columns; column++)
		{
			if (!table.IsText[column])
			{
				continue;
			}
			for (int row = first; row < end; row++)
			{
				int number = table[row, column];
				if (number != 0 && !places.ContainsKey(number))
				{
					order.Add(number);
					places[number] = order.Count;
				}
			}
		}

		using var plain = new MemoryStream();
		WriteNumber(plain, end - first);
		WriteNumber(plain, columns);
		WriteNumber(plain, order.Count);
		foreach (int number in order)
		{
			byte[] bytes = Encoding.Latin1.GetBytes(texts.Text(number));
			WriteNumber(plain, bytes.Length);
			plain.Write(bytes);
		}
		long previous = 0;
		for (int row = first; row < end; row++)
		{
			WriteNumber(plain, table.Hours[row] - previous);
			previous = table.Hours[row];
		}
		for (int column = 0; column < columns; column++)
		{
			for (int row = first; row < end; row++)
			{
				int figure = table[row, column];
				WriteNumber(plain, table.IsText[column] && figure != 0 ? places[figure] : figure);
			}
		}

		using var packed = new MemoryStream();
		packed.WriteByte(Version);
		using (var deflate = new DeflateStream(packed, CompressionLevel.SmallestSize, leaveOpen: true))
		{
			plain.Position = 0;
			plain.CopyTo(deflate);
		}
		return packed.ToArray();
	}

	/// <summary>
	/// A packed block's rows added to the end of a table, its texts made the table's; false, adding nothing, where the
	/// block is of another version, more columns than the table, or not whole. A block of fewer columns - an older save's,
	/// written before columns were added at the table's end - is read with nought in the columns it lacks.
	/// </summary>
	public static bool Unpack(byte[] block, CPlaythroughTable table, CPlaythroughTexts texts)
	{
		if (block.Length == 0 || block[0] != Version)
		{
			return false;
		}
		try
		{
			using var deflate = new DeflateStream(new MemoryStream(block, 1, block.Length - 1), CompressionMode.Decompress);
			using var plain = new MemoryStream();
			deflate.CopyTo(plain);
			plain.Position = 0;
			int rows = (int)ReadNumber(plain);
			int columns = (int)ReadNumber(plain);
			// Fewer columns than the table has is an older save's block, written before columns were added at the table's
			// end: its rows are read with nought in those (playthrough.md, section 5). More is a newer engine's, not read.
			if (columns > table.Columns.Length || columns < 1 || rows < 0)
			{
				return false;
			}
			var numbers = new int[(int)ReadNumber(plain) + 1];
			for (int i = 1; i < numbers.Length; i++)
			{
				var bytes = new byte[(int)ReadNumber(plain)];
				plain.ReadExactly(bytes);
				numbers[i] = texts.Of(Encoding.Latin1.GetString(bytes));
			}
			var hours = new long[rows];
			long hour = 0;
			for (int row = 0; row < rows; row++)
			{
				hour += ReadNumber(plain);
				hours[row] = hour;
			}
			var figures = new int[columns][];
			for (int column = 0; column < columns; column++)
			{
				figures[column] = new int[rows];
				for (int row = 0; row < rows; row++)
				{
					int figure = (int)ReadNumber(plain);
					figures[column][row] = table.IsText[column] && figure != 0 ? numbers[figure] : figure;
				}
			}
			for (int row = 0; row < rows; row++)
			{
				var figuresOfRow = new int[table.Columns.Length];
				for (int column = 0; column < columns; column++)
				{
					figuresOfRow[column] = figures[column][row];
				}
				table.Add(hours[row], figuresOfRow);
			}
			return true;
		}
		catch (System.Exception failed) when (failed is InvalidDataException or EndOfStreamException or System.IndexOutOfRangeException)
		{
			return false;
		}
	}

	private static void WriteNumber(Stream stream, long value)
	{
		ulong bits = (ulong)((value << 1) ^ (value >> 63));
		while (bits >= 0x80)
		{
			stream.WriteByte((byte)(bits | 0x80));
			bits >>= 7;
		}
		stream.WriteByte((byte)bits);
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
