using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Screens;

/// <summary>
/// The lines a video of the war draws over its land, under its labels (<c>docs/mechanics/video.md</c>, section 6): the
/// front - the edges between provinces whose holders are enemies, stressed in the moment's borders - dark and broad, and,
/// where the map underneath draws no land borders of its own (<see cref="CountryBorders"/>), each country's border thin;
/// each line the smooth curve through the edges of the province raster as the view cuts it (<see cref="CWikiVideoChains"/>),
/// never their pixel steps.
/// </summary>
public sealed partial class CWikiVideoFronts : Node2D
{
	private static readonly Color Front = new(0.05f, 0.05f, 0.06f, 0.9f);
	private static readonly Color FrontEdge = new(1f, 0.96f, 0.85f, 0.35f);
	private static readonly Color Border = new(0.08f, 0.08f, 0.1f, 0.38f);

	private readonly CWikiVideoChains _chains;
	private readonly CWikiVideoEdges _edges;
	private readonly List<Vector2[]> _front = new(), _borders = new();
	private float _scale = 1;

	public CWikiVideoFronts(CWikiVideoEdges edges, CWikiVideoChains? chains = null)
	{
		_edges = edges;
		_chains = chains ?? new CWikiVideoChains(edges);
		Name = "Fronts";
	}

	/// <summary>
	/// Whether the countries' borders are drawn as well as the front: where the picture under them draws none - the far map,
	/// a map drawn flat. A video drawn through the map's surface in its near look has the map's own.
	/// </summary>
	public bool CountryBorders { get; set; } = true;

	/// <summary>
	/// The moment's lines, in a picture <paramref name="size"/> large showing <paramref name="visible"/> of the view's texels;
	/// where land is being swept (<paramref name="sweep"/>), its pairs' lines and the sweeps' moving edges as the sweeps give
	/// them, cut where each edge has come (<see cref="CWikiVideoSweepLines"/>), in place of the moment's.
	/// </summary>
	public void Show(CWikiMapMoment moment, Rect2 visible, Vector2 size, CWikiVideoSweepFrame? sweep = null)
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
		foreach ((int a, int b) in _edges.Pairs)
		{
			if (sweep is not null && sweep.Pairs.Contains((a, b)))
			{
				continue;
			}
			if (borders.IsStressed(a, b))
			{
				Add(_front, a, b, visible, size);
			}
			else if (CountryBorders && borders.Holders.TryGetValue(a, out string? ha) && borders.Holders.TryGetValue(b, out string? hb) && ha != hb)
			{
				Add(_borders, a, b, visible, size);
			}
		}
		if (sweep is not null)
		{
			foreach (System.Numerics.Vector2[] line in sweep.Fronts)
			{
				_front.Add(Placed(line, visible, size));
			}
		}
		QueueRedraw();
	}

	/// <summary>A line in the view's texels placed in a picture <paramref name="size"/> large showing <paramref name="visible"/> of them.</summary>
	private static Vector2[] Placed(System.Numerics.Vector2[] line, Rect2 visible, Vector2 size)
	{
		var perTexel = new Vector2(size.X / Math.Max(visible.Size.X, 1e-3f), size.Y / Math.Max(visible.Size.Y, 1e-3f));
		var placed = new Vector2[line.Length];
		for (int i = 0; i < line.Length; i++)
		{
			placed[i] = (new Vector2(line[i].X, line[i].Y) - visible.Position) * perTexel;
		}
		return placed;
	}

	/// <summary>The smooth lines between two provinces, placed in the picture, added to a list of lines.</summary>
	private void Add(List<Vector2[]> into, int a, int b, Rect2 visible, Vector2 size)
	{
		foreach (System.Numerics.Vector2[] line in _chains.Between(a, b))
		{
			into.Add(Placed(line, visible, size));
		}
	}

	public override void _Draw()
	{
		float border = Math.Max(1f, 1.1f * _scale);
		foreach (Vector2[] line in _borders)
		{
			DrawPolyline(line, Border, border, true);
		}
		float edge = Math.Max(2f, 5.5f * _scale), front = Math.Max(1.5f, 2.8f * _scale);
		foreach (Vector2[] line in _front)
		{
			DrawPolyline(line, FrontEdge, edge, true);
		}
		foreach (Vector2[] line in _front)
		{
			DrawPolyline(line, Front, front, true);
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
		foreach ((int a, int b) in _edges.Pairs)
		{
			CWikiMapShade sa = colouring.Shade(a), sb = colouring.Shade(b);
			if (sa.IsSea || sb.IsSea || a == 0 || b == 0)
			{
				continue;
			}
			if (colouring.Stressed(a, b) || (sa != sb && (CWikiMapColouring.KeepsShade(sa) || CWikiMapColouring.KeepsShade(sb))))
			{
				Add(_front, a, b, visible, size);
			}
			else if (colouring.Holder(a) != colouring.Holder(b))
			{
				Add(_borders, a, b, visible, size);
			}
		}
		QueueRedraw();
	}

	/// <summary>The height of picture a page's map's lines are drawn for at a film's widths: some 600 pixels.</summary>
	public const float WikiHeight = 600f;
}
