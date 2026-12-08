using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The view cut into square cells for lettering the armies' men onto their land (<c>docs/mechanics/video.md</c>, section 4,
/// <i>Lettered</i>): <see cref="DefaultRows"/> rows of cells over the view's height whatever its scale - four pixels of a
/// picture 1,080 high a cell - each the province at its middle, and whether it lies clear of the date's and the caption's
/// band, the legend's and the credit's corners and a letterboxed film's bands, which no letters are printed under. Cut once
/// a film; each frame's areas are laid over it (<see cref="Shapes"/>).
/// </summary>
public sealed class CWikiVideoLetterGrid
{
	/// <summary>The rows of cells over the view's height.</summary>
	public const int DefaultRows = 270;

	/// <summary>A cell's side in the view's texels.</summary>
	public double Cell { get; }

	public int Width { get; }

	public int Height { get; }

	private readonly int[] _province;
	private readonly bool[] _clear;
	private readonly int[] _area;

	/// <param name="clear">Whether a point of the view, in its texels from its north-western corner, may be lettered over; every point where none is given.</param>
	public CWikiVideoLetterGrid(CWikiMapRaster raster, Func<double, double, bool>? clear = null, int rows = DefaultRows)
	{
		Cell = Math.Max(1e-6, raster.Height / (double)Math.Max(1, rows));
		Height = raster.Height == 0 ? 0 : Math.Max(1, rows);
		Width = raster.Width == 0 ? 0 : Math.Max(1, (int)Math.Ceiling(raster.Width / Cell - 1e-9));
		_province = new int[Width * Height];
		_clear = new bool[Width * Height];
		_area = new int[Width * Height];
		for (int y = 0; y < Height; y++)
		{
			double ty = (y + 0.5) * Cell;
			int row = Math.Clamp((int)ty, 0, raster.Height - 1);
			for (int x = 0; x < Width; x++)
			{
				double tx = (x + 0.5) * Cell;
				int column = Math.Clamp((int)tx, 0, raster.Width - 1);
				_province[y * Width + x] = raster.Ids[row * raster.Width + column];
				_clear[y * Width + x] = clear is null || clear(tx, ty);
			}
		}
	}

	/// <summary>The province at a cell's middle.</summary>
	public int ProvinceAt(int x, int y) => _province[y * Width + x];

	/// <summary>The area a cell is in, as the last <see cref="Shapes"/> laid them: -1 none.</summary>
	public int AreaAt(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height ? -1 : _area[y * Width + x];

	/// <summary>
	/// The frame's areas over the cells, each cell clear of the titles in the area of its province as <paramref name="areaOf"/>
	/// gives it (-1 none, else below <paramref name="count"/>): each area's shape, empty where no cell of it is clear in view.
	/// </summary>
	public CWikiVideoLetterShape[] Shapes(Func<int, int> areaOf, int count)
	{
		var shapes = new CWikiVideoLetterShape[count];
		for (int k = 0; k < count; k++)
		{
			shapes[k] = new CWikiVideoLetterShape(this, k);
		}
		var known = new Dictionary<int, int>();
		for (int y = 0; y < Height; y++)
		{
			for (int x = 0; x < Width; x++)
			{
				int at = y * Width + x;
				int k = -1;
				if (_clear[at])
				{
					int id = _province[at];
					if (!known.TryGetValue(id, out k))
					{
						known[id] = k = areaOf(id);
					}
				}
				_area[at] = k >= 0 && k < count ? k : -1;
				if (_area[at] >= 0)
				{
					shapes[k].Add(x, y);
				}
			}
		}
		return shapes;
	}
}
