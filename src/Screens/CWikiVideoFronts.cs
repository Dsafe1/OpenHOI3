using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Screens;

/// <summary>
/// The lines a video of the war draws over its land, under its labels (<c>docs/mechanics/video.md</c>, section 6): the
/// front - the edges between provinces whose holders are enemies, stressed in the moment's borders - dark and broad, and
/// each country's border thin, along the edges of the province raster as the view cuts it (<see cref="CWikiVideoEdges"/>).
/// The game's far map draws no land borders, so these are the only ones a whole continent shows.
/// </summary>
public sealed partial class CWikiVideoFronts : Node2D
{
	private static readonly Color Front = new(0.05f, 0.05f, 0.06f, 0.9f);
	private static readonly Color FrontEdge = new(1f, 0.96f, 0.85f, 0.35f);
	private static readonly Color Border = new(0.08f, 0.08f, 0.1f, 0.38f);

	private readonly CWikiVideoEdges _edges;
	private readonly List<Vector2> _front = new(), _borders = new();
	private float _scale = 1;

	public CWikiVideoFronts(CWikiVideoEdges edges)
	{
		_edges = edges;
		Name = "Fronts";
	}

	/// <summary>The moment's lines, in a picture <paramref name="size"/> large showing <paramref name="visible"/> of the view's texels.</summary>
	public void Show(CWikiMapMoment moment, Rect2 visible, Vector2 size)
	{
		_front.Clear();
		_borders.Clear();
		_scale = size.Y / 1080f;
		CWikiMapBorders? borders = null;
		foreach (CWikiMapLayer layer in moment.Layers)
		{
			borders = layer as CWikiMapBorders ?? borders;
		}
		if (borders is null)
		{
			QueueRedraw();
			return;
		}
		var perTexel = new Vector2(size.X / Math.Max(visible.Size.X, 1e-3f), size.Y / Math.Max(visible.Size.Y, 1e-3f));
		Vector2 Place(int x, int y) => (new Vector2(x, y) - visible.Position) * perTexel;
		foreach ((int a, int b) in _edges.Pairs)
		{
			List<Vector2> into;
			if (borders.IsStressed(a, b))
			{
				into = _front;
			}
			else if (borders.Holders.TryGetValue(a, out string? ha) && borders.Holders.TryGetValue(b, out string? hb) && ha != hb)
			{
				into = _borders;
			}
			else
			{
				continue;
			}
			foreach ((int x0, int y0, int x1, int y1) in _edges.Between(a, b))
			{
				into.Add(Place(x0, y0));
				into.Add(Place(x1, y1));
			}
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_borders.Count > 0)
		{
			DrawMultiline(_borders.ToArray(), Border, Math.Max(1f, 1.1f * _scale), true);
		}
		if (_front.Count > 0)
		{
			Vector2[] front = _front.ToArray();
			DrawMultiline(front, FrontEdge, Math.Max(2f, 5.5f * _scale), true);
			DrawMultiline(front, Front, Math.Max(1.5f, 2.8f * _scale), true);
		}
	}

	/// <summary>
	/// A Wiki map's lines in the factions' mode (<c>wiki.md</c>, section 5a), drawn as a video's over the wash: the front -
	/// a pair the colouring stresses, or the edge of a shade the mode keeps, a pocket's - dark and broad, each country's
	/// border thin; the coast left to the map. Their widths for a picture <see cref="WikiHeight"/> high, as a page's map is
	/// smaller than a film and its lines would be lost at a film's.
	/// </summary>
	public void Show(CWikiMapColouring colouring, Rect2 visible, Vector2 size)
	{
		_front.Clear();
		_borders.Clear();
		_scale = size.Y / WikiHeight;
		var perTexel = new Vector2(size.X / Math.Max(visible.Size.X, 1e-3f), size.Y / Math.Max(visible.Size.Y, 1e-3f));
		Vector2 Place(int x, int y) => (new Vector2(x, y) - visible.Position) * perTexel;
		foreach ((int a, int b) in _edges.Pairs)
		{
			CWikiMapShade sa = colouring.Shade(a), sb = colouring.Shade(b);
			if (sa.IsSea || sb.IsSea || a == 0 || b == 0)
			{
				continue;
			}
			List<Vector2> into;
			if (colouring.Stressed(a, b) || (sa != sb && (CWikiMapColouring.KeepsShade(sa) || CWikiMapColouring.KeepsShade(sb))))
			{
				into = _front;
			}
			else if (colouring.Holder(a) != colouring.Holder(b))
			{
				into = _borders;
			}
			else
			{
				continue;
			}
			foreach ((int x0, int y0, int x1, int y1) in _edges.Between(a, b))
			{
				into.Add(Place(x0, y0));
				into.Add(Place(x1, y1));
			}
		}
		QueueRedraw();
	}

	/// <summary>The height of picture a page's map's lines are drawn for at a film's widths: some 600 pixels.</summary>
	public const float WikiHeight = 600f;
}
