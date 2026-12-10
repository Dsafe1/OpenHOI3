using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// An indexed column's index (<c>docs/mechanics/playthrough.md</c>, section 4): for each value but nought, the rows holding
/// it, in row order. Packed, not a list a value - the record of a long game has millions of values, a million of them
/// in a single row each - as three columns: the values sorted, where each one's rows begin, and every row, the rows of one
/// value together. The rows recorded since it was packed are kept beside it, a value's first row held in place and only
/// its further ones in an array, until they are many enough - an eighth of the packed - to be packed in with the rest.
/// Rows read from a save are indexed in one go, the first time the index is asked for after them.
/// </summary>
public sealed class CPlaythroughIndex
{
	/// <summary>The rows kept beside the packed ones before they are packed in, at the fewest.</summary>
	public const int LateRows = 1 << 16;

	/// <summary>The column indexed.</summary>
	private readonly CPlaythroughColumn _values;

	/// <summary>The packed rows, those before <see cref="_packedTo"/>: the values, where each one's begin, and the rows.</summary>
	private readonly CPlaythroughColumn _keys, _starts, _rows;

	/// <summary>The slots a value's place among the packed is found by (<see cref="Slotted"/>).</summary>
	private readonly CPlaythroughColumn _slots;
	private int _packedTo;

	/// <summary>The rows from <see cref="_packedTo"/> up to <see cref="_indexedTo"/>, by value.</summary>
	private readonly Dictionary<int, CLate> _late = new();
	private int _lateRows;
	private int _indexedTo;

	/// <summary>A value's rows since the index was packed: its first, and from the second on in an array.</summary>
	private struct CLate
	{
		public int First;
		public int Count;
		public int[]? More;
	}

	/// <param name="values">The column indexed, whose store the index's own columns are kept in.</param>
	public CPlaythroughIndex(CPlaythroughColumn values)
	{
		_values = values;
		_keys = new CPlaythroughColumn(values.Store);
		_starts = new CPlaythroughColumn(values.Store);
		_rows = new CPlaythroughColumn(values.Store);
		_slots = new CPlaythroughColumn(values.Store);
	}

	/// <summary>
	/// The rows of the column up to <paramref name="count"/> indexed: those since the last one added beside the packed, or
	/// - where that makes the rows beside more than an eighth of the packed, as a save's years read in do - every row
	/// packed again from the column.
	/// </summary>
	public void Catch(int count)
	{
		if (count <= _indexedTo)
		{
			return;
		}
		if (_lateRows + (count - _indexedTo) > Math.Max(LateRows, _rows.Count / 8))
		{
			Pack(count);
			return;
		}
		for (int row = _indexedTo; row < count; row++)
		{
			int value = _values[row];
			if (value == 0)
			{
				continue;
			}
			ref CLate late = ref CollectionsMarshal.GetValueRefOrAddDefault(_late, value, out bool known);
			if (!known)
			{
				late.First = row;
			}
			else
			{
				int at = late.Count - 1;
				if (late.More is null || at == late.More.Length)
				{
					Array.Resize(ref late.More, Math.Max(2, 2 * at));
				}
				late.More[at] = row;
			}
			late.Count++;
			_lateRows++;
		}
		_indexedTo = count;
	}

	/// <summary>
	/// The rows of a value, among the first <paramref name="count"/>, recorded from one hour up to another (excluded), added
	/// to <paramref name="found"/> in order: walked from the first at or after the first hour - found by halving, the rows
	/// being in time order - to the first at the last hour or past the count.
	/// </summary>
	public void Rows(int value, CPlaythroughColumn hours, int count, long fromHour, long toHour, List<int> found)
	{
		Catch(hours.Count);
		if (value == 0)
		{
			// Nought is never indexed: no rows, as the lists a value held never held it.
			return;
		}
		int place = Place(value);
		if (place >= 0)
		{
			int start = _starts[place], end = _starts[place + 1];
			if (fromHour > 0)
			{
				int low = start, high = end;
				while (low < high)
				{
					int middle = (low + high) >>> 1;
					if (hours[_rows[middle]] < fromHour)
					{
						low = middle + 1;
					}
					else
					{
						high = middle;
					}
				}
				start = low;
			}
			for (int i = start; i < end; i++)
			{
				int row = _rows[i];
				if (row >= count || hours[row] >= toHour)
				{
					return;
				}
				found.Add(row);
			}
		}
		if (_late.TryGetValue(value, out CLate late))
		{
			for (int i = 0; i < late.Count; i++)
			{
				int row = i == 0 ? late.First : late.More![i - 1];
				if (row >= count)
				{
					return;
				}
				long hour = hours[row];
				if (hour >= toHour)
				{
					return;
				}
				if (hour >= fromHour)
				{
					found.Add(row);
				}
			}
		}
	}

	/// <summary>A value's place among the packed, found by halving, or -1.</summary>
	private int Place(int value)
	{
		if (_slots.Count == 0)
		{
			return -1;
		}
		int mask = _slots.Count - 1;
		for (int slot = Slot(value, mask); ; slot = (slot + 1) & mask)
		{
			int held = _slots[slot];
			if (held == 0)
			{
				return -1;
			}
			if (_keys[held - 1] == value)
			{
				return held - 1;
			}
		}
	}

	/// <summary>A value's first slot among <paramref name="mask"/> + 1: its bits mixed, so that numbers in a row spread.</summary>
	private static int Slot(int value, int mask) => (int)(((uint)value * 0x9E3779B1u) >> 7) & mask;

	/// <summary>
	/// The slots each value's place is found by, a power of two of them at least twice the values: in each, nought or the
	/// place plus one, a value in the first free slot from its own on - one look or two, where halving among a million
	/// values took twenty.
	/// </summary>
	private void Slotted()
	{
		_slots.Clear();
		int values = _keys.Count;
		if (values == 0)
		{
			return;
		}
		int size = 4;
		while (size < 2 * values)
		{
			size <<= 1;
		}
		_slots.Extend(size);
		for (int slot = 0; slot < size; slot++)
		{
			_slots.Set(slot, 0);
		}
		int mask = size - 1;
		for (int place = 0; place < values; place++)
		{
			int slot = Slot(_keys[place], mask);
			while (_slots[slot] != 0)
			{
				slot = (slot + 1) & mask;
			}
			_slots.Set(slot, place + 1);
		}
	}

	/// <summary>
	/// Every row of the column up to <paramref name="count"/> packed: counted by value - in an array over the values' range
	/// where that is not much wider than the rows, else by a dictionary - then each value's rows laid down in row order.
	/// </summary>
	private void Pack(int count)
	{
		int min = int.MaxValue, max = int.MinValue, filled = 0;
		for (int row = 0; row < count; row++)
		{
			int value = _values[row];
			if (value != 0)
			{
				filled++;
				min = Math.Min(min, value);
				max = Math.Max(max, value);
			}
		}
		// The packed before given back first, so that the packed anew takes the same room: the file does not grow by an
		// index packed again.
		CPlaythroughColumn keys = _keys, starts = _starts, rows = _rows;
		keys.Clear();
		starts.Clear();
		rows.Clear();
		rows.Extend(filled);
		long range = filled == 0 ? 0 : (long)max - min + 1;
		if (filled > 0 && range <= 4L * filled + (1 << 20))
		{
			// Counted in place: a slot for each value of the range, its count, then where its next row goes - in an array
			// lent by the pool, as every index of the record is packed one after another as a save is read.
			int[] lent = ArrayPool<int>.Shared.Rent((int)range);
			Span<int> slots = lent.AsSpan(0, (int)range);
			slots.Clear();
			for (int row = 0; row < count; row++)
			{
				int value = _values[row];
				if (value != 0)
				{
					slots[value - min]++;
				}
			}
			int distinct = 0;
			foreach (int n in slots)
			{
				distinct += n > 0 ? 1 : 0;
			}
			keys.Reserve(distinct);
			starts.Reserve(distinct + 1);
			int at = 0;
			for (int i = 0; i < slots.Length; i++)
			{
				int n = slots[i];
				if (n > 0)
				{
					keys.Add(min + i);
					starts.Add(at);
					slots[i] = at;
					at += n;
				}
			}
			starts.Add(at);
			for (int row = 0; row < count; row++)
			{
				int value = _values[row];
				if (value != 0)
				{
					rows.Set(slots[value - min]++, row);
				}
			}
			ArrayPool<int>.Shared.Return(lent);
		}
		else if (filled > 0)
		{
			var slots = new Dictionary<int, int>();
			for (int row = 0; row < count; row++)
			{
				int value = _values[row];
				if (value != 0)
				{
					CollectionsMarshal.GetValueRefOrAddDefault(slots, value, out _)++;
				}
			}
			int[] sorted = new int[slots.Count];
			slots.Keys.CopyTo(sorted, 0);
			Array.Sort(sorted);
			keys.Reserve(sorted.Length);
			starts.Reserve(sorted.Length + 1);
			int at = 0;
			foreach (int value in sorted)
			{
				ref int slot = ref CollectionsMarshal.GetValueRefOrNullRef(slots, value);
				keys.Add(value);
				starts.Add(at);
				int n = slot;
				slot = at;
				at += n;
			}
			starts.Add(at);
			for (int row = 0; row < count; row++)
			{
				int value = _values[row];
				if (value != 0)
				{
					rows.Set(CollectionsMarshal.GetValueRefOrNullRef(slots, value)++, row);
				}
			}
		}
		else
		{
			starts.Add(0);
		}
		Slotted();
		_packedTo = count;
		_indexedTo = count;
		_late.Clear();
		_late.TrimExcess();
		_lateRows = 0;
	}

	/// <summary>Everything forgotten, as the column is cleared.</summary>
	public void Clear()
	{
		_keys.Clear();
		_starts.Clear();
		_rows.Clear();
		_slots.Clear();
		_packedTo = 0;
		_indexedTo = 0;
		_late.Clear();
		_lateRows = 0;
	}

	/// <summary>The values indexed, packed and beside.</summary>
	public int Values
	{
		get
		{
			int values = _keys.Count;
			foreach (int value in _late.Keys)
			{
				values += Place(value) < 0 ? 1 : 0;
			}
			return values;
		}
	}

	/// <summary>What the index holds in memory: its four columns, and the rows beside them with their dictionary.</summary>
	public long MemoryBytes()
	{
		long bytes = _keys.MemoryBytes + _starts.MemoryBytes + _rows.MemoryBytes + _slots.MemoryBytes;
		bytes += 28L * _late.Count;
		foreach (CLate late in _late.Values)
		{
			bytes += late.More is null ? 0 : 24 + 4L * late.More.Length;
		}
		return bytes;
	}
}
