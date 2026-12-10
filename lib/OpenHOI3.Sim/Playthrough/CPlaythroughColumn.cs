using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// One column of a history table: a growable run of 32-bit numbers, four bytes a row - the history holds millions of rows
/// by a long game's end, so a row is never an object of its own (<c>docs/mechanics/playthrough.md</c>, section 4). Held in
/// chunks of <see cref="ChunkRows"/> rows, every one but the last whole, in its record's store - memory, or the game's
/// file (section 4.3) - each at an address that does not move while the column holds it, so that a column grows by a
/// chunk at a time and is never copied whole.
/// </summary>
public sealed unsafe class CPlaythroughColumn
{
	/// <summary>A chunk's rows, as a power of two: a row's chunk is its number shifted down so far.</summary>
	public const int ChunkShift = 14;

	/// <summary>The rows of a chunk: 16,384, 64 KB.</summary>
	public const int ChunkRows = 1 << ChunkShift;

	private const int ChunkMask = ChunkRows - 1;

	/// <summary>The room of a column's first chunk in memory, which doubles up to a whole one.</summary>
	private const int FirstRoom = 16;

	private readonly CPlaythroughStore _store;

	/// <summary>Each chunk's address.</summary>
	private nint[] _chunks = Array.Empty<nint>();

	/// <summary>In memory, each chunk's array, which keeps it.</summary>
	private int[]?[] _arrays = Array.Empty<int[]?>();

	private int _chunkCount;

	/// <summary>The rows the chunks hold: whole chunks, and the last one's room.</summary>
	private int _room;

	/// <param name="store">Where its chunks are: memory where none is given.</param>
	public CPlaythroughColumn(CPlaythroughStore? store = null)
	{
		_store = store ?? CPlaythroughMemoryStore.Shared;
	}

	/// <summary>Where its chunks are.</summary>
	public CPlaythroughStore Store => _store;

	public int Count { get; private set; }

	/// <summary>A row's figure; a row past the last one is none, as a column let go has none.</summary>
	public int this[int row]
	{
		// Asked hundreds of millions of times by a page made cold: kept small enough to be inlined, its throw out of line,
		// and the chunk's address read with no second check - a row under the count is in a chunk the column holds.
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if ((uint)row >= (uint)Count)
			{
				Outside();
			}
			return ((int*)Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_chunks), row >> ChunkShift))[row & ChunkMask];
		}
	}

	[DoesNotReturn]
	private static void Outside() => throw new IndexOutOfRangeException();

	public void Add(int value)
	{
		int row = Count;
		if (row == _room)
		{
			MakeRoom(row + 1, exact: false);
		}
		((int*)_chunks[row >> ChunkShift])[row & ChunkMask] = value;
		Count = row + 1;
	}

	/// <summary>
	/// Room for at least so many rows, made at once: a save's rows are counted before they are read (<c>playthrough.md</c>,
	/// section 4.1). In memory the last chunk is made to hold exactly what is asked; in a file every chunk is whole.
	/// </summary>
	public void Reserve(int rows) => MakeRoom(rows, exact: true);

	/// <summary>The column made so many rows long, the rows added not yet set: an index's rows, laid down by <see cref="Set"/>.</summary>
	internal void Extend(int rows)
	{
		MakeRoom(rows, exact: true);
		Count = Math.Max(Count, rows);
	}

	/// <summary>A row's figure set where the column is already long enough.</summary>
	internal void Set(int row, int value)
	{
		if ((uint)row >= (uint)Count)
		{
			throw new IndexOutOfRangeException();
		}
		((int*)_chunks[row >> ChunkShift])[row & ChunkMask] = value;
	}

	/// <summary>The rows from so many on taken off again: a year's block found damaged as it is read adds nothing.</summary>
	public void Truncate(int rows)
	{
		if (rows < Count)
		{
			Count = Math.Max(0, rows);
		}
	}

	/// <summary>
	/// The room past the last row given back, once a save's rows are read in (<c>playthrough.md</c>, section 4): the
	/// chunks past it to the store, and in memory the last one cut to hold its rows exactly. An empty column keeps its room.
	/// </summary>
	public void TrimExcess()
	{
		if (Count == 0)
		{
			return;
		}
		int needed = (Count + ChunkMask) >> ChunkShift;
		while (_chunkCount > needed)
		{
			GiveLast();
		}
		int lastRows = Count - (needed - 1) * ChunkRows;
		int lastRoom = _room - (needed - 1) * ChunkRows;
		if (_store.SmallChunks && lastRows < lastRoom)
		{
			Replace(needed - 1, lastRows);
		}
		_room = (needed - 1) * ChunkRows + (_store.SmallChunks ? lastRows : ChunkRows);
	}

	/// <summary>Every row forgotten and every chunk given back to the store.</summary>
	public void Clear()
	{
		while (_chunkCount > 0)
		{
			GiveLast();
		}
		_chunks = Array.Empty<nint>();
		_arrays = Array.Empty<int[]?>();
		_room = 0;
		Count = 0;
	}

	/// <summary>What the column holds, in memory or in the file: its chunks, filled or not.</summary>
	public long MemoryBytes => 4L * _room;

	/// <summary>Room made up to <paramref name="rows"/>: the last chunk grown where it is not whole, then whole chunks added.</summary>
	private void MakeRoom(int rows, bool exact)
	{
		while (_room < rows)
		{
			int lastRoom = _chunkCount == 0 ? ChunkRows : _room - (_chunkCount - 1) * ChunkRows;
			int wanted = rows - (_chunkCount == 0 ? 0 : (_chunkCount - 1) * ChunkRows);
			if (lastRoom < ChunkRows)
			{
				// In memory: the last chunk grows, doubling, or to what is asked at once.
				int grown = Math.Min(ChunkRows, exact ? wanted : Math.Max(wanted, 2 * lastRoom));
				Replace(_chunkCount - 1, grown);
				_room = (_chunkCount - 1) * ChunkRows + grown;
				continue;
			}
			// A chunk added: whole, but a column's first in memory, which starts small - and the last of what is asked
			// at once, which is exactly what is left.
			int left = rows - _room;
			int room = !_store.SmallChunks ? ChunkRows
				: exact ? Math.Min(ChunkRows, left)
				: _chunkCount == 0 ? Math.Min(ChunkRows, Math.Max(FirstRoom, left))
				: ChunkRows;
			if (_chunkCount == _chunks.Length)
			{
				int length = Math.Max(4, 2 * _chunks.Length);
				Array.Resize(ref _chunks, length);
				Array.Resize(ref _arrays, length);
			}
			_chunks[_chunkCount] = _store.Take(room, out _arrays[_chunkCount]);
			_chunkCount++;
			_room += room;
		}
	}

	/// <summary>In memory, a chunk made anew with another room, the rows it holds copied over.</summary>
	private void Replace(int chunk, int room)
	{
		int rows = Math.Clamp(Count - chunk * ChunkRows, 0, room);
		nint grown = _store.Take(room, out int[]? array);
		new ReadOnlySpan<int>((int*)_chunks[chunk], rows).CopyTo(new Span<int>((int*)grown, rows));
		_store.Give(_chunks[chunk]);
		_chunks[chunk] = grown;
		_arrays[chunk] = array;
	}

	private void GiveLast()
	{
		_chunkCount--;
		_store.Give(_chunks[_chunkCount]);
		_chunks[_chunkCount] = 0;
		_arrays[_chunkCount] = null;
		_room = _chunkCount == 0 ? 0 : _chunkCount * ChunkRows;
	}
}
