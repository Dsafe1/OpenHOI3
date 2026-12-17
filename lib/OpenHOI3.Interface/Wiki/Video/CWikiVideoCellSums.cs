using System;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// Cells marked or not, and how many of a rectangle of them are, told in one step: each mark summed with all those south
/// and west of it (<see cref="CWikiVideoGround"/>).
/// </summary>
public sealed class CWikiVideoCellSums
{
	private readonly int _width, _height;
	private readonly bool[] _marked;
	private readonly int[] _sums;

	public CWikiVideoCellSums(int width, int height)
	{
		_width = width;
		_height = height;
		_marked = new bool[width * height];
		_sums = new int[(width + 1) * (height + 1)];
	}

	public void Clear() => Array.Clear(_marked);

	public void Set(int cell, bool marked) => _marked[cell] = marked;

	/// <summary>Sums the marks as they are now; <see cref="In"/> tells of them until the next.</summary>
	public void Sum()
	{
		int across = _width + 1;
		for (int y = 0; y < _height; y++)
		{
			int row = 0;
			for (int x = 0; x < _width; x++)
			{
				row += _marked[y * _width + x] ? 1 : 0;
				_sums[(y + 1) * across + x + 1] = _sums[y * across + x + 1] + row;
			}
		}
	}

	/// <summary>The cells marked from one corner to another, both in it.</summary>
	public int In(int x0, int y0, int x1, int y1)
	{
		int across = _width + 1;
		return _sums[(y1 + 1) * across + x1 + 1] - _sums[y0 * across + x1 + 1] - _sums[(y1 + 1) * across + x0] + _sums[y0 * across + x0];
	}
}
