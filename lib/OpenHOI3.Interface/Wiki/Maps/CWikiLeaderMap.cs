using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Leaders;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// Where a commander fought, on a map in the infobox (<c>docs/mechanics/wiki.md</c>, sections 4 and 5a): his battles
/// (<see cref="CWikiRecord.LeaderBattles"/>) marked by how each went for his camp, the road of each unit while he
/// commanded it (<c>unit_leader</c>, <c>unit_moved</c>), and the counter of the unit he commands now where it stands; over
/// the land as held on his last day of service, or today, shaded by each holder's side toward his country.
/// </summary>
public static class CWikiLeaderMap
{
	/// <summary>The infobox's map, from the game's map and the commands the page has worked out; nothing where the Wiki has no map or he no place.</summary>
	public static void AddTo(CWikiRecord r, CWikiPage page, int id, IReadOnlyList<(int Unit, long From, long To)> commands, long leftAt)
	{
		if (r.Map is { } map)
		{
			page.InfoboxMap = Scene(r, CWikiMapPlaces.Of(map), id, commands, leftAt);
		}
	}

	/// <summary>
	/// A command's road: where the unit stood as he took it, then each province it came to until he left it - or until his
	/// service ended, or today, for one he holds (<paramref name="end"/>); a wing's bases alone, as its own map's
	/// (<see cref="CWikiUnitMap.Steps"/>).
	/// </summary>
	public static List<int> Road(CWikiRecord r, int unit, long from, long to, long end)
	{
		long until = to >= 0 ? to : end;
		var road = CWikiUnitMap.Steps(r, unit, r.UnitKind(unit) == OpenHOI3.Sim.Units.EUnitKind.Air, r.State.TotalHours);
		var provinces = new List<int>();
		int at = road.LastOrDefault(step => step.Hour <= from).Province;
		if (at > 0)
		{
			provinces.Add(at);
		}
		foreach ((long hour, int province) in road)
		{
			if (hour > from && hour <= until && province > 0 && (provinces.Count == 0 || provinces[^1] != province))
			{
				provinces.Add(province);
			}
		}
		return provinces;
	}

	public static CWikiMapScene? Scene(CWikiRecord r, CWikiMapPlaces places, int id, IReadOnlyList<(int Unit, long From, long To)> commands, long leftAt)
	{
		if (!r.State.Leaders.TryGetValue(id, out CLeader? leader))
		{
			return null;
		}
		CWikiWords w = r.Words;
		string tag = leader.Country?.Value ?? "";
		long end = leftAt >= 0 ? leftAt : r.State.TotalHours;
		var battles = r.LeaderBattles(id).Select(p => (Battle: p.Key, p.Value.Camp)).OrderBy(b => r.Eng(b.Battle).Start).ThenBy(b => b.Battle).ToList();
		var roads = commands.Select(c => Road(r, c.Unit, c.From, c.To, end).Where(places.Drawn).ToList()).Where(road => road.Count > 1).ToList();
		// The unit he commands now, where it stands.
		int now = leftAt < 0 && leader.Unit is { } unit ? unit.Id : 0;
		int nowAt = now != 0 ? r.LastPlace(now) : 0;
		var provinces = battles.Select(b => r.Eng(b.Battle).Province).Concat(roads.SelectMany(road => road)).Append(nowAt).Where(places.Drawn).ToList();
		if (provinces.Count == 0)
		{
			return null;
		}
		CWikiMapView view = places.View(provinces);
		if (view.Width == 0)
		{
			return null;
		}
		var alignment = new CWikiMapAlignment(r, tag);
		var scene = new CWikiMapScene { View = view };
		string name = r.Leader(id);
		CWikiMapMoment moment = CWikiMapLand.Moment(r, places, places.InView(view), roads.Count > 0
				? w.Text("WIKI_LEADER_MAP_CAPTION_ROADS", "Where $NAME$ fought, the roads of the commands held, and the land as held on $DATE$", ("NAME", name), ("DATE", w.Date(end)))
				: w.Text("WIKI_LEADER_MAP_CAPTION", "Where $NAME$ fought, and the land as held on $DATE$", ("NAME", name), ("DATE", w.Date(end))),
			end, alignment.Side);
		if (roads.Count > 0)
		{
			var paths = new CWikiMapItems<CWikiMapPath>();
			foreach (List<int> road in roads)
			{
				paths.Items.AddRange(places.Paths(road, null, CWikiUnitMap.Road, false));
			}
			moment.Layers.Add(paths);
		}
		var marks = new CWikiMapItems<CWikiMapMarker>();
		List<int> outcomes = CWikiMapBattles.Marks(marks, r, places, battles);
		if (places.Drawn(nowAt))
		{
			marks.Items.Add(new CWikiMapMarker
			{
				At = places.Point(nowAt),
				Type = r.CounterTypeNow(now),
				Shade = CWikiPocketMap.CountryColour(r, tag) ?? CWikiMapShade.Of(EWikiMapRole.EncirclerSide),
				Link = new CWikiAddress(EWikiKind.Unit, now.ToString()),
			});
		}
		moment.Layers.Add(marks);
		scene.Moments.Add(moment);

		string own = w.Text("WIKI_MAP_KEY_OWN_SIDE", "$C$ and allies", ("C", r.Country(tag)));
		string enemies = w.Text("WIKI_MAP_KEY_ENEMIES", "$C$'s enemies", ("C", r.Country(tag)));
		scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), own));
		scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), enemies));
		CWikiMapLand.ColourHolders(scene, r);
		CWikiUnitMap.Legend(scene, own, enemies, w);
		if (roads.Count > 0)
		{
			scene.Legend.Add((CWikiUnitMap.Road, w.Text("WIKI_MAP_KEY_COMMAND_ROADS", "Roads of the commands held")));
		}
		foreach (int outcome in outcomes.OrderBy(o => o == CWikiMapBattles.Ongoing ? 9 : o))
		{
			scene.Legend.Add((CWikiMapBattles.Shade(outcome), CWikiMapBattles.Words(w, outcome)));
		}
		return scene;
	}
}
