using System;
using System.Collections.Generic;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// What a page's scene needs of the map, apart from the map: each province's box on the raster, the raster's size, which
/// provinces are sea, where a province's point stands and its neighbours. Taken from the game's map (<see cref="Of"/>), or
/// written in a test.
/// </summary>
public sealed class CWikiMapPlaces
{
	public IReadOnlyList<CProvinceShape> Shapes { get; init; } = Array.Empty<CProvinceShape>();

	public int Width { get; init; }

	public int Height { get; init; }

	public Func<int, bool> IsSea { get; init; } = _ => false;

	/// <summary>Where a province's units stand on the game's map, in raster pixels (<see cref="CMap.Positions"/>).</summary>
	public Func<int, (int X, int Y)> Position { get; init; } = _ => (0, 0);

	public Func<int, IReadOnlyList<int>> Neighbours { get; init; } = _ => Array.Empty<int>();

	/// <summary>The game's map's.</summary>
	public static CWikiMapPlaces Of(CMap map) => new()
	{
		Shapes = map.Shapes,
		Width = map.Width,
		Height = map.Height,
		IsSea = map.IsSea,
		Position = id => id > 0 && id < map.Positions.Count ? (map.Positions[id].X, map.Positions[id].Y) : (0, 0),
		Neighbours = id => id > 0 && id < map.Neighbours.Count ? map.Neighbours[id] : Array.Empty<int>(),
	};

	/// <summary>Whether a province is drawn on the raster.</summary>
	public bool Drawn(int id) => id > 0 && id < Shapes.Count && !Shapes[id].IsEmpty;

	/// <summary>
	/// A province's point: where its units stand, or the middle of its box where the map gives no place inside it - a sea
	/// zone's or a province the positions leave out.
	/// </summary>
	public CWikiMapPoint Point(int id)
	{
		if (!Drawn(id))
		{
			return new CWikiMapPoint(0, 0, id);
		}
		CProvinceShape shape = Shapes[id];
		(int x, int y) = Position(id);
		return x >= shape.MinX && x <= shape.MaxX && y >= shape.MinY && y <= shape.MaxY
			? new CWikiMapPoint(x, y, id)
			: new CWikiMapPoint(shape.CentreX, shape.CentreY, id);
	}

	/// <summary>
	/// The view about some provinces, the short way round where they lie across the map's seam
	/// (<see cref="CWikiMapPainter.View(IReadOnlyList{CProvinceShape}, IEnumerable{int}, int, int, double, int, bool)"/>):
	/// a scene in it gives its places by <see cref="Point(int, CWikiMapView)"/>.
	/// </summary>
	public CWikiMapView View(IEnumerable<int> provinces) =>
		CWikiMapPainter.View(Shapes, provinces, Width, Height, CWikiMapPainter.Margin, CWikiMapPainter.MinWidth, acrossSeam: true);

	/// <summary>
	/// The view about some provinces kept inside the map's edges, never across its seam
	/// (<see cref="CWikiMapPainter.View(IReadOnlyList{CProvinceShape}, IEnumerable{int}, int, int)"/>): a war's, whose
	/// video places its men and its words by the map's own pixels.
	/// </summary>
	public CWikiMapView ViewInside(IEnumerable<int> provinces) => CWikiMapPainter.View(Shapes, provinces, Width, Height);

	/// <summary>
	/// A province's point as a view shows it: at the copy of it nearest the view's middle (<see cref="CWikiMapSeam.Nearest"/>)
	/// - past the map's eastern edge, where the view runs across the seam and the province lies beyond it.
	/// </summary>
	public CWikiMapPoint Point(int id, CWikiMapView view)
	{
		CWikiMapPoint point = Point(id);
		return point with { X = CWikiMapSeam.Nearest(point.X, view.X + view.Width / 2.0, Width) };
	}

	/// <summary>
	/// A road through provinces as paths, each point a province's as the view shows it (<see cref="Point(int, CWikiMapView)"/>).
	/// A step of more than half the map's width - a ship sailing on across the Pacific, past the seam of the view's own
	/// copy of the map, which lies outside it - is taken the short way round and drawn as two pieces: the road runs on to
	/// the step's end beyond one edge, and a new piece comes in from beyond the other, from a copy of where the step began;
	/// so that no line is drawn back across the whole map. With hours, each point keeps its own (<see cref="CWikiMapPath.Hours"/>),
	/// a copy the hour of the point it copies.
	/// </summary>
	public List<CWikiMapPath> Paths(CWikiMapView view, IReadOnlyList<int> provinces, IReadOnlyList<long>? hours, CWikiMapShade shade, bool faint)
	{
		var paths = new List<CWikiMapPath>();
		CWikiMapPath? path = null;
		for (int i = 0; i < provinces.Count; i++)
		{
			CWikiMapPoint point = Point(provinces[i], view);
			if (path is not null && Math.Abs(point.X - path.Points[^1].X) * 2 > Width)
			{
				CWikiMapPoint began = path.Points[^1];
				int across = point.X > began.X ? -Width : Width;
				path.Points.Add(point with { X = point.X + across });
				if (hours is not null)
				{
					path.Hours.Add(hours[i]);
				}
				path = new CWikiMapPath { Shade = shade, Faint = faint };
				paths.Add(path);
				path.Points.Add(began with { X = began.X - across });
				if (hours is not null)
				{
					path.Hours.Add(hours[i - 1]);
				}
			}
			if (path is null)
			{
				path = new CWikiMapPath { Shade = shade, Faint = faint };
				paths.Add(path);
			}
			path.Points.Add(point);
			if (hours is not null)
			{
				path.Hours.Add(hours[i]);
			}
		}
		return paths;
	}

	/// <summary>
	/// A view grown about its middle by a factor, no larger than the map: as <see cref="View"/> leaves one, about its middle
	/// across the seam where it is narrower than the map, its corner brought inside the map; the whole width from the edge.
	/// </summary>
	public CWikiMapView Grown(CWikiMapView view, double factor)
	{
		int width = Math.Min(Width, (int)Math.Round(view.Width * factor)), height = Math.Min(Height, (int)Math.Round(view.Height * factor));
		if (view.Width == 0 || width <= 0 || height <= 0)
		{
			return view;
		}
		double centreX = view.X + view.Width / 2.0, centreY = view.Y + view.Height / 2.0;
		int x = (int)Math.Round(centreX - width / 2.0);
		x = width < Width ? (x % Width + Width) % Width : 0;
		return new CWikiMapView(x, Math.Clamp((int)Math.Round(centreY - height / 2.0), 0, Height - height), width, height);
	}

	/// <summary>
	/// Every province drawn whose box reaches into a view, ascending; into a view across the seam, by its copy beyond it
	/// too.
	/// </summary>
	public List<int> InView(CWikiMapView view)
	{
		var found = new List<int>();
		bool crosses = CWikiMapSeam.Crosses(view, Width);
		for (int id = 1; id < Shapes.Count; id++)
		{
			CProvinceShape shape = Shapes[id];
			if (!shape.IsEmpty && (view.Overlaps(shape.MinX, shape.MinY, shape.MaxX, shape.MaxY)
				|| crosses && (view.Overlaps(shape.MinX + Width, shape.MinY, shape.MaxX + Width, shape.MaxY)
					|| view.Overlaps(shape.MinX - Width, shape.MinY, shape.MaxX - Width, shape.MaxY))))
			{
				found.Add(id);
			}
		}
		return found;
	}
}
