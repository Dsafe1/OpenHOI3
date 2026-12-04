using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A country's land on maps (<c>docs/mechanics/wiki.md</c>, sections 4 and 5a): in its infobox, the land it holds today -
/// or its last, for one that holds none - as an encyclopedia's location map; and, where it once held more, a strip of its
/// land at its largest beside today's. Its land is the page's subject, red; the rest shaded by each holder's side toward it
/// then. Each count of provinces is exact, every change of hands being told (<see cref="CWikiMapExtent"/>). A map shows the
/// main body of its land - that about its capital, or its largest piece - where its land lies scattered over the world; its
/// count is of all of it.
/// </summary>
public static class CWikiCountryMap
{
	/// <summary>The infobox's map, and the section of its land at its largest; nothing where the Wiki has no map or the country never held land.</summary>
	public static void AddTo(CWikiRecord r, CWikiPage page, string tag)
	{
		if (r.Map is not { } map)
		{
			return;
		}
		(CWikiMapScene? infobox, CWikiMapScene? largest) = Scenes(r, CWikiMapPlaces.Of(map), tag);
		page.InfoboxMap = infobox;
		if (largest is not null)
		{
			var section = new CWikiSection(r.Words.Text("WIKI_SECTION_TERRITORY", "Territory"));
			section.Blocks.Add(new CWikiBlock { MapStrip = CWikiMapStrip.Of(largest) });
			page.Sections.Add(section);
		}
	}

	/// <summary>A country's land provinces at an hour, each its holder then.</summary>
	public static List<int> LandAt(CWikiRecord r, string tag, long hour)
	{
		var land = new List<int>();
		for (int id = 1; id < r.State.Provinces.Count; id++)
		{
			if (!r.State.Province(id).IsSea && CWikiPocketMap.HolderAt(r, id, hour) == tag)
			{
				land.Add(id);
			}
		}
		return land;
	}

	/// <summary>
	/// The main body of some land: the provinces joined by land to <paramref name="capital"/> where it is among them, else the
	/// largest such piece - the lowest id first among equals.
	/// </summary>
	public static List<int> Body(CWikiMapPlaces places, IReadOnlyCollection<int> land, int capital)
	{
		var set = land.ToHashSet();
		var done = new HashSet<int>();
		List<int>? best = null;
		foreach (int start in set.Contains(capital) ? new[] { capital }.Concat(land) : land)
		{
			if (!done.Add(start))
			{
				continue;
			}
			var piece = new List<int> { start };
			for (int i = 0; i < piece.Count; i++)
			{
				foreach (int neighbour in places.Neighbours(piece[i]))
				{
					if (set.Contains(neighbour) && done.Add(neighbour))
					{
						piece.Add(neighbour);
					}
				}
			}
			if (start == capital)
			{
				return piece;
			}
			if (best is null || piece.Count > best.Count)
			{
				best = piece;
			}
		}
		return best ?? new List<int>();
	}

	public static (CWikiMapScene? Infobox, CWikiMapScene? Largest) Scenes(CWikiRecord r, CWikiMapPlaces places, string tag)
	{
		CWikiWords w = r.Words;
		long now = r.State.TotalHours;
		var extent = CWikiMapExtent.Of(r).Of(tag, r.Began, now);
		if (extent.LastHeld < 0)
		{
			return (null, null);
		}
		int capital = r.State.Country(new CCountryTag(tag))?.Capital ?? 0;
		bool holding = extent.Now > 0;
		long lastHour = holding ? now : extent.LastHeld;
		List<int> last = LandAt(r, tag, lastHour);
		var alignment = new CWikiMapAlignment(r, tag);
		CWikiMapShade Shade(int province, string holder, int side) => holder == tag ? CWikiMapShade.Of(EWikiMapRole.Encircled) : CWikiMapLand.BySide(province, holder, side);
		string Provinces(int n) => w.Counted(n, "WIKI_N_PROVINCES", "province", "provinces");
		string lastCaption = holding
			? w.Text("WIKI_COUNTRY_MAP_NOW", "Its land on $DATE$: $N$", ("DATE", w.Date(lastHour)), ("N", Provinces(last.Count)))
			: w.Text("WIKI_COUNTRY_MAP_LAST", "Its last land, $DATE$: $N$", ("DATE", w.Date(lastHour)), ("N", Provinces(last.Count)));

		CWikiMapScene? Scene(IEnumerable<int> body, params (string Caption, long Hour)[] moments)
		{
			CWikiMapView view = places.View(body.Where(places.Drawn));
			if (view.Width == 0)
			{
				return null;
			}
			var scene = new CWikiMapScene { View = view, Mode = EWikiMapMode.Political };
			List<int> inView = places.InView(view);
			foreach ((string caption, long hour) in moments)
			{
				scene.Moments.Add(CWikiMapLand.Moment(r, places, inView, caption, hour, alignment.Side, Shade));
			}
			string name = r.Country(tag);
			scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), w.Text("WIKI_MAP_KEY_OWN_SIDE", "$C$ and allies", ("C", name))));
			scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), w.Text("WIKI_MAP_KEY_ENEMIES", "$C$'s enemies", ("C", name))));
			CWikiMapLand.ColourHolders(scene, r);
			scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Encircled), w.Text("WIKI_MAP_KEY_LAND_OF", "$C$'s land", ("C", name))));
			CWikiUnitMap.Legend(scene, w.Text("WIKI_MAP_KEY_ALLIES", "Its allies"), w.Text("WIKI_MAP_KEY_ITS_ENEMIES", "Its enemies"), w);
			return scene;
		}

		CWikiMapScene? infobox = Scene(Body(places, last, capital), (lastCaption, lastHour));
		// At its largest, beside its last, where it once held more than it does at the end.
		CWikiMapScene? largest = null;
		if (extent.Largest > last.Count)
		{
			List<int> most = LandAt(r, tag, extent.LargestAt);
			largest = Scene(Body(places, most, capital).Concat(Body(places, last, capital)),
				(w.Text("WIKI_COUNTRY_MAP_LARGEST", "At its largest, $DATE$: $N$", ("DATE", w.Date(extent.LargestAt)), ("N", Provinces(most.Count))), extent.LargestAt),
				(lastCaption, lastHour));
		}
		return (infobox, largest);
	}
}
