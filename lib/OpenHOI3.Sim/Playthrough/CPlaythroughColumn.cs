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

	public void Add(int value)
	{
		if (Count == _values.Length)
		{
			Array.Resize(ref _values, _values.Length * 2);
		}
		_values[Count++] = value;
	}

	public void Clear()
	{
		_values = new int[_capacity];
		Count = 0;
	}

	/// <summary>What the column holds in memory: its array, filled or not.</summary>
	public long MemoryBytes => 4L * _values.Length;
}
