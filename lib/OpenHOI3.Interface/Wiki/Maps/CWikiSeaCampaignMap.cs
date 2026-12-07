using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A campaign at sea's map, in its infobox (<c>docs/mechanics/wiki.md</c>, sections 4 and 5a): the sea zones its battles
/// were fought in, shaded apart from the rest of the sea, and its battles marked where they were fought - a mark for each
/// zone and how its battles went, by the side that won them, their count under it - over the land about them as held as
/// it ended, or today while it is fought, each holder by its side in the war. Framed about the zones the short way round
/// the map (<see cref="CWikiMapSeam"/>). No men and no stacks: a campaign at sea has no front to count them at.
/// </summary>
public static class CWikiSeaCampaignMap
{
	/// <summary>The shade of a sea zone fought in: a lighter, bluer sea than the rest.</summary>
	public static readonly CWikiMapShade Fought = CWikiMapShade.Colour(82, 110, 140);

	/// <summary>The shade of a mark of battles neither side won: a pale one, apart from every faction's colour - the Axis's is a grey.</summary>
	public static readonly CWikiMapShade Neither = CWikiMapShade.Colour(226, 226, 214);

	/// <summary>How its battles went: won by the first side, by the second, neither, or still fought.</summary>
	public const int WonBy1 = 1, WonBy2 = 2, Undecided = 3, Ongoing = 0;

	/// <summary>
	/// The scene of a campaign at sea, its sides named and led as its page names them; null where the Wiki has no map or none
	/// of its zones is drawn.
	/// </summary>
	public static CWikiMapScene? Scene(CWikiRecord r, CWikiCampaign c, CWikiCampaignSides sides)
	{
		if (r.Map is not { } map)
		{
			return null;
		}
		CWikiMapPlaces places = CWikiMapPlaces.Of(map);
		var zones = c.Battles.Select(b => r.Eng(b).Province).Where(places.Drawn).Distinct().OrderBy(z => z).ToList();
		if (zones.Count == 0)
		{
			return null;
		}
		CWikiMapView view = places.View(zones);
		if (view.Width == 0)
		{
			return null;
		}
		CWikiWords w = r.Words;
		long opened = c.Engagements[0].Start;
		string lead1 = sides.Lead1, lead2 = sides.Lead2;
		bool going = !c.Battles.All(r.BattleOver);
		long hour = going ? r.Now : c.Engagements.Max(e => e.End);
		var spans = r.WarSpans(c.War);
		int SideAt(string holder, long at) => holder.Length > 0 && spans.TryGetValue(holder, out var member) && CWikiRecord.InWarAt(member.Spans, at)
			? r.SideAt(c.War, holder, at) : 0;

		(CWikiMapShade shade1, CWikiMapShade shade2) = CWikiMapFactions.Of(r, lead1, lead2, new[] { hour, opened });
		var scene = new CWikiMapScene { View = view, Mode = EWikiMapMode.Mixed, FactionTint = CWikiMapFactions.Tint, NeutralFade = CWikiMapFactions.Fade };
		CWikiMapMoment moment = CWikiMapLand.Moment(r, places, places.InView(view),
			w.Text("WIKI_SEA_CAMPAIGN_MAP", "Map of the naval encounters, as of $DATE$", ("DATE", w.ShortDate(hour))), hour, SideAt);
		CWikiMapFills fills = moment.Layers.OfType<CWikiMapFills>().First();
		foreach (int zone in zones)
		{
			fills.Shades[zone] = Fought;
		}

		// Its battles: a mark for each zone and how its battles there went, their count under it where more than one - each
		// battle's page its link where one, the zone's where more.
		int Outcome(int battle)
		{
			int victor = r.Victor(battle);
			if (victor == 0)
			{
				return r.BattleOver(battle) ? Undecided : Ongoing;
			}
			int side = r.SideAt(c.War, r.CampCountries(battle, victor).FirstOrDefault() ?? "", r.Eng(battle).Start);
			return side is 1 or 2 ? side : Undecided;
		}
		var marks = new CWikiMapItems<CWikiMapMarker>();
		var shown = new List<int>();
		foreach (var group in c.Battles.Select(b => (Battle: b, Zone: r.Eng(b).Province, Outcome: Outcome(b))).Where(b => places.Drawn(b.Zone))
			.GroupBy(b => (b.Zone, b.Outcome)).OrderBy(g => g.Key.Outcome).ThenBy(g => g.Key.Zone))
		{
			int count = group.Count();
			marks.Items.Add(new CWikiMapMarker
			{
				At = places.Point(group.Key.Zone, view),
				Shade = Shade(group.Key.Outcome, shade1, shade2),
				Label = count > 1 ? CWikiWords.Figure(count) : "",
				Link = count == 1 ? new CWikiAddress(EWikiKind.Battle, group.First().Battle.ToString())
					: new CWikiAddress(EWikiKind.Province, group.Key.Zone.ToString()),
			});
			if (!shown.Contains(group.Key.Outcome))
			{
				shown.Add(group.Key.Outcome);
			}
		}
		moment.Layers.Add(marks);
		scene.Moments.Add(moment);

		string sideName1 = sides.Label(1), sideName2 = sides.Label(2);
		scene.Sides.Add((shade1, sideName1));
		scene.Sides.Add((shade2, sideName2));
		CWikiMapLand.ColourHolders(scene, r);
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), sideName1));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), sideName2));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Other), w.Text("WIKI_POCKET_MAP_KEY_OTHER", "Others")));
		scene.Legend.Add((Fought, w.Text("WIKI_MAP_KEY_ZONES_FOUGHT", "Sea zones fought in")));
		foreach (int outcome in shown.OrderBy(o => o == Ongoing ? 9 : o))
		{
			scene.Legend.Add((Shade(outcome, shade1, shade2), outcome switch
			{
				WonBy1 => w.Text("WIKI_MAP_KEY_WON_BY", "Battle won by $SIDE$", ("SIDE", sides.Noun(1))),
				WonBy2 => w.Text("WIKI_MAP_KEY_WON_BY", "Battle won by $SIDE$", ("SIDE", sides.Noun(2))),
				_ => CWikiMapBattles.Words(w, outcome == Undecided ? CWikiMapBattles.Undecided : CWikiMapBattles.Ongoing),
			}));
		}
		return scene;
	}

	/// <summary>A mark's shade: a side's win its side's colour, as the factions colour them; neither's pale; still fought yellow.</summary>
	private static CWikiMapShade Shade(int outcome, CWikiMapShade side1, CWikiMapShade side2) => outcome switch
	{
		WonBy1 => side1,
		WonBy2 => side2,
		Undecided => Neither,
		_ => CWikiMapBattles.Shade(CWikiMapBattles.Ongoing),
	};
}
