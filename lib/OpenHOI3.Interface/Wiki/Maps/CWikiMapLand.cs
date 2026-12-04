using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// The land of a page's scene from the record (<c>docs/mechanics/wiki.md</c>, section 5a): each province in view its holder
/// at an hour - exact, the record telling every change of hands (<c>province_controller</c>; <see cref="CWikiPocketMap.HolderAt"/>)
/// - its holder's side by the page's rule, and its shade by its side or the page's own; at one hour as a moment's layers,
/// or over a span as the scene's - the land at the span's first hour and its changes after (<see cref="CWikiMapChanges"/>),
/// which a slider's moments take up to each one's hour.
/// </summary>
public static class CWikiMapLand
{
	/// <summary>A side's role: the page's side dark, its enemies' a lighter grey, anyone else's the lightest (<see cref="CWikiMapPainter.Colour(EWikiMapRole)"/>).</summary>
	public static EWikiMapRole RoleOf(int side) => side switch
	{
		1 => EWikiMapRole.EncirclerSide,
		2 => EWikiMapRole.TrappedSide,
		_ => EWikiMapRole.Other,
	};

	/// <summary>A land province's shade by its side's role alone.</summary>
	public static CWikiMapShade BySide(int province, string holder, int side) => CWikiMapShade.Of(RoleOf(side));

	/// <summary>The hour a war ended, or -1 for one still fought.</summary>
	public static long WarEnd(CWikiRecord r, int war)
	{
		CPlaythroughTable ended = r.T("war_ended");
		int row = ended.Where(CWikiRecord.C(ended, "war"), war).FirstOrDefault(-1);
		return row >= 0 ? ended.Hours[row] : -1;
	}

	/// <summary>
	/// A moment of the land at an hour: a fills layer - each sea in view the sea's shade, each land province its shade - and
	/// a borders layer of each land province's holder then and its side, a thin line between provinces.
	/// </summary>
	public static CWikiMapMoment Moment(CWikiRecord r, CWikiMapPlaces places, IEnumerable<int> inView, string caption, long hour,
		Func<string, long, int> side, Func<int, string, int, CWikiMapShade>? shade = null)
	{
		shade ??= BySide;
		var moment = new CWikiMapMoment { Caption = caption, Hour = hour };
		var fills = new CWikiMapFills();
		var borders = new CWikiMapBorders();
		foreach (int province in inView)
		{
			if (places.IsSea(province))
			{
				fills.Shades[province] = CWikiMapShade.Of(EWikiMapRole.Sea);
				continue;
			}
			string holder = CWikiPocketMap.HolderAt(r, province, hour);
			int on = side(holder, hour);
			borders.Holders[province] = holder;
			if (on > 0)
			{
				borders.Sides[province] = on;
			}
			fills.Shades[province] = shade(province, holder, on);
		}
		moment.Layers.Add(fills);
		moment.Layers.Add(borders);
		return moment;
	}

	/// <summary>
	/// The land over a span, as the scene's own layers under every moment: the fills and borders of its first hour, and a
	/// layer of the changes after, to its last hour - a province changing hands, and at each of <paramref name="sideHours"/>
	/// any whose holder's side or shade moved with the wars. A change is written only where something of the province does
	/// change.
	/// </summary>
	public static void Span(CWikiMapScene scene, CWikiRecord r, CWikiMapPlaces places, IEnumerable<int> inView, long from, long to,
		Func<string, long, int> side, IEnumerable<long> sideHours, Func<int, string, int, CWikiMapShade>? shade = null)
	{
		shade ??= BySide;
		CWikiMapMoment first = Moment(r, places, inView, "", from, side, shade);
		var fills = first.Layers.OfType<CWikiMapFills>().Single();
		var borders = first.Layers.OfType<CWikiMapBorders>().Single();
		var land = borders.Holders.Keys.ToList();
		var holders = new Dictionary<int, string>(borders.Holders);
		var sides = land.ToDictionary(p => p, p => borders.Sides.GetValueOrDefault(p));
		var shades = land.ToDictionary(p => p, p => fills.Shades[p]);
		// The changes of hands in the span, and the hours the sides may move; an hour's changes of hands taken before its sides.
		var events = new List<(long Hour, int Province, string Holder)>();
		foreach (int province in land)
		{
			foreach ((long hour, _, string holder) in r.ControlOf(province))
			{
				if (hour > from && hour <= to)
				{
					events.Add((hour, province, holder));
				}
			}
		}
		foreach (long hour in sideHours)
		{
			if (hour > from && hour <= to)
			{
				events.Add((hour, 0, ""));
			}
		}
		var changes = new CWikiMapChanges();
		var touched = new HashSet<int>();
		foreach (var group in events.Select((e, i) => (e, i)).OrderBy(x => x.e.Hour).ThenBy(x => x.i).GroupBy(x => x.e.Hour))
		{
			long hour = group.Key;
			bool all = false;
			touched.Clear();
			foreach (((_, int province, string holder), _) in group)
			{
				if (province == 0)
				{
					all = true;
					continue;
				}
				holders[province] = holder;
				touched.Add(province);
			}
			foreach (int province in all ? land : touched.OrderBy(p => p).ToList())
			{
				string holder = holders[province];
				int on = side(holder, hour);
				CWikiMapShade now = shade(province, holder, on);
				if (on != sides[province] || now != shades[province] || touched.Contains(province))
				{
					sides[province] = on;
					shades[province] = now;
					changes.Items.Add(new CWikiMapChange(hour, province, now, holder, on));
				}
			}
		}
		scene.Layers.Add(fills);
		scene.Layers.Add(borders);
		scene.Layers.Add(changes);
	}

	/// <summary>The front: the line stressed between each two land provinces in view that touch, one held by side 1 and the other by side 2.</summary>
	public static void StressFronts(CWikiMapBorders borders, CWikiMapPlaces places)
	{
		foreach ((int province, int side) in borders.Sides)
		{
			if (side != 1)
			{
				continue;
			}
			foreach (int neighbour in places.Neighbours(province))
			{
				if (borders.Sides.TryGetValue(neighbour, out int other) && other == 2)
				{
					borders.Stress(province, neighbour);
				}
			}
		}
	}

	/// <summary>Each holder's colour the scene names - in its borders, its moments' and its changes - as the game's political map colours its land.</summary>
	public static void ColourHolders(CWikiMapScene scene, CWikiRecord r)
	{
		var named = new HashSet<string>();
		foreach (CWikiMapLayer layer in scene.Layers.Concat(scene.Moments.SelectMany(m => m.Layers)))
		{
			if (layer is CWikiMapBorders borders)
			{
				named.UnionWith(borders.Holders.Values);
			}
			else if (layer is CWikiMapChanges changes)
			{
				named.UnionWith(changes.Items.Select(c => c.Holder));
			}
		}
		foreach (string holder in named.Where(h => h.Length > 0).OrderBy(h => h, StringComparer.Ordinal))
		{
			if (!scene.Countries.ContainsKey(holder) && CWikiPocketMap.CountryColour(r, holder) is { } colour)
			{
				scene.Countries[holder] = colour;
			}
		}
	}
}
