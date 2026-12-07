using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A unit's war on a map (<c>docs/mechanics/wiki.md</c>, sections 4 and 5a): its road - each province the record saw it in
/// (<c>unit_moved</c>), a wing's bases alone - where it began and where its service ended, and its battles, marked by how
/// each went for it; over the land as held, shaded by each holder's side toward its country. Two scenes of one view: the
/// infobox's, of one moment - the whole road, at its service's end or now - and the slider's, a moment at each change of
/// its province, what is keyed by time cut at each one's hour.
/// </summary>
public static class CWikiUnitMap
{
	/// <summary>Where it began: white. Where its service ended: near black.</summary>
	public static readonly CWikiMapShade Began = CWikiMapShade.Colour(250, 250, 250), Ended = CWikiMapShade.Colour(24, 24, 24);

	/// <summary>The road's shade: the page's subject's, red.</summary>
	public static readonly CWikiMapShade Road = CWikiMapShade.Of(EWikiMapRole.Encircled);

	/// <summary>The infobox's map and the slider's, built from the game's map; nothing where the Wiki has no map or the unit no place.</summary>
	public static void AddTo(CWikiRecord r, CWikiPage page, int id)
	{
		if (r.Map is not { } map)
		{
			return;
		}
		(CWikiMapScene? overview, CWikiMapScene? service) = Scenes(r, CWikiMapPlaces.Of(map), id);
		page.InfoboxMap = overview;
		if (service is not null)
		{
			var section = new CWikiSection(r.Words.Text("WIKI_SECTION_UNIT_MAP", "Its service on the map"));
			section.Blocks.Add(new CWikiBlock { MapSlider = service });
			page.Sections.Add(section);
		}
	}

	/// <summary>
	/// A unit's road as its map draws it, each step the hour it came: every province the record saw it in, the same one twice
	/// running once; for a wing, the bases it stood at a day or more at a time (<see cref="CWikiUnitPage.AddBases"/>), its
	/// flights on missions left out.
	/// </summary>
	public static List<(long Hour, int Province)> Steps(CWikiRecord r, int id, bool air, long end)
	{
		var road = r.Road(id).Where(step => step.Province > 0).ToList();
		var steps = new List<(long Hour, int Province)>();
		for (int i = 0; i < road.Count; i++)
		{
			if (air && (i + 1 < road.Count ? road[i + 1].Hour : end) - road[i].Hour < CGameState.HoursPerDay)
			{
				continue;
			}
			if (steps.Count == 0 || steps[^1].Province != road[i].Province)
			{
				steps.Add(road[i]);
			}
		}
		return steps;
	}

	/// <summary>
	/// The unit's battles, each with the camp it fought in: every battle one of its rows (<c>battle_unit</c>) is in.
	/// </summary>
	public static List<(int Battle, int Camp)> Battles(CWikiRecord r, int id)
	{
		CPlaythroughTable rows = r.T("battle_unit");
		var battles = new Dictionary<int, int>();
		foreach (int row in rows.Where(CWikiRecord.C(rows, "unit"), id))
		{
			int engagement = rows[row, CWikiRecord.C(rows, "battle")];
			if (r.IsEngagement(engagement))
			{
				battles.TryAdd(r.BattleOf(engagement), r.UnitCamp(rows, row));
			}
		}
		return battles.Select(p => (p.Key, p.Value)).OrderBy(b => r.Eng(b.Key).Start).ThenBy(b => b.Key).ToList();
	}

	/// <summary>
	/// The unit's two scenes: the infobox's overview and the slider's steps - the second none where it stood in one place
	/// alone; both none where the record has no place of it on the map.
	/// </summary>
	public static (CWikiMapScene? Overview, CWikiMapScene? Service) Scenes(CWikiRecord r, CWikiMapPlaces places, int id)
	{
		CPlaythroughTable created = r.T("unit_created"), removed = r.T("unit_removed"), owners = r.T("unit_owner");
		int c = created.Where(CWikiRecord.C(created, "unit"), id).FirstOrDefault(-1);
		if (c < 0)
		{
			return (null, null);
		}
		CWikiWords w = r.Words;
		var kind = (EUnitKind)created[c, CWikiRecord.C(created, "kind")];
		int gone = removed.Where(CWikiRecord.C(removed, "unit"), id).FirstOrDefault(-1);
		long goneAt = gone >= 0 ? removed.Hours[gone] : -1;
		long end = goneAt >= 0 ? goneAt : r.Now;
		int lostAt = gone >= 0 ? removed[gone, CWikiRecord.C(removed, "province")] : 0;
		var reason = gone >= 0 ? (EUnitRemoval)removed[gone, CWikiRecord.C(removed, "reason")] : EUnitRemoval.Unknown;
		int handed = owners.Where(CWikiRecord.C(owners, "unit"), id).LastOrDefault(-1);
		string owner = handed >= 0 ? r.Text(owners[handed, CWikiRecord.C(owners, "to")]) : r.Text(created[c, CWikiRecord.C(created, "owner")]);
		bool air = kind == EUnitKind.Air;

		var steps = Steps(r, id, air, end).Where(step => places.Drawn(step.Province)).ToList();
		var battles = Battles(r, id);
		int endedAt = places.Drawn(lostAt) ? lostAt : 0;
		var provinces = steps.Select(s => s.Province).Concat(battles.Select(b => r.Eng(b.Battle).Province)).Append(endedAt).Where(places.Drawn).ToList();
		if (provinces.Count == 0)
		{
			return (null, null);
		}
		CWikiMapView view = places.View(provinces);
		if (view.Width == 0)
		{
			return (null, null);
		}
		List<int> inView = places.InView(view);
		var alignment = new CWikiMapAlignment(r, owner);
		string counter = r.CounterTypeNow(id);
		CWikiMapShade plate = CWikiPocketMap.CountryColour(r, owner) ?? CWikiMapShade.Of(EWikiMapRole.EncirclerSide);

		// The overview: the whole road over the land as held at its end, where it began and ended, its battles.
		var overview = new CWikiMapScene { View = view };
		CWikiMapMoment moment = CWikiMapLand.Moment(r, places, inView,
			air ? w.Text("WIKI_UNIT_MAP_CAPTION_AIR", "Its bases and battles, and the land as held on $DATE$", ("DATE", w.Date(end)))
				: w.Text("WIKI_UNIT_MAP_CAPTION", "Its road and battles, and the land as held on $DATE$", ("DATE", w.Date(end))),
			end, alignment.Side);
		var road = new CWikiMapItems<CWikiMapPath>();
		road.Items.AddRange(places.Paths(view, steps.Select(s => s.Province).ToList(), null, Road, false));
		moment.Layers.Add(road);
		var marks = new CWikiMapItems<CWikiMapMarker>();
		if (steps.Count > 0)
		{
			marks.Items.Add(new CWikiMapMarker { At = places.Point(steps[0].Province, view), Shade = Began });
		}
		List<int> outcomes = CWikiMapBattles.Marks(marks, r, places, view, battles);
		if (goneAt >= 0 && (endedAt != 0 || steps.Count > 0))
		{
			marks.Items.Add(new CWikiMapMarker { At = places.Point(endedAt != 0 ? endedAt : steps[^1].Province, view), Shade = Ended });
		}
		else if (goneAt < 0 && steps.Count > 0)
		{
			marks.Items.Add(new CWikiMapMarker { At = places.Point(steps[^1].Province, view), Type = counter, Shade = plate });
		}
		moment.Layers.Add(marks);
		overview.Moments.Add(moment);
		Finish(overview, r, owner, air, steps.Count > 0, goneAt >= 0, outcomes);

		// The slider: a moment at each step, the land changing under it, the road so far, its counter where it stood then.
		if (steps.Count < 2)
		{
			return (overview, null);
		}
		var service = new CWikiMapScene { View = view };
		CWikiMapLand.Span(service, r, places, inView, steps[0].Hour, Math.Max(end, steps[^1].Hour), alignment.Side, alignment.Hours);
		var timedRoad = new CWikiMapItems<CWikiMapPath>();
		timedRoad.Items.AddRange(places.Paths(view, steps.Select(s => s.Province).ToList(), steps.Select(s => s.Hour).ToList(), Road, true));
		service.Layers.Add(timedRoad);
		var timed = new CWikiMapItems<CWikiMapMarker>();
		timed.Items.Add(new CWikiMapMarker { At = places.Point(steps[0].Province, view), Shade = Began, From = steps[0].Hour });
		List<int> timedOutcomes = CWikiMapBattles.TimedMarks(timed, r, places, view, battles);
		for (int i = 0; i < steps.Count; i++)
		{
			long to = i + 1 < steps.Count ? steps[i + 1].Hour : goneAt >= 0 ? goneAt : long.MaxValue;
			if (to > steps[i].Hour)
			{
				timed.Items.Add(new CWikiMapMarker { At = places.Point(steps[i].Province, view), Type = counter, Shade = plate, From = steps[i].Hour, To = to });
			}
		}
		if (goneAt >= 0)
		{
			timed.Items.Add(new CWikiMapMarker { At = places.Point(endedAt != 0 ? endedAt : steps[^1].Province, view), Shade = Ended, From = goneAt });
		}
		service.Layers.Add(timed);
		string fate = gone < 0 ? ""
			: endedAt != 0 ? w.Text("WIKI_FATE", "$WHY$ at $PLACE$, $DATE$", ("WHY", CWikiUnitPage.Why(w, reason)), ("PLACE", r.Province(endedAt)), ("DATE", w.Date(goneAt)))
			: w.Text("WIKI_FATE_NOWHERE", "$WHY$, $DATE$", ("WHY", CWikiUnitPage.Why(w, reason)), ("DATE", w.Date(goneAt)));
		for (int i = 0; i < steps.Count; i++)
		{
			bool last = i == steps.Count - 1 && goneAt >= 0 && goneAt <= steps[i].Hour;
			service.Moments.Add(new CWikiMapMoment
			{
				Hour = steps[i].Hour,
				Caption = last ? fate : w.Text("WIKI_UNIT_MAP_STEP", "$DATE$: $PLACE$", ("DATE", w.Date(steps[i].Hour)), ("PLACE", r.Province(steps[i].Province))),
			});
		}
		if (goneAt > steps[^1].Hour)
		{
			service.Moments.Add(new CWikiMapMoment { Hour = goneAt, Caption = fate });
		}
		Finish(service, r, owner, air, true, goneAt >= 0, timedOutcomes);
		return (overview, service);
	}

	/// <summary>
	/// A unit's scene's sides - its country and those on its side, and their enemies - each holder's colour, and the legend:
	/// the roles the land shows, the road, where it began and ended, and the battles' outcomes shown.
	/// </summary>
	public static void Finish(CWikiMapScene scene, CWikiRecord r, string owner, bool air, bool road, bool ended, IEnumerable<int> outcomes)
	{
		CWikiWords w = r.Words;
		string own = w.Text("WIKI_MAP_KEY_OWN_SIDE", "$C$ and allies", ("C", r.Country(owner)));
		string enemies = w.Text("WIKI_MAP_KEY_ENEMIES", "$C$'s enemies", ("C", r.Country(owner)));
		scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), own));
		scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), enemies));
		CWikiMapLand.ColourHolders(scene, r);
		Legend(scene, own, enemies, w);
		if (road)
		{
			scene.Legend.Add((Road, air ? w.Text("WIKI_MAP_KEY_BASES", "Its bases") : w.Text("WIKI_MAP_KEY_ROAD", "Its road")));
			scene.Legend.Add((Began, w.Text("WIKI_MAP_KEY_BEGAN", "Where it began")));
		}
		if (ended)
		{
			scene.Legend.Add((Ended, w.Text("WIKI_MAP_KEY_ENDED", "Where its service ended")));
		}
		foreach (int outcome in outcomes.OrderBy(o => o == CWikiMapBattles.Ongoing ? 9 : o))
		{
			scene.Legend.Add((CWikiMapBattles.Shade(outcome), CWikiMapBattles.Words(w, outcome)));
		}
	}

	/// <summary>The legend's entries for the land's roles any moment of a scene shows - in its fills, or its changes - in the sides' order, then others.</summary>
	public static void Legend(CWikiMapScene scene, string own, string enemies, CWikiWords w)
	{
		var roles = new HashSet<EWikiMapRole>();
		foreach (CWikiMapLayer layer in scene.Layers.Concat(scene.Moments.SelectMany(m => m.Layers)))
		{
			if (layer is CWikiMapFills fills)
			{
				roles.UnionWith(fills.Shades.Values.Where(s => !s.Own).Select(s => s.Role));
			}
			else if (layer is CWikiMapChanges changes)
			{
				roles.UnionWith(changes.Items.Where(ch => !ch.Shade.Own).Select(ch => ch.Shade.Role));
			}
		}
		if (roles.Contains(EWikiMapRole.EncirclerSide))
		{
			scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), own));
		}
		if (roles.Contains(EWikiMapRole.TrappedSide))
		{
			scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), enemies));
		}
		if (roles.Contains(EWikiMapRole.Other))
		{
			scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Other), w.Text("WIKI_POCKET_MAP_KEY_OTHER", "Others")));
		}
	}
}
