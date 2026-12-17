using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The ground a video's figures are written on (<c>docs/mechanics/video.md</c>, section 4, <i>Behind the front</i>): the
/// view cut into square cells, <see cref="DefaultRows"/> rows of them whatever its scale, and over them each frame whose
/// land each cell is, where the fronts run and which land changes hands about that day - so that an army's figure, whose
/// divisions' middle is mostly on its front, is written on its own land beside the front and not over what happens there
/// (<see cref="Place"/>). All in map pixels, y counting north.
/// </summary>
public sealed class CWikiVideoGround
{
	/// <summary>The rows of cells over the view's height: eight pixels of a picture 1,080 high a cell.</summary>
	public const int DefaultRows = 135;

	/// <summary>
	/// What a place costs, in its capitals' heights of way from its army: a front under it - and as much again for each
	/// <see cref="FrontLength"/> capitals of its line - so that a figure goes that far to be clear of one.
	/// </summary>
	private const double OverFront = 10, FrontLength = 5;

	/// <summary>What the whole of a figure costs over land changing hands about the day, over another camp's, over a neutral's and over the sea; a share of it that share.</summary>
	private const double OverChanging = 12, OverAnothers = 24, OverNeutral = 14, OverSea = 2;

	/// <summary>What a place whose middle is at sea costs more, and one on its side's land but not its army's stretch.</summary>
	private const double AtSea = 5, OnOtherStretch = 3;

	/// <summary>The share the way from the last frame's place counts of the way from the army: a figure leaves it only for a place better by that, and else goes with its army.</summary>
	private const double Stay = 0.5;

	/// <summary>The room kept between a figure's box and a front, in its capitals' heights.</summary>
	private const double Gap = 0.6;

	private readonly CWikiMapView _view;
	private readonly double _cell;
	private readonly int _width, _height;
	private readonly int[] _province;
	private readonly List<(int A, int B, List<int> Cells)> _seams = new();
	private readonly int[] _camp, _stretch;
	private readonly CWikiVideoCellSums _front, _changing, _sea, _neutral;
	private readonly Dictionary<int, CWikiVideoCellSums> _anothers = new();

	/// <param name="provinceAt">The province at a map pixel, 0 for none.</param>
	public CWikiVideoGround(CWikiMapView view, Func<int, int, int> provinceAt, int rows = DefaultRows)
	{
		_view = view;
		_cell = Math.Max(1, view.Height / (double)Math.Max(1, rows));
		_width = Math.Max(1, (int)Math.Ceiling(view.Width / _cell - 1e-9));
		_height = Math.Max(1, (int)Math.Ceiling(view.Height / _cell - 1e-9));
		_province = new int[_width * _height];
		_camp = new int[_width * _height];
		_stretch = new int[_width * _height];
		_front = new CWikiVideoCellSums(_width, _height);
		_changing = new CWikiVideoCellSums(_width, _height);
		_sea = new CWikiVideoCellSums(_width, _height);
		_neutral = new CWikiVideoCellSums(_width, _height);
		for (int at = 0; at < _province.Length; at++)
		{
			(double x, double y) = Middle(at % _width, at / _width);
			_province[at] = provinceAt((int)x, (int)y);
		}
		// Where two provinces' cells touch, once: a front runs along the seams of the pairs it parts.
		var seams = new Dictionary<(int, int), List<int>>();
		for (int at = 0; at < _province.Length; at++)
		{
			if (at % _width + 1 < _width)
			{
				Seam(at, at + 1);
			}
			if (at + _width < _province.Length)
			{
				Seam(at, at + _width);
			}
		}
		foreach (((int a, int b), List<int> cells) in seams)
		{
			_seams.Add((a, b, cells));
		}

		void Seam(int one, int other)
		{
			int a = Math.Min(_province[one], _province[other]), b = Math.Max(_province[one], _province[other]);
			if (a == b || a <= 0)
			{
				return;
			}
			if (!seams.TryGetValue((a, b), out List<int>? cells))
			{
				seams[(a, b)] = cells = new List<int>();
			}
			cells.Add(one);
		}
	}

	private (double X, double Y) Middle(int x, int y) => (_view.X + (x + 0.5) * _cell, _view.Y + (y + 0.5) * _cell);

	/// <summary>
	/// A frame's land: <paramref name="campOf"/> whose a province is - 0 the sea, -1 land of none - <paramref name="stretchOf"/>
	/// the stretch of its camp's land it is in, <paramref name="front"/> whether a front runs between two provinces, the
	/// lower first, and <paramref name="changing"/> whether one changes hands about the day.
	/// </summary>
	public void Lay(Func<int, int> campOf, Func<int, int> stretchOf, Func<int, int, bool> front, Func<int, bool> changing)
	{
		_front.Clear();
		_changing.Clear();
		_sea.Clear();
		_neutral.Clear();
		_anothers.Clear();
		var known = new Dictionary<int, (int Camp, int Stretch, bool Changing)>();
		for (int at = 0; at < _province.Length; at++)
		{
			int id = _province[at];
			if (!known.TryGetValue(id, out var land))
			{
				known[id] = land = id <= 0 ? (0, 0, false) : (campOf(id), stretchOf(id), changing(id));
			}
			_camp[at] = land.Camp;
			_stretch[at] = land.Stretch;
			_sea.Set(at, land.Camp == 0);
			_neutral.Set(at, land.Camp < 0);
			_changing.Set(at, land.Changing);
		}
		foreach ((int a, int b, List<int> cells) in _seams)
		{
			if (front(a, b))
			{
				foreach (int at in cells)
				{
					_front.Set(at, true);
				}
			}
		}
		_front.Sum();
		_changing.Sum();
		_sea.Sum();
		_neutral.Sum();
	}

	/// <summary>
	/// Where an army's figure belongs: of the places whose middle is on its side's land or at sea, and that
	/// <paramref name="free"/> allows, the one that costs least - the way from its divisions' middle, and half the way
	/// from <paramref name="last"/>, where it belonged the frame before; and what is under it: a front, land changing
	/// hands, another's land. Null where no such place is in view.
	/// </summary>
	public (double X, double Y)? Place(CWikiVideoArmy army, (double X, double Y)? last, double w, double t, int height, Func<double, double, bool> free)
	{
		CWikiVideoCellSums anothers = Anothers(army.Side);
		(double X, double Y)? best = null;
		double least = double.MaxValue;
		for (int y = 0; y < _height; y++)
		{
			for (int x = 0; x < _width; x++)
			{
				int at = y * _width + x;
				if (_camp[at] != army.Side && _camp[at] != 0)
				{
					continue;
				}
				(double px, double py) = Middle(x, y);
				double cost = Way(px - army.X, py - army.Y) / height;
				if (last is { } was)
				{
					cost += Stay * Way(px - was.X, py - was.Y) / height;
				}
				cost += _camp[at] == 0 ? AtSea : army.Stretches.Contains(_stretch[at]) ? 0 : OnOtherStretch;
				if (cost >= least)
				{
					continue;
				}
				(int x0, int y0, int x1, int y1) = Cells(px, py, w, t);
				double cells = (x1 - x0 + 1) * (double)(y1 - y0 + 1);
				cost += (OverChanging * _changing.In(x0, y0, x1, y1) + OverAnothers * anothers.In(x0, y0, x1, y1)
					+ OverNeutral * _neutral.In(x0, y0, x1, y1) + OverSea * _sea.In(x0, y0, x1, y1)) / cells;
				if (cost >= least)
				{
					continue;
				}
				int line = FrontUnder(px, py, w, t, height);
				cost += line == 0 ? 0 : OverFront * (1 + line * _cell / height / FrontLength);
				if (cost >= least || !free(px, py))
				{
					continue;
				}
				least = cost;
				best = (px, py);
			}
		}
		return best;
	}

	/// <summary>Whether a figure may stand at a place on its way: its middle on its side's land or at sea, and no front under it.</summary>
	public bool Open(CWikiVideoArmy army, double x, double y, double w, double t, int height)
	{
		int cx = (int)((x - _view.X) / _cell), cy = (int)((y - _view.Y) / _cell);
		if (cx < 0 || cy < 0 || cx >= _width || cy >= _height)
		{
			return false;
		}
		int camp = _camp[cy * _width + cx];
		return (camp == 0 || camp == army.Side) && FrontUnder(x, y, w, t, height) == 0;
	}

	/// <summary>The cells of a front under a figure's box and the room kept round it.</summary>
	private int FrontUnder(double x, double y, double w, double t, int height)
	{
		(int x0, int y0, int x1, int y1) = Cells(x, y, w + 2 * Gap * height, t + 2 * Gap * height);
		return _front.In(x0, y0, x1, y1);
	}

	private (int X0, int Y0, int X1, int Y1) Cells(double x, double y, double w, double t) =>
		(Math.Clamp((int)((x - w / 2 - _view.X) / _cell), 0, _width - 1), Math.Clamp((int)((y - t / 2 - _view.Y) / _cell), 0, _height - 1),
			Math.Clamp((int)((x + w / 2 - _view.X) / _cell), 0, _width - 1), Math.Clamp((int)((y + t / 2 - _view.Y) / _cell), 0, _height - 1));

	private static double Way(double x, double y) => Math.Sqrt(x * x + y * y);

	/// <summary>The land of the camps but one's, counted the first time a frame asks.</summary>
	private CWikiVideoCellSums Anothers(int side)
	{
		if (!_anothers.TryGetValue(side, out CWikiVideoCellSums? sums))
		{
			_anothers[side] = sums = new CWikiVideoCellSums(_width, _height);
			for (int at = 0; at < _camp.Length; at++)
			{
				sums.Set(at, _camp[at] > 0 && _camp[at] != side);
			}
			sums.Sum();
		}
		return sums;
	}
}
