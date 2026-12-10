using System;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// One type of history event (<c>docs/mechanics/playthrough.md</c>, section 3): its name, its columns after the hour, which of
/// them are texts (numbers of <see cref="CPlaythroughTexts"/>) and which are indexed, and its rows - each the hour it was
/// recorded at and its figures, in the order they were recorded, so in time order. An indexed column keeps, for each value,
/// the rows holding it, so that "the rows of unit 1234" is a lookup and never a scan.
/// </summary>
public sealed class CPlaythroughTable
{
	/// <summary>The table's name, which is its key in the save and in a mod's questions.</summary>
	public string Name { get; }

	/// <summary>The columns after the hour.</summary>
	public string[] Columns { get; }

	/// <summary>Whether each column is a text.</summary>
	public bool[] IsText { get; }

	/// <summary>Whether each column is indexed.</summary>
	public bool[] IsIndexed { get; }

	/// <summary>Each row's hour since the calendar's start (<see cref="CGameState.TotalHours"/>).</summary>
	public CPlaythroughColumn Hours { get; } = new();

	private readonly CPlaythroughColumn[] _columns;
	private readonly Dictionary<int, CPlaythroughColumn>?[] _indexes;

	/// <param name="name">The table's name.</param>
	/// <param name="columns">The columns after the hour, apart by spaces: a name, after <c>$</c> where it is a text and
	/// <c>*</c> where it is indexed - <c>"*unit *$owner province"</c>.</param>
	public CPlaythroughTable(string name, string columns)
	{
		Name = name;
		string[] parts = columns.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		Columns = new string[parts.Length];
		IsText = new bool[parts.Length];
		IsIndexed = new bool[parts.Length];
		_columns = new CPlaythroughColumn[parts.Length];
		_indexes = new Dictionary<int, CPlaythroughColumn>?[parts.Length];
		for (int i = 0; i < parts.Length; i++)
		{
			string part = parts[i];
			IsIndexed[i] = part.Contains('*');
			IsText[i] = part.Contains('$');
			Columns[i] = part.TrimStart('*', '$');
			_columns[i] = new CPlaythroughColumn();
			_indexes[i] = IsIndexed[i] ? new Dictionary<int, CPlaythroughColumn>() : null;
		}
	}

	public int Count => _cut >= 0 ? _cut : Hours.Count;

	/// <summary>The place of a column by its name, or -1.</summary>
	public int ColumnOf(string name) => Array.IndexOf(Columns, name);

	/// <summary>A row's figure in a column.</summary>
	public int this[int row, int column] => _columns[column][row];

	/// <summary>
	/// A row recorded at an hour: one figure for each column, in order - or for the first columns, the rest nought, as an
	/// older save's row is read where columns were added at the table's end (<c>playthrough.md</c>, section 5).
	/// </summary>
	public void Add(long hour, params int[] figures)
	{
		if (_cut >= 0)
		{
			throw new InvalidOperationException($"{Name}: a table cut at an hour is read only");
		}
		if (figures.Length > Columns.Length)
		{
			throw new ArgumentException($"{Name}: {figures.Length} figures for {Columns.Length} columns");
		}
		if (figures.Length < Columns.Length)
		{
			Array.Resize(ref figures, Columns.Length);
		}
		int row = Hours.Count;
		Hours.Add((int)hour);
		for (int column = 0; column < figures.Length; column++)
		{
			_columns[column].Add(figures[column]);
		}
		Indexed(row);
	}

	/// <summary>A column itself, for a year's block read straight into it (<see cref="CPlaythroughBlock"/>).</summary>
	internal CPlaythroughColumn ColumnAt(int column) => _columns[column];

	/// <summary>Whether this is a table cut at an hour (<see cref="Upto"/>), which is read only.</summary>
	internal bool IsCut => _cut >= 0;

	/// <summary>Room made at once for so many rows more: a save's are counted before they are read (<c>playthrough.md</c>, section 4).</summary>
	public void Reserve(int rows)
	{
		if (_cut >= 0 || rows <= 0)
		{
			return;
		}
		Hours.Reserve(Hours.Count + rows);
		foreach (CPlaythroughColumn column in _columns)
		{
			column.Reserve(column.Count + rows);
		}
	}

	/// <summary>The rows from so many on taken off the columns: a block read straight into them, found damaged, adds nothing.</summary>
	internal void Truncate(int rows)
	{
		Hours.Truncate(rows);
		foreach (CPlaythroughColumn column in _columns)
		{
			column.Truncate(rows);
		}
	}

	/// <summary>The rows from <paramref name="first"/> on, in the columns already, added to the indexes.</summary>
	internal void Indexed(int first)
	{
		for (int column = 0; column < _columns.Length; column++)
		{
			if (_indexes[column] is not { } index)
			{
				continue;
			}
			CPlaythroughColumn values = _columns[column];
			for (int row = first; row < values.Count; row++)
			{
				int figure = values[row];
				if (figure == 0)
				{
					continue;
				}
				if (!index.TryGetValue(figure, out CPlaythroughColumn? rows))
				{
					rows = new CPlaythroughColumn(4);
					index[figure] = rows;
				}
				rows.Add(row);
			}
		}
	}

	/// <summary>The first row recorded at or after an hour, or <see cref="Count"/>: the rows are in time order.</summary>
	public int FirstAtOrAfter(long hour)
	{
		int low = 0;
		int high = Count;
		while (low < high)
		{
			int middle = (low + high) >>> 1;
			if (Hours[middle] < hour)
			{
				low = middle + 1;
			}
			else
			{
				high = middle;
			}
		}
		return low;
	}

	/// <summary>
	/// The rows whose column holds a value, recorded from one hour up to another (excluded), in order: through the
	/// column's index where it has one, else by reading the rows of those hours.
	/// </summary>
	public List<int> Where(int column, int value, long fromHour = 0, long toHour = long.MaxValue)
	{
		var found = new List<int>();
		if (_indexes[column] is { } index)
		{
			if (!index.TryGetValue(value, out CPlaythroughColumn? rows))
			{
				return found;
			}
			for (int i = 0; i < rows.Count; i++)
			{
				int row = rows[i];
				if (row >= Count)
				{
					break;
				}
				long hour = Hours[row];
				if (hour >= toHour)
				{
					break;
				}
				if (hour >= fromHour)
				{
					found.Add(row);
				}
			}
			return found;
		}
		for (int row = FirstAtOrAfter(fromHour); row < Count && Hours[row] < toHour; row++)
		{
			if (_columns[column][row] == value)
			{
				found.Add(row);
			}
		}
		return found;
	}

	/// <summary>The rows recorded from one hour up to another (excluded): a range, as the rows are in time order.</summary>
	public (int First, int End) Between(long fromHour, long toHour)
	{
		return (FirstAtOrAfter(fromHour), FirstAtOrAfter(toHour));
	}

	public void Clear()
	{
		if (_cut >= 0)
		{
			throw new InvalidOperationException($"{Name}: a table cut at an hour is read only");
		}
		Hours.Clear();
		for (int column = 0; column < _columns.Length; column++)
		{
			_columns[column].Clear();
			_indexes[column]?.Clear();
		}
	}

	/// <summary>
	/// Every column and index list made to hold its rows exactly, the room left by their growing given back: once a save's
	/// rows are read in (<c>playthrough.md</c>, section 4). A table cut at an hour shares its columns and is left alone.
	/// </summary>
	public void TrimExcess()
	{
		if (_cut >= 0)
		{
			return;
		}
		Hours.TrimExcess();
		for (int column = 0; column < _columns.Length; column++)
		{
			_columns[column].TrimExcess();
			if (_indexes[column] is { } index)
			{
				foreach (CPlaythroughColumn rows in index.Values)
				{
					rows.TrimExcess();
				}
			}
		}
	}

	/// <summary>What the table holds in memory: its columns and its indexes.</summary>
	public long MemoryBytes()
	{
		long bytes = Hours.MemoryBytes;
		for (int column = 0; column < _columns.Length; column++)
		{
			bytes += _columns[column].MemoryBytes;
			if (_indexes[column] is { } index)
			{
				foreach (CPlaythroughColumn rows in index.Values)
				{
					bytes += rows.MemoryBytes + 48;
				}
			}
		}
		return bytes;
	}

	/// <summary>The rows a table cut at an hour shows (<see cref="Upto"/>); -1 for a table of its own, which shows all of them.</summary>
	private readonly int _cut = -1;

	private CPlaythroughTable(CPlaythroughTable whole, int rows)
	{
		Name = whole.Name;
		Columns = whole.Columns;
		IsText = whole.IsText;
		IsIndexed = whole.IsIndexed;
		Hours = whole.Hours;
		_columns = whole._columns;
		_indexes = whole._indexes;
		_cut = rows;
	}

	/// <summary>
	/// The table as it stood at an hour: a view of the rows recorded at or before it, sharing this table's columns and
	/// indexes, nothing copied - for the Wiki's pages as of a past day (<c>docs/mechanics/wiki.md</c>). Read only; it does
	/// not follow rows added to the table after it was made beyond those it showed.
	/// </summary>
	public CPlaythroughTable Upto(long hour) => new(this, FirstAtOrAfter(hour + 1));
}
