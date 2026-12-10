using System;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// One column of a history table: a growable array of 32-bit numbers, four bytes a row - the history holds millions of
/// rows by a long game's end, so a row is never an object of its own (<c>docs/mechanics/playthrough.md</c>, section 4).
/// </summary>
public sealed class CPlaythroughColumn
{
	private readonly int _capacity;
	private int[] _values;

	/// <param name="capacity">The room it starts with: an index's list of rows starts small, there being many.</param>
	public CPlaythroughColumn(int capacity = 64)
	{
		_capacity = capacity;
		_values = new int[capacity];
	}

	public int Count { get; private set; }

	public int this[int row] => _values[row];

	/// <summary>
	/// Past this many rows a full column grows by a quarter, not double: a long game's columns hold millions, and room
	/// doubled once is megabytes never filled.
	/// </summary>
	public const int GrowsByAQuarter = 1 << 16;

	public void Add(int value)
	{
		if (Count == _values.Length)
		{
			int length = _values.Length;
			Array.Resize(ref _values, length < GrowsByAQuarter ? Math.Max(4, length * 2) : length + length / 4);
		}
		_values[Count++] = value;
	}

	/// <summary>
	/// The room left past the last row given back: a save's rows read in, the column holds them exactly (playthrough.md,
	/// section 4). An empty column keeps its room.
	/// </summary>
	public void TrimExcess()
	{
		if (Count > 0 && Count < _values.Length)
		{
			Array.Resize(ref _values, Count);
		}
	}

	/// <summary>
	/// Room for at least so many rows, made at once and exactly: a save's rows are counted before they are read
	/// (<c>playthrough.md</c>, section 4), so the column is never grown and copied as they come in.
	/// </summary>
	public void Reserve(int rows)
	{
		if (rows > _values.Length)
		{
			Array.Resize(ref _values, rows);
		}
	}

	/// <summary>The column made so many rows long, the rows added not yet set: an index's rows, laid down by <see cref="Set"/>.</summary>
	internal void Extend(int rows)
	{
		Reserve(rows);
		Count = Math.Max(Count, rows);
	}

	/// <summary>A row's figure set where the column is already long enough.</summary>
	internal void Set(int row, int value) => _values[row] = value;

	/// <summary>The rows from so many on taken off again: a year's block found damaged as it is read adds nothing.</summary>
	public void Truncate(int rows)
	{
		if (rows < Count)
		{
			Count = Math.Max(0, rows);
		}
	}

	public void Clear()
	{
		_values = new int[_capacity];
		Count = 0;
	}

	/// <summary>What the column holds in memory: its array, filled or not.</summary>
	public long MemoryBytes => 4L * _values.Length;
}
