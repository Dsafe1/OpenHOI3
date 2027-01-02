using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Content.MapCheck;

/// <summary>
/// What rivers.bmp comes to (<c>docs/maprivers.md</c>): every river as the original follows it from its source, what is painted wrongly,
/// and for each border between land provinces whether it is a crossing and whether a river runs along it. Kept up as the map editor changes
/// the picture, the points, the shapes and the rows of adjacencies.csv.
/// </summary>
public sealed class CRiverFacts
{
	public const byte Source = 0, Junction = 1, First = 2, Widest = 11, LastRiver = 22;

	/// <summary>Any number under this is a river to who crosses it (<see cref="CMapGraph.IsRiver"/>); this one and the next are none.</summary>
	public const byte Water = 254, Land = 255;

	private static readonly (int Dx, int Dy)[] Sides = { (1, 0), (-1, 0), (0, 1), (0, -1) };

	private readonly CMapFacts _facts;
	private readonly int _width, _height;
	private readonly Dictionary<(int Low, int High), CRiverBorder> _borders = new();
	private List<CRiverCourse> _courses = new();
	private Dictionary<int, int> _courseAt = new();
	private List<CRiverFault> _faults = new();

	internal CRiverFacts(CMapFacts facts)
	{
		_facts = facts;
		(_width, _height) = (facts.Map.Width, facts.Map.Height);
		Follow();
		MeasureAll();
	}

	/// <summary>Every river, in the order the original follows them: by their sources, from the south and then from the west.</summary>
	public IReadOnlyList<CRiverCourse> Courses => _courses;

	public IReadOnlyList<CRiverFault> Faults => _faults;

	/// <summary>Every border between two land provinces.</summary>
	public IReadOnlyCollection<CRiverBorder> Borders => _borders.Values;

	/// <summary>The number painted at a place: 255, which is no river, off the map and where there is no picture.</summary>
	public byte At(int x, int y) => _facts.RiverBitmap is { } bitmap && x >= 0 && y >= 0 && x < _width && y < _height ? bitmap.StoredRow(_height - 1 - y)[x] : Land;

	public byte At(int place) => At(place % _width, place / _width);

	public bool IsRiver(int x, int y) => At(x, y) < Water;

	/// <summary>The river a pixel belongs to - of two that run together the one followed first - or null.</summary>
	public CRiverCourse? CourseAt(int place) => _courseAt.TryGetValue(place, out int course) ? _courses[course] : null;

	/// <summary>The border two provinces share, or null where they are not two land provinces side by side.</summary>
	public CRiverBorder? Border(int a, int b) => _borders.GetValueOrDefault((Math.Min(a, b), Math.Max(a, b)));

	/// <summary>Whether a province's units stand on a river, which makes every way out of it a crossing.</summary>
	public bool UnitsOnRiver(int id) => _facts.IsLand(id) && _facts.Unit(id) is var unit && IsRiver(unit.X, unit.Y);

	// ------------------------------------------------------------------------------------------------------- the rivers

	/// <summary>The width of a river's number, 2 to 11: 12 to 22 are widths again, with the picture of a mouth.</summary>
	public static int WidthOf(byte number) => First + (number - First) % (Widest - First + 1);

	private static bool IsCourse(byte number) => number is >= First and <= LastRiver;

	/// <summary>Every river followed, as <c>Interface/Map/CRiverTracer</c> does for the drawing, but with every pixel kept and a ring told of (<c>docs/mechanics/mapdraw.md</c>, section 4).</summary>
	private void Follow()
	{
		(_courses, _courseAt, _faults) = (new List<CRiverCourse>(), new Dictionary<int, int>(), new List<CRiverFault>());
		if (_facts.RiverBitmap is not { } bitmap)
		{
			return;
		}
		var sources = new List<int>();
		var painted = new List<int>();
		for (int y = 0; y < _height; y++)
		{
			ReadOnlySpan<byte> row = bitmap.StoredRow(_height - 1 - y)[.._width];
			for (int x = 0; x < _width; x++)
			{
				int next = row[x..].IndexOfAnyExceptInRange(Water, Land);
				if (next < 0)
				{
					break;
				}
				x += next;
				painted.Add(y * _width + x);
				if (row[x] == Source)
				{
					sources.Add(y * _width + x);
				}
			}
		}
		var junctions = new HashSet<int>();
		foreach (int source in sources)
		{
			_courses.Add(FollowFrom(source, junctions));
			foreach (int place in _courses[^1].Places)
			{
				_courseAt.TryAdd(place, _courses.Count - 1);
			}
		}
		Judge(painted, junctions);
	}

	private CRiverCourse FollowFrom(int source, HashSet<int> junctions)
	{
		var places = new List<int> { source };
		var been = new HashSet<(int, int)>();
		int x = source % _width, y = source / _width, last = -1;
		while (true)
		{
			int taken = -1;
			for (int side = 0; side < Sides.Length && taken < 0; side++)
			{
				if ((last < 0 || side != (last ^ 1)) && IsCourse(At(x + Sides[side].Dx, y + Sides[side].Dy)))
				{
					taken = side;
				}
			}
			if (taken < 0)
			{
				break;
			}
			(x, y, last) = (x + Sides[taken].Dx, y + Sides[taken].Dy, taken);
			int place = y * _width + x;
			if (!been.Add((place, last)))
			{
				return new CRiverCourse(places, ERiverEnd.Ring, -1);
			}
			places.Add(place);
			if (_facts.IsWaterAt(place))
			{
				return new CRiverCourse(places, ERiverEnd.Water, -1);
			}
		}
		int into = -1;
		for (int side = 0; side < Sides.Length; side++)
		{
			int jx = x + Sides[side].Dx, jy = y + Sides[side].Dy;
			if (At(jx, jy) != Junction || !junctions.Add(jy * _width + jx))
			{
				continue;
			}
			places.Add(jy * _width + jx);
			into = into >= 0 ? into : (jy + Sides[side].Dy) * _width + jx + Sides[side].Dx;
			// A junction found west moves x, and one found north moves y, for the tests after it [exe].
			(x, y) = side == 1 ? (x - 1, y) : side == 2 ? (x, y + 1) : (x, y);
		}
		return new CRiverCourse(places, into >= 0 ? ERiverEnd.Junction : ERiverEnd.Land, into);
	}

	private void Judge(List<int> painted, HashSet<int> junctions)
	{
		for (int index = 0; index < _courses.Count; index++)
		{
			CRiverCourse course = _courses[index];
			int end = course.Places[^1];
			if (course.End == ERiverEnd.Ring)
			{
				_faults.Add(new CRiverFault(ERiverFault.Ring, end));
			}
			else if (course.End == ERiverEnd.Junction && At(course.Into) >= Water && !_facts.IsWaterAt(course.Into))
			{
				_faults.Add(new CRiverFault(ERiverFault.JunctionToNothing, end));
			}
			else if (course.End == ERiverEnd.Land && !Beside(end).Any(place => At(place) == Junction))
			{
				if (course.Places.Count == 1)
				{
					_faults.Add(new CRiverFault(ERiverFault.LoneSource, end));
				}
				// Two mouths side by side on a coast are meant so: most rivers end a pixel or two before the water.
				else if (Near(end, 2).Any(place => At(place) < Water && !course.Places.Contains(place)) && !Near(end, 2).Any(_facts.IsWaterAt))
				{
					_faults.Add(new CRiverFault(ERiverFault.StopsShort, end));
				}
			}
		}
		// What no river reaches, a piece at a time; in the water it is under it, and the sea has no crossings.
		var seen = new HashSet<int>();
		foreach (int start in painted.Where(place => !_courseAt.ContainsKey(place) && !junctions.Contains(place) && !_facts.IsWaterAt(place)))
		{
			if (!seen.Add(start))
			{
				continue;
			}
			int pixels = 0;
			var waiting = new Stack<int>();
			waiting.Push(start);
			while (waiting.Count > 0)
			{
				pixels++;
				foreach (int next in Beside(waiting.Pop()))
				{
					if (At(next) < Water && !_courseAt.ContainsKey(next) && !_facts.IsWaterAt(next) && seen.Add(next))
					{
						waiting.Push(next);
					}
				}
			}
			_faults.Add(new CRiverFault(ERiverFault.NoSource, start, pixels));
		}
	}

	/// <summary>The four places beside one, none off the map: a river does not run over its edge.</summary>
	public IEnumerable<int> Beside(int place)
	{
		(int x, int y) = (place % _width, place / _width);
		foreach ((int dx, int dy) in Sides)
		{
			if (x + dx >= 0 && x + dx < _width && y + dy >= 0 && y + dy < _height)
			{
				yield return place + dy * _width + dx;
			}
		}
	}

	/// <summary>The places within so many pixels of one, itself among them.</summary>
	public IEnumerable<int> Near(int place, int reach)
	{
		(int x, int y) = (place % _width, place / _width);
		for (int row = Math.Max(0, y - reach); row <= Math.Min(_height - 1, y + reach); row++)
		{
			for (int column = Math.Max(0, x - reach); column <= Math.Min(_width - 1, x + reach); column++)
			{
				yield return row * _width + column;
			}
		}
	}

	/// <summary>The river pixel nearest a place within some pixels, or null; the place itself first.</summary>
	public int? Nearest(int place, int reach) => Near(place, reach).Where(near => At(near) < Water)
		.OrderBy(near => Math.Pow(near % _width - place % _width, 2) + Math.Pow(near / _width - place / _width, 2)).Cast<int?>().FirstOrDefault();

	// ------------------------------------------------------------------------------------------------------ the borders

	private bool RiverAbout(int place)
	{
		(int x, int y) = (place % _width, place / _width);
		for (int row = y - 1; row <= y + 1; row++)
		{
			for (int column = x - 1; column <= x + 1; column++)
			{
				if (IsRiver(column, row))
				{
					return true;
				}
			}
		}
		return false;
	}

	private void MeasureAll()
	{
		// Every river pixel and those about it marked first: the borders' pixels are many, the rivers' few.
		var about = new System.Collections.BitArray(_width * _height);
		if (_facts.RiverBitmap is { } bitmap)
		{
			for (int y = 0; y < _height; y++)
			{
				ReadOnlySpan<byte> row = bitmap.StoredRow(_height - 1 - y)[.._width];
				for (int x = 0; x < _width; x++)
				{
					if (row[x] < Water)
					{
						foreach (int place in Near(y * _width + x, 1))
						{
							about[place] = true;
						}
					}
				}
			}
		}
		ReadOnlySpan<ushort> raster = _facts.Raster;
		var counts = new Dictionary<(int, int), (int Length, int Along)>();
		for (int place = 0; place < raster.Length; place++)
		{
			int id = raster[place];
			if (id == 0)
			{
				continue;
			}
			int east = place % _width == _width - 1 ? place - _width + 1 : place + 1, north = place + _width;
			if (raster[east] != id)
			{
				Count(place, east, raster[east]);
			}
			if (north < raster.Length && raster[north] != id)
			{
				Count(place, north, raster[north]);
			}

			void Count(int here, int there, int other)
			{
				if (other == 0 || _facts.IsSea(id) || _facts.IsSea(other))
				{
					return;
				}
				(int, int) key = (Math.Min(id, other), Math.Max(id, other));
				(int length, int along) = counts.GetValueOrDefault(key);
				counts[key] = (length + 1, along + (about[here] || about[there] ? 1 : 0));
			}
		}
		foreach (((int low, int high), (int length, int along)) in counts)
		{
			_borders[(low, high)] = new CRiverBorder(low, high, length, along, _facts.Way(low, high), _facts.Way(high, low));
		}
	}

	/// <summary>The borders of one province counted from its own pixels, its ways walked anew.</summary>
	private IEnumerable<CRiverBorder> Measure(int id)
	{
		if (!_facts.IsLand(id))
		{
			yield break;
		}
		var counts = new Dictionary<int, (int Length, int Along)>();
		foreach (int place in _facts.Pixels(id))
		{
			int x = place % _width;
			foreach (int beside in new[] { x == _width - 1 ? place - x : place + 1, x == 0 ? place + _width - 1 : place - 1, place + _width, place - _width })
			{
				int other = beside >= 0 && beside < _facts.Raster.Length ? _facts.Raster[beside] : 0;
				if (other == 0 || other == id || _facts.IsSea(other))
				{
					continue;
				}
				(int length, int along) = counts.GetValueOrDefault(other);
				counts[other] = (length + 1, along + (RiverAbout(place) || RiverAbout(beside) ? 1 : 0));
			}
		}
		foreach ((int other, (int length, int along)) in counts)
		{
			(int low, int high) = (Math.Min(id, other), Math.Max(id, other));
			yield return new CRiverBorder(low, high, length, along, _facts.Way(low, high), _facts.Way(high, low));
		}
	}

	// ------------------------------------------------------------------------------------------------------ kept up

	/// <summary>Pixels of rivers.bmp changed: the rivers followed anew, and every border a walk passes one of them on, or that one lies at, judged anew.</summary>
	internal CRiverUpdate Painted(IReadOnlyCollection<int> places)
	{
		if (places.Count == 0)
		{
			return CRiverUpdate.None;
		}
		(int left, int right) = (places.Min(place => place % _width), places.Max(place => place % _width));
		(int low, int high) = (places.Min(place => place / _width), places.Max(place => place / _width));
		// A pixel beside a walk counts too, where the walk meets a source or a junction alone (CMapGraph.WidestBetween).
		(left, right, low, high) = (left - 1, right + 1, low - 1, high + 1);
		bool Passes(int a, int b)
		{
			CMapPosition from = _facts.Unit(a), to = _facts.Unit(b);
			// A walk round the back of the map is taken to pass everything on its rows.
			bool columns = Math.Abs(from.X - to.X) > _width / 2 || Math.Min(from.X, to.X) <= right && Math.Max(from.X, to.X) >= left;
			return columns && Math.Min(from.Y, to.Y) <= high && Math.Max(from.Y, to.Y) >= low;
		}
		var at = new HashSet<int>();
		foreach (int place in places)
		{
			foreach (int near in Near(place, 2))
			{
				at.Add(_facts.Raster[near]);
			}
		}
		var fresh = new Dictionary<(int, int), CRiverBorder>();
		foreach (int id in at)
		{
			foreach (CRiverBorder border in Measure(id))
			{
				fresh[(border.Low, border.High)] = border;
			}
		}
		foreach (CRiverBorder border in _borders.Values.Where(border => !fresh.ContainsKey((border.Low, border.High)) && Passes(border.Low, border.High)).ToList())
		{
			fresh[(border.Low, border.High)] = border with { Forth = _facts.Way(border.Low, border.High), Back = _facts.Way(border.High, border.Low) };
		}
		return Put(fresh, Array.Empty<(int, int)>(), at);
	}

	/// <summary>Provinces whose shape, points or rows of adjacencies.csv changed: all their borders judged anew.</summary>
	/// <param name="follows">Whether terrain.bmp's water may have changed too, which ends rivers.</param>
	internal CRiverUpdate Changed(IEnumerable<int> provinces, bool follows = false)
	{
		var of = provinces.Where(id => id > 0).ToHashSet();
		var fresh = new Dictionary<(int, int), CRiverBorder>();
		foreach (int id in of.Where(id => id < _facts.Count))
		{
			foreach (CRiverBorder border in Measure(id))
			{
				fresh[(border.Low, border.High)] = border;
			}
		}
		List<(int, int)> gone = _borders.Keys.Where(key => (of.Contains(key.Low) || of.Contains(key.High)) && !fresh.ContainsKey(key)).ToList();
		return Put(fresh, gone, of, follows);
	}

	private CRiverUpdate Put(Dictionary<(int Low, int High), CRiverBorder> fresh, IEnumerable<(int Low, int High)> gone, IEnumerable<int> about, bool follows = true)
	{
		var provinces = about.Where(id => id > 0).ToHashSet();
		var changes = new List<CCrossingChange>();
		foreach ((var key, CRiverBorder border) in fresh)
		{
			CRiverBorder? was = _borders.GetValueOrDefault(key);
			if (was != border)
			{
				provinces.UnionWith(new[] { key.Low, key.High });
			}
			if (was is not null && (was.Kind != border.Kind || was.River != border.River))
			{
				changes.Add(new CCrossingChange(border.Low, border.High, was.Kind, border.Kind, was.River, border.River));
			}
			_borders[key] = border;
		}
		foreach ((int Low, int High) key in gone)
		{
			provinces.UnionWith(new[] { key.Low, key.High });
			_borders.Remove(key);
		}
		if (follows)
		{
			var before = _faults.ToHashSet();
			Follow();
			before.SymmetricExceptWith(_faults);
			provinces.UnionWith(before.Select(fault => (int)_facts.Raster[fault.At]).Where(id => id > 0));
		}
		provinces.RemoveWhere(id => id >= _facts.Count);
		return new CRiverUpdate(provinces, changes.OrderBy(change => (change.Low, change.High)).ToList());
	}
}
