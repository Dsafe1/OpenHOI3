using System;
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
	/// block is of another version, more columns than the table, or not whole, or its hours are out of order - one before
	/// the row above it, or the first before the table's last row. A block of fewer columns - an older save's,
	/// written before columns were added at the table's end - is read with nought in the columns it lacks.
	/// </summary>
	public static bool Unpack(byte[] block, CPlaythroughTable table, CPlaythroughTexts texts) =>
		Unpack(block, block.Length, table, texts, null);

	/// <summary>
	/// The same of the first <paramref name="length"/> bytes of <paramref name="block"/>, inflated into a buffer kept for
	/// the next (<paramref name="buffer"/>, or one of its own) and read from there straight into the table's columns -
	/// no row an array, no year's figures held twice (<c>playthrough.md</c>, section 4).
	/// </summary>
	public static bool Unpack(byte[] block, int length, CPlaythroughTable table, CPlaythroughTexts texts, CPlaythroughBlockBuffer? buffer)
	{
		if (table.IsCut)
		{
			throw new InvalidOperationException($"{table.Name}: a table cut at an hour is read only");
		}
		if (length == 0 || block[0] != Version)
		{
			return false;
		}
		buffer ??= new CPlaythroughBlockBuffer();
		int plainLength;
		try
		{
			plainLength = Inflate(block, length, buffer);
		}
		catch (InvalidDataException)
		{
			return false;
		}
		int before = table.Count;
		// The rows' indexes are left behind, to be packed in one go when they are next asked for (playthrough.md, section 4.2).
		if (Read(buffer.Plain.AsSpan(0, plainLength), table, texts))
		{
			return true;
		}
		table.Truncate(before);
		return false;
	}

	/// <summary>A block's plain form, inflated into the buffer's room, grown where it is not enough: its length.</summary>
	private static int Inflate(byte[] block, int length, CPlaythroughBlockBuffer buffer)
	{
		using var deflate = new DeflateStream(new MemoryStream(block, 1, length - 1, writable: false), CompressionMode.Decompress);
		byte[] plain = buffer.Room(Math.Max(4096, 4 * length));
		int filled = 0;
		while (true)
		{
			if (filled == plain.Length)
			{
				plain = buffer.Room(2 * plain.Length, filled);
			}
			int read = deflate.Read(plain, filled, plain.Length - filled);
			if (read == 0)
			{
				return filled;
			}
			filled += read;
		}
	}

	/// <summary>A block's plain form read into the end of a table's columns; false where it is damaged, the rows read left for the caller to take off.</summary>
	private static bool Read(ReadOnlySpan<byte> plain, CPlaythroughTable table, CPlaythroughTexts texts)
	{
		int at = 0;
		// Every count is held to what the bytes left can hold - a row a byte at least for its hour and each column, a text
		// or a letter a byte each - so that a damaged one leaves the year out rather than asking for more than there is.
		if (!Number(plain, ref at, out long rowCount) || !Number(plain, ref at, out long columnCount))
		{
			return false;
		}
		// Fewer columns than the table has is an older save's block, written before columns were added at the table's
		// end: its rows are read with nought in those (playthrough.md, section 5). More is a newer engine's, not read.
		if (columnCount > table.Columns.Length || columnCount < 1 || rowCount < 0 || rowCount > (plain.Length - at) / (columnCount + 1))
		{
			return false;
		}
		int rows = (int)rowCount, columns = (int)columnCount;
		if (!Number(plain, ref at, out long textCount) || textCount < 0 || textCount > plain.Length - at)
		{
			return false;
		}
		var numbers = new int[textCount + 1];
		for (int i = 1; i < numbers.Length; i++)
		{
			if (!Number(plain, ref at, out long length) || length < 0 || length > plain.Length - at)
			{
				return false;
			}
			numbers[i] = texts.Of(Encoding.Latin1.GetString(plain.Slice(at, (int)length)));
			at += (int)length;
		}
		// The hours in order, as they were written - none before the one above it, the first none before the table's
		// last row - and none past what a column holds: the search by hour (FirstAtOrAfter) asks them sorted.
		int first = table.Count;
		table.Reserve(rows);
		CPlaythroughColumn hours = table.Hours;
		long hour = 0;
		for (int row = 0; row < rows; row++)
		{
			if (!Number(plain, ref at, out long step) || step < 0 || step > int.MaxValue - hour)
			{
				return false;
			}
			hour += step;
			hours.Add((int)hour);
		}
		if (rows > 0 && first > 0 && hours[first] < hours[first - 1])
		{
			return false;
		}
		for (int column = 0; column < table.Columns.Length; column++)
		{
			CPlaythroughColumn values = table.ColumnAt(column);
			if (column >= columns)
			{
				for (int row = 0; row < rows; row++)
				{
					values.Add(0);
				}
				continue;
			}
			bool isText = table.IsText[column];
			for (int row = 0; row < rows; row++)
			{
				if (!Number(plain, ref at, out long figure) || figure is < int.MinValue or > int.MaxValue
					|| (isText && (figure < 0 || figure >= numbers.Length)))
				{
					return false;
				}
				values.Add(isText && figure != 0 ? numbers[figure] : (int)figure);
			}
		}
		return true;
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

	/// <summary>A zigzag varint at <paramref name="at"/>, moved past it; false where the bytes end first.</summary>
	private static bool Number(ReadOnlySpan<byte> plain, ref int at, out long value)
	{
		ulong bits = 0;
		for (int shift = 0; ; shift += 7)
		{
			if (at >= plain.Length)
			{
				value = 0;
				return false;
			}
			int next = plain[at++];
			bits |= (ulong)(next & 0x7F) << shift;
			if ((next & 0x80) == 0)
			{
				break;
			}
		}
		value = (long)(bits >> 1) ^ -(long)(bits & 1);
		return true;
	}
}
