using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A province's location map in its infobox (<c>docs/mechanics/wiki.md</c>, sections 4 and 5a), as an encyclopedia's: the
/// province in the page's subject's red, its neighbours and theirs about it, the land of its holder today dark and the rest
/// light - each province's holder today, as the game holds it.
/// </summary>
public static class CWikiProvinceMap
{
	/// <summary>How many rings of neighbours the view is about: the province's, and theirs.</summary>
	public const int Rings = 2;

	/// <summary>How much wider than its rings a location map is, so that it shows where in its country or sea the province lies.</summary>
	public const double Wider = 2.5;

	public static void AddTo(CWikiRecord r, CWikiPage page, int id)
	{
		if (r.Map is { } map)
		{
			page.InfoboxMap = Scene(r, CWikiMapPlaces.Of(map), id);
		}
	}

	/// <summary>
	/// A province and the rings of its neighbours about it, itself first: a land province's by land alone, so that a sea zone
	/// beside it does not bring in a coast far off; a sea zone's every one.
	/// </summary>
	public static List<int> About(CWikiMapPlaces places, int id, int rings)
	{
		bool land = !places.IsSea(id);
		var seen = new List<int> { id };
		var known = new HashSet<int> { id };
		var ring = new List<int> { id };
		for (int i = 0; i < rings; i++)
		{
			var next = new List<int>();
			foreach (int province in ring)
			{
				foreach (int neighbour in places.Neighbours(province))
				{
					if ((!land || !places.IsSea(neighbour)) && known.Add(neighbour))
					{
						next.Add(neighbour);
						seen.Add(neighbour);
					}
				}
			}
			ring = next;
		}
		return seen;
	}

	public static CWikiMapScene? Scene(CWikiRecord r, CWikiMapPlaces places, int id)
	{
		if (!places.Drawn(id))
		{
			return null;
		}
		CWikiWords w = r.Words;
		CWikiMapView view = places.Grown(places.View(About(places, id, Rings).Where(places.Drawn)), Wider);
		if (view.Width == 0)
		{
			return null;
		}
		long now = r.State.TotalHours;
		string holder = places.IsSea(id) ? "" : CWikiPocketMap.HolderAt(r, id, now);
		int Side(string tag, long hour) => holder.Length > 0 && tag == holder ? 1 : 0;
		CWikiMapShade Shade(int province, string tag, int side) => province == id ? CWikiMapShade.Of(EWikiMapRole.Encircled) : CWikiMapLand.BySide(province, tag, side);
		var scene = new CWikiMapScene { View = view, Mode = EWikiMapMode.Mixed };
		CWikiMapMoment moment = CWikiMapLand.Moment(r, places, places.InView(view), holder.Length > 0
				? w.Text("WIKI_PROVINCE_MAP_CAPTION", "Location of $NAME$, and the land as held on $DATE$", ("NAME", r.Province(id)), ("DATE", w.Date(now)))
				: w.Text("WIKI_PROVINCE_MAP_CAPTION_SEA", "Location of $NAME$", ("NAME", r.Province(id))),
			now, Side, Shade);
		if (places.IsSea(id))
		{
			// A sea zone is the subject's too: shaded over the sea's.
			moment.Layers.OfType<CWikiMapFills>().Single().Shades[id] = CWikiMapShade.Of(EWikiMapRole.Encircled);
		}
		scene.Moments.Add(moment);
		if (holder.Length > 0)
		{
			scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), w.Text("WIKI_MAP_KEY_HELD_BY", "Held by $C$", ("C", r.Country(holder)))));
		}
		CWikiMapLand.ColourHolders(scene, r);
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Encircled), r.Province(id)));
		if (holder.Length > 0)
		{
			scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), w.Text("WIKI_MAP_KEY_HELD_BY", "Held by $C$", ("C", r.Country(holder)))));
		}
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Other), w.Text("WIKI_POCKET_MAP_KEY_OTHER", "Others")));
		return scene;
	}
}
