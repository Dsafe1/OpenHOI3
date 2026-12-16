using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// A campaign's or a war's area for a film, fitted to the fighting (<c>docs/mechanics/video.md</c>, section 8, <i>Filled for
/// the page</i>): the box of where it was fought - its land battles' provinces and the provinces that passed between its
/// sides while it was fought, the main pieces of them - grown by <see cref="Margin"/> of its larger side on each side, at
/// least <see cref="LeastShare"/> of the map's height, and shaped to the picture about its middle; and any view zoomed
/// about its middle (<see cref="Zoomed"/>).
/// </summary>
public static class CWikiVideoFit
{
	/// <summary>How far the fighting's box is grown on each side, as a share of its larger side: a little land about it.</summary>
	public const double Margin = 0.08;

	/// <summary>A fitted view is at least this share of the map's height: a campaign of one battle is not a close-up of one province.</summary>
	public const double LeastShare = 0.08;

	/// <summary>The zoom, in hundredths: 100 the area as chosen, 200 half as wide and high, 50 twice.</summary>
	public const int LeastZoom = 50, MostZoom = 200, DefaultZoom = 100;

	/// <summary>An area naming a campaign or a war by its number, as the switch and the savegame tool take it: <c>campaign:5336</c>, <c>war:1</c>.</summary>
	public const string CampaignArea = "campaign:", WarArea = "war:";

	/// <summary>Whether an area names a campaign or a war (<see cref="CampaignArea"/>, <see cref="WarArea"/>).</summary>
	public static bool IsSubject(string area) =>
		area.StartsWith(CampaignArea, StringComparison.OrdinalIgnoreCase) || area.StartsWith(WarArea, StringComparison.OrdinalIgnoreCase);

	/// <summary>
	/// The view of an area naming a campaign or a war (<see cref="IsSubject"/>), fitted to its fighting; null where it names
	/// none, the record has no map, or it was fought on no land the map draws.
	/// </summary>
	public static CWikiMapView? Subject(CWikiRecord r, string area, double aspect)
	{
		int colon = area.IndexOf(':');
		if (!IsSubject(area) || !int.TryParse(area[(colon + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out int id))
		{
			return null;
		}
		if (area.StartsWith(CampaignArea, StringComparison.OrdinalIgnoreCase))
		{
			return r.Campaign(id) is { Engagements.Count: > 0 } c ? Campaign(r, c, aspect) : null;
		}
		return id >= 1 && id <= r.State.Wars.Count ? War(r, id, aspect) : null;
	}

	/// <summary>
	/// A campaign's view: its land battles' provinces and the provinces that passed between its war's sides from its first
	/// battle's start to its last's end - or today, while one is fought - the pieces of them holding a battle (provinces two
	/// steps apart or nearer, one piece; <see cref="CWikiWarMap.Pieces"/>), the largest and those at least a
	/// <see cref="CWikiWarMap.MainShare"/>th of it; so that ground taken in the same war elsewhere is left out. Null where
	/// the record has no map or none of its battles was fought on land.
	/// </summary>
	public static CWikiMapView? Campaign(CWikiRecord r, CWikiCampaign c, double aspect) =>
		r.Map is { } map && CampaignGround(r, c) is { } ground ? View(CWikiMapPlaces.Of(map), ground, aspect) : null;

	/// <summary>Where a campaign was fought, as <see cref="Campaign"/> frames it; null where the record has no map or it was fought on no land.</summary>
	public static List<int>? CampaignGround(CWikiRecord r, CWikiCampaign c)
	{
		if (r.Map is not { } map || c.Engagements.Count == 0)
		{
			return null;
		}
		HashSet<int> fields = CWikiCampaignMap.Fields(map, c);
		if (fields.Count == 0)
		{
			return null;
		}
		CWikiMapPlaces places = CWikiMapPlaces.Of(map);
		long from = c.Engagements[0].Start, to = c.Battles.All(r.BattleOver) ? c.Engagements.Max(e => e.End) : r.Now;
		HashSet<int> ground = CWikiWarMap.Passed(r, places, c.War, CWikiMapLand.WarEnd(r, c.War), from, to);
		ground.UnionWith(fields);
		List<List<int>> fought = CWikiWarMap.Pieces(places, ground).Where(piece => piece.Any(fields.Contains)).ToList();
		int largest = fought.Max(p => p.Count);
		return fought.Where(p => p.Count * CWikiWarMap.MainShare >= largest).SelectMany(p => p).ToList();
	}

	/// <summary>
	/// A war's view: where it was fought from its declaration to its end or today (<see cref="CWikiVideoPlan.WarSpan"/>,
	/// <see cref="CWikiWarMap.Ground"/>), its main pieces (<see cref="CWikiWarMap.Main"/>). Null where the record has no map
	/// or the war no ground.
	/// </summary>
	public static CWikiMapView? War(CWikiRecord r, int war, double aspect)
	{
		if (r.Map is not { } map)
		{
			return null;
		}
		CWikiMapPlaces places = CWikiMapPlaces.Of(map);
		(long from, long to) = CWikiVideoPlan.WarSpan(r, war);
		HashSet<int> ground = CWikiWarMap.Ground(r, places, war, CWikiMapLand.WarEnd(r, war), from, to);
		return ground.Count == 0 ? null : View(places, CWikiWarMap.Main(places, ground), aspect);
	}

	/// <summary>
	/// The view of some provinces for a film: their boxes' box, grown by <see cref="Margin"/> of its larger side on each
	/// side, at least <see cref="LeastShare"/> of the map's height, shaped to <paramref name="aspect"/> about its middle and
	/// no taller than the world's rows (<see cref="CWikiVideoArea.KeptToRows"/>); null where none is drawn.
	/// </summary>
	public static CWikiMapView? View(CWikiMapPlaces places, IEnumerable<int> provinces, double aspect)
	{
		int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
		foreach (int id in provinces)
		{
			if (!places.Drawn(id))
			{
				continue;
			}
			var shape = places.Shapes[id];
			minX = Math.Min(minX, shape.MinX);
			minY = Math.Min(minY, shape.MinY);
			maxX = Math.Max(maxX, shape.MaxX + 1);
			maxY = Math.Max(maxY, shape.MaxY + 1);
		}
		if (minX == int.MaxValue || places.Height <= 0)
		{
			return null;
		}
		return Fitted(minX, minY, maxX, maxY, places.Width, places.Height, aspect);
	}

	/// <summary>A box of the map grown, held to its least height and the map, and shaped as <see cref="View"/> does.</summary>
	public static CWikiMapView Fitted(double minX, double minY, double maxX, double maxY, int mapWidth, int mapHeight, double aspect)
	{
		double grow = Math.Max(maxX - minX, maxY - minY) * Margin;
		(minX, maxX, minY, maxY) = (minX - grow, maxX + grow, minY - grow, maxY + grow);
		double least = mapHeight * LeastShare;
		if (maxY - minY < least)
		{
			double cy = (minY + maxY) / 2;
			(minY, maxY) = (cy - least / 2, cy + least / 2);
		}
		if (mapWidth > 0 && maxX - minX > mapWidth)
		{
			(minX, maxX) = (0, mapWidth);
		}
		return CWikiVideoArea.KeptToRows(CWikiVideoArea.Shape(minX, minY, maxX, maxY, aspect, mapHeight), aspect, mapHeight);
	}

	/// <summary>
	/// A zoom as a switch or a command gives it, in hundredths (<c>150</c>, or <c>150%</c>): <paramref name="fallback"/> where
	/// none is given; null where what is given is no whole number from <see cref="LeastZoom"/> to <see cref="MostZoom"/>.
	/// </summary>
	public static int? ZoomOf(string? text, int fallback = DefaultZoom)
	{
		if (text is null)
		{
			return fallback;
		}
		string figure = text.Trim().TrimEnd('%');
		return int.TryParse(figure, NumberStyles.None, CultureInfo.InvariantCulture, out int zoom) && zoom >= LeastZoom && zoom <= MostZoom ? zoom : null;
	}

	/// <summary>
	/// The part of the map a film shows, as its choices frame it - the export's, and the dialog's map's, so that the one
	/// shows what the other films: <paramref name="given"/>, a page's view, or else the area named (<see cref="Subject"/>,
	/// <see cref="CWikiVideoArea.View"/>), zoomed about its middle. The world's and a box typed may run past the world's
	/// rows zoomed, as they do unzoomed; a box inside the map's edges is kept inside them. Null where there is no such area.
	/// </summary>
	/// <param name="record">The record a campaign's or a war's area is read from; null where the area names none.</param>
	public static CWikiMapView? Framed(CWikiMapView? given, string area, int zoom, double aspect, CGameState state, CMap map, CWikiRecord? record)
	{
		if ((given ?? (IsSubject(area) ? record is null ? null : Subject(record, area, aspect) : CWikiVideoArea.View(area, state, map, aspect))) is not { } view)
		{
			return null;
		}
		CWikiMapView? box = given is null ? CWikiVideoBox.Parse(area) : null;
		bool unkept = box is not null || given is null && area.Equals("world", StringComparison.OrdinalIgnoreCase);
		CWikiMapView zoomed = Zoomed(view, zoom, aspect, map.Width, map.Height, keptToRows: !unkept);
		return zoom != DefaultZoom && box is { X: >= 0 } b && b.X + b.Width <= map.Width
			? CWikiVideoBox.Inside(zoomed, aspect, map.Width, map.Height) : zoomed;
	}

	/// <summary>
	/// A view zoomed about its middle: <paramref name="zoom"/> hundredths, 200 showing half its width and height, 50 twice
	/// - no wider than the map, moved back onto its rows, and, <paramref name="keptToRows"/>, no taller than the world's
	/// (<see cref="CWikiVideoArea.KeptToRows"/>). At 100 the view as it is.
	/// </summary>
	public static CWikiMapView Zoomed(CWikiMapView view, int zoom, double aspect, int mapWidth, int mapHeight, bool keptToRows)
	{
		if (zoom == DefaultZoom || zoom <= 0)
		{
			return view;
		}
		double w = view.Width * (double)DefaultZoom / zoom, h = view.Height * (double)DefaultZoom / zoom;
		if (mapWidth > 0 && w > mapWidth)
		{
			(w, h) = (mapWidth, h * mapWidth / w);
		}
		double cx = view.X + view.Width / 2.0, cy = view.Y + view.Height / 2.0;
		CWikiMapView zoomed = CWikiVideoArea.Shape(cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2, aspect, mapHeight);
		return keptToRows ? CWikiVideoArea.KeptToRows(zoomed, aspect, mapHeight) : zoomed;
	}
}
