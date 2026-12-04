using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A campaign's maps (<c>docs/mechanics/wiki.md</c>, sections 4 and 5a): the land about its battles at its start, at the
/// month's turn of its most men and at its end - each province shaded by its holder's side in the campaign's war then,
/// the front stressed where the sides' land meets - and over each side's land its men in the provinces of the campaign's
/// battles and beside them, as the record counted them at a month's turn, whose date the caption gives.
/// </summary>
public static class CWikiCampaignMap
{
	/// <summary>How high a side's figure's capitals stand, in the view's height: a twelfth.</summary>
	public const int LabelShare = 12;

	/// <summary>A month's turn further than this from a moment counts no men for it: a month and a day.</summary>
	private const long TurnReach = 32 * Sim.CGameState.HoursPerDay;

	/// <summary>The scene of a campaign, or null where the Wiki has no map or none of its battles was fought on land.</summary>
	public static CWikiMapScene? Scene(CWikiRecord r, CWikiCampaign c)
	{
		if (r.Map is not { } map)
		{
			return null;
		}
		var fields = c.Engagements.Where(e => e.Kind == ECombatKind.Land && e.Province > 0 && e.Province < map.Shapes.Count
			&& !map.Shapes[e.Province].IsEmpty && !map.IsSea(e.Province)).Select(e => e.Province).ToHashSet();
		if (fields.Count == 0)
		{
			return null;
		}
		// Where the men are counted: the battles' provinces and the land beside them, where their attackers stood.
		var area = new HashSet<int>(fields);
		foreach (int field in fields)
		{
			area.UnionWith(map.Neighbours[field].Where(n => n > 0 && n < map.Shapes.Count && !map.IsSea(n)));
		}
		CWikiMapView view = CWikiMapPainter.View(map, fields);
		if (view.Width == 0)
		{
			return null;
		}
		CWikiWords w = r.Words;
		Dictionary<string, int> sides = r.WarSides(c.War);
		string lead1 = c.First, lead2 = c.Second;
		if (sides.GetValueOrDefault(lead1) == 2 || sides.GetValueOrDefault(lead2) == 1)
		{
			(lead1, lead2) = (lead2, lead1);
		}
		var spans = r.WarSpans(c.War);
		int SideAt(string holder, long hour) => holder.Length > 0 && sides.TryGetValue(holder, out int side)
			&& (!spans.TryGetValue(holder, out var member) || CWikiRecord.InWarAt(member.Spans, hour)) ? side : 0;
		bool going = !c.Battles.All(r.BattleOver);
		long from = c.Engagements[0].Start, to = going ? r.State.TotalHours : c.Engagements.Max(e => e.End);

		// The men a side at each month's turn about the campaign, its land units in the area.
		List<long> turns = CWikiMapMen.Turns(r, from - TurnReach, to + TurnReach);
		var men = new Dictionary<long, long[]>();
		foreach (long turn in turns)
		{
			var at = new long[2];
			foreach ((int unit, string owner, int province, long count) in CWikiMapMen.At(r, turn))
			{
				int side = SideAt(owner, turn);
				if (side != 0 && area.Contains(province) && r.UnitKind(unit) is not (EUnitKind.Air or EUnitKind.Navy))
				{
					at[side - 1] += count;
				}
			}
			men[turn] = at;
		}
		long? Near(long hour) => CWikiMapMen.Nearest(turns, hour) is long t && Math.Abs(t - hour) <= TurnReach ? t : null;
		long? startTurn = Near(from), endTurn = Near(to);
		long? mostTurn = turns.Where(t => t >= from && t <= to).OrderByDescending(t => men[t][0] + men[t][1]).ThenBy(t => t).Cast<long?>().FirstOrDefault();
		if (mostTurn == startTurn || mostTurn == endTurn)
		{
			mostTurn = null;
		}

		var scene = new CWikiMapScene { View = view };
		List<int> inView = CWikiMapMen.InView(map, view);
		string sideName1 = w.Text("WIKI_MAP_KEY_SIDE", "$C$'s side", ("C", r.Country(lead1))), sideName2 = w.Text("WIKI_MAP_KEY_SIDE", "$C$'s side", ("C", r.Country(lead2)));
		void Add(string stage, long hour, long? turn)
		{
			string date = w.ShortDate(hour);
			string caption = stage switch
			{
				"start" => w.Text("WIKI_CAMPAIGN_MAP_START", "As it opened, $DATE$", ("DATE", date)),
				"most" => w.Text("WIKI_CAMPAIGN_MAP_MOST", "With the most men about its battles, $DATE$", ("DATE", date)),
				_ when going => w.Text("WIKI_CAMPAIGN_MAP_NOW", "As it stands, $DATE$", ("DATE", date)),
				_ => w.Text("WIKI_CAMPAIGN_MAP_END", "As it ended, $DATE$", ("DATE", date)),
			};
			long[]? counted = turn is long t && men[t][0] + men[t][1] > 0 ? men[t] : null;
			if (counted is not null)
			{
				caption += turn == hour
					? w.Text("WIKI_CAMPAIGN_MAP_MEN_THEN", "; men in its battles' provinces and beside them then")
					: w.Text("WIKI_CAMPAIGN_MAP_MEN_ON", "; men in its battles' provinces and beside them on $DATE$", ("DATE", w.ShortDate(turn!.Value)));
			}
			CWikiMapMoment moment = CWikiPocketMap.Moment(caption, hour, inView, map.IsSea, province => CWikiPocketMap.HolderAt(r, province, hour),
				(province, holder) => SideAt(holder, hour) switch
				{
					1 => EWikiMapRole.EncirclerSide,
					2 => EWikiMapRole.TrappedSide,
					_ => EWikiMapRole.Other,
				}, holder => SideAt(holder, hour));
			CWikiMapBorders borders = moment.Layers.OfType<CWikiMapBorders>().First();
			Front(map.Neighbours, inView, borders);
			if (counted is not null)
			{
				moment.Layers.Add(Labels(map.Positions, view, area, borders, counted));
			}
			scene.Moments.Add(moment);
		}
		Add("start", from, startTurn);
		if (mostTurn is long most)
		{
			Add("most", most, most);
		}
		Add("end", to, endTurn);
		CWikiMapMen.AddCountries(r, scene);
		scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), sideName1));
		scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), sideName2));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), sideName1));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), sideName2));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Other), w.Text("WIKI_POCKET_MAP_KEY_OTHER", "Others")));
		return scene;
	}

	/// <summary>The front: the line between two land provinces in view whose holders stood on the two sides, stressed.</summary>
	public static void Front(IReadOnlyList<int[]> neighbours, IEnumerable<int> inView, CWikiMapBorders borders)
	{
		foreach (int province in inView)
		{
			if (borders.Sides.GetValueOrDefault(province) != 1)
			{
				continue;
			}
			foreach (int other in neighbours[province])
			{
				if (borders.Sides.GetValueOrDefault(other) == 2)
				{
					borders.Stress(province, other);
				}
			}
		}
	}

	/// <summary>
	/// Each side's men written large over its land: at the middle of the provinces of the area its side held - or of its
	/// land in view, where it held none of the area - and moved apart where the two would cover each other.
	/// </summary>
	public static CWikiMapItems<CWikiMapLabel> Labels(IReadOnlyList<CMapPosition> positions, CWikiMapView view, IReadOnlySet<int> area, CWikiMapBorders borders, long[] men)
	{
		int height = Math.Max(4, view.Height / LabelShare);
		var places = new (double X, double Y)?[2];
		for (int side = 1; side <= 2; side++)
		{
			List<int> held = area.Where(p => borders.Sides.GetValueOrDefault(p) == side).ToList();
			if (held.Count == 0)
			{
				held = borders.Sides.Where(p => p.Value == side).Select(p => p.Key).ToList();
			}
			if (held.Count > 0)
			{
				places[side - 1] = (held.Average(p => (double)positions[p].X), held.Average(p => (double)positions[p].Y));
			}
		}
		// Kept inside the view, a figure's half width from its edges.
		double left = view.X + 3.8 * height, right = Math.Max(left, view.X + view.Width - 3.8 * height);
		double bottom = view.Y + 1.2 * height, top = Math.Max(bottom, view.Y + view.Height - 1.2 * height);
		(double X, double Y) Inside((double X, double Y) p) => (Math.Clamp(p.X, left, right), Math.Clamp(p.Y, bottom, top));
		places[0] = places[0] is { } p0 ? Inside(p0) : null;
		places[1] = places[1] is { } p1 ? Inside(p1) : null;
		// Apart, where both are written: a figure is some seven capitals wide and two high, so each is pushed a quarter of a
		// capital at a time along the line between them - north and south where they stand on one point - one stopped by the
		// view's edge leaving the other to go on, until they clear each other or neither can move.
		if (places[0] is { } a && places[1] is { } b && men[0] > 0 && men[1] > 0)
		{
			double dx = b.X - a.X, dy = b.Y - a.Y;
			double length = Math.Sqrt(dx * dx + dy * dy);
			(double ux, double uy) = length < 1e-6 ? (0.0, -1.0) : (dx / length, dy / length);
			double step = height * 0.25;
			for (int n = 0; n < 200 && Math.Abs(b.X - a.X) < 7.5 * height && Math.Abs(b.Y - a.Y) < 2.2 * height; n++)
			{
				(double X, double Y) na = Inside((a.X - ux * step, a.Y - uy * step)), nb = Inside((b.X + ux * step, b.Y + uy * step));
				if (na == a && nb == b)
				{
					break;
				}
				(a, b) = (na, nb);
			}
			places[0] = a;
			places[1] = b;
		}
		var labels = new CWikiMapItems<CWikiMapLabel>();
		for (int side = 0; side < 2; side++)
		{
			if (places[side] is { } place && men[side] > 0)
			{
				labels.Items.Add(new CWikiMapLabel
				{
					At = CWikiMapPoint.At((int)Math.Round(place.X), (int)Math.Round(place.Y)),
					Text = CWikiWords.Figure(men[side]),
					Height = height,
				});
			}
		}
		return labels;
	}
}
