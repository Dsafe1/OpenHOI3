using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// A byte for each pixel of the map, held in squares of <see cref="Side"/> pixels: a square that is one byte all over - the
/// open sea, the inside of a country - is held as that byte alone. A square is never written once it is held, another put in its
/// place, so that a copy (<see cref="Copy"/>) shares every square that has not changed since.
/// </summary>
public sealed class CMapTiles
{
	/// <summary>How many pixels a square is across.</summary>
	public const int Side = 64;

	private readonly byte[]?[] _tiles;
	private readonly byte[] _even;
	private readonly int _width;
	private readonly int _height;

	/// <summary>How many squares there are across the map and down it, those at its far edges reaching past it.</summary>
	public int Across { get; }
	public int Down { get; }

	public CMapTiles(int width, int height, byte even)
	{
		(_width, _height) = (width, height);
		Across = (width + Side - 1) / Side;
		Down = (height + Side - 1) / Side;
		_tiles = new byte[]?[Across * Down];
		_even = new byte[Across * Down];
		Array.Fill(_even, even);
	}

	private CMapTiles(CMapTiles other)
	{
		(Across, Down, _width, _height) = (other.Across, other.Down, other._width, other._height);
		_tiles = (byte[]?[])other._tiles.Clone();
		_even = (byte[])other._even.Clone();
	}

	public CMapTiles Copy() => new(this);

	/// <summary>How many bytes the squares hold that are not one byte all over.</summary>
	public int Held
	{
		get
		{
			int held = 0;
			foreach (byte[]? tile in _tiles)
			{
				held += tile?.Length ?? 0;
			}
			return held;
		}
	}

	/// <summary>
	/// A square's bytes, row by row, given: <see cref="Side"/> times <see cref="Side"/> of them. They are copied. What lies past the
	/// map's far edges is written over with its last pixel, so that a square even as far as the map goes is even.
	/// </summary>
	public void Set(int across, int down, Span<byte> bytes)
	{
		int wide = Math.Min(Side, _width - across * Side), high = Math.Min(Side, _height - down * Side);
		for (int y = 0; y < high && wide < Side; y++)
		{
			bytes.Slice(y * Side + wide, Side - wide).Fill(bytes[y * Side + wide - 1]);
		}
		for (int y = high; y < Side; y++)
		{
			bytes.Slice((high - 1) * Side, Side).CopyTo(bytes[(y * Side)..]);
		}
		int at = down * Across + across;
		byte first = bytes[0];
		if (!bytes.ContainsAnyExcept(first))
		{
			(_tiles[at], _even[at]) = (null, first);
		}
		else if (_tiles[at] is not { } held || !bytes.SequenceEqual(held))
		{
			_tiles[at] = bytes.ToArray();
		}
	}

	public byte At(int x, int y)
	{
		int at = y / Side * Across + x / Side;
		return _tiles[at] is { } tile ? tile[y % Side * Side + x % Side] : _even[at];
	}

	/// <summary>A row of the map's pixels, from its first, written into every <paramref name="step"/>th byte from <paramref name="offset"/>.</summary>
	public void Row(int y, int width, Span<byte> into, int offset, int step)
	{
		int row = y / Side * Across;
		int inTile = y % Side * Side;
		for (int across = 0, x = 0; x < width; across++, x += Side)
		{
			int count = Math.Min(Side, width - x);
			int to = x * step + offset;
			if (_tiles[row + across] is { } tile)
			{
				ReadOnlySpan<byte> from = tile.AsSpan(inTile, count);
				for (int i = 0; i < from.Length; i++, to += step)
				{
					into[to] = from[i];
				}
			}
			else
			{
				byte even = _even[row + across];
				for (int i = 0; i < count; i++, to += step)
				{
					into[to] = even;
				}
			}
		}
	}

	/// <summary>Every square to one byte all over.</summary>
	public void Clear(byte even)
	{
		Array.Clear(_tiles);
		Array.Fill(_even, even);
	}

	/// <summary>A mark for every square, all of them set: what a first working out does.</summary>
	public bool[] All()
	{
		var all = new bool[Across * Down];
		Array.Fill(all, true);
		return all;
	}

	/// <summary>The squares within <paramref name="away"/> pixels of a rectangle of the map marked too.</summary>
	public void Mark(bool[] marks, (int Left, int Top, int Right, int Bottom) box, int away)
	{
		for (int down = Math.Max(0, box.Top - away) / Side, last = Math.Min(Down - 1, (box.Bottom + away) / Side); down <= last; down++)
		{
			for (int across = Math.Max(0, box.Left - away) / Side, end = Math.Min(Across - 1, (box.Right + away) / Side); across <= end; across++)
			{
				marks[down * Across + across] = true;
			}
		}
	}

	/// <summary>The marked squares in runs beside each other, so many rows of squares at a time: each from a column up to another.</summary>
	public List<(int Top, int Rows, int From, int To)> Strips(bool[] marks, int rowsAtATime)
	{
		var strips = new List<(int, int, int, int)>();
		for (int top = 0; top < Down; top += rowsAtATime)
		{
			int rows = Math.Min(rowsAtATime, Down - top);
			int from = -1;
			for (int across = 0; across <= Across; across++)
			{
				bool any = false;
				for (int row = top; row < top + rows && across < Across; row++)
				{
					any |= marks[row * Across + across];
				}
				if (any && from < 0)
				{
					from = across;
				}
				else if (!any && from >= 0)
				{
					strips.Add((top, rows, from, across));
					from = -1;
				}
			}
		}
		return strips;
	}
}
