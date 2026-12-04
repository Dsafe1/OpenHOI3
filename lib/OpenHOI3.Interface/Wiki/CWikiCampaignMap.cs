using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A campaign's maps (<c>docs/mechanics/wiki.md</c>, sections 4 and 5a), drawn as the war's video is: the land about its
/// battles' main stretches at its start, at the month's turn of its most men and at its end - each side in its faction's
/// colour, the front stressed where the sides' land meets - and over each side's land, near the front, its men in the
/// provinces of the campaign's battles drawn and beside them, as the record counted them at a month's turn, whose date the
/// caption gives; written as the video writes its armies, on its own land and never over the other's.
/// </summary>
public static class CWikiCampaignMap
{
	/// <summary>
	/// How large a side's figure is written: its capitals 1/<see cref="LabelShare"/> of the view's height for a million men,
	/// as a video's armies are sized (<see cref="CWikiVideoLabels.HeightOf"/>), larger than a video's for a smaller picture.
	/// </summary>
	public const int LabelShare = 22;

	/// <summary>How far the view reaches past the campaign's area, on each side, in the area's own width and height.</summary>
	public const double ViewMargin = 0.12;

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
		// Its own ground: the main stretches of its battles' provinces, as a war's view is drawn about its main ground - so that
		// a campaign fought in Karelia and one battle by the Baltic is drawn about Karelia.
		CWikiMapPlaces places = CWikiMapPlaces.Of(map);
		var shown = CWikiWarMap.Main(places, fields).ToHashSet();
		bool partial = shown.Count < fields.Count;
		// Where the men are counted: those battles' provinces and the land beside them, where their attackers stood.
		var area = new HashSet<int>(shown);
		foreach (int field in shown)
		{
			area.UnionWith(map.Neighbours[field].Where(n => n > 0 && n < map.Shapes.Count && !map.IsSea(n)));
		}
		CWikiMapView view = CWikiMapPainter.View(map.Shapes, area, map.Width, map.Height, ViewMargin, CWikiMapPainter.MinWidth);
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
		long from = c.Engagements[0].Start, to = going ? r.Now : c.Engagements.Max(e => e.End);

		// The men a side at each month's turn about the campaign, its land units in the area, and where they stood - the
		// middle of their provinces weighted by their men, where its figure is written.
		List<long> turns = CWikiMapMen.Turns(r, from - TurnReach, to + TurnReach);
		var men = new Dictionary<long, (long[] Men, double[] X, double[] Y)>();
		foreach (long turn in turns)
		{
			var at = (new long[2], new double[2], new double[2]);
			foreach ((int unit, string owner, int province, long count) in CWikiMapMen.At(r, turn))
			{
				int side = SideAt(owner, turn);
				if (side != 0 && area.Contains(province) && r.UnitKind(unit) is not (EUnitKind.Air or EUnitKind.Navy))
				{
					at.Item1[side - 1] += count;
					at.Item2[side - 1] += map.Positions[province].X * (double)count;
					at.Item3[side - 1] += map.Positions[province].Y * (double)count;
				}
			}
			men[turn] = at;
		}
		long Total(long turn) => men[turn].Men[0] + men[turn].Men[1];
		long? Near(long hour) => CWikiMapMen.Nearest(turns, hour) is long t && Math.Abs(t - hour) <= TurnReach ? t : null;
		long? startTurn = Near(from), endTurn = Near(to);
		long? mostTurn = turns.Where(t => t >= from && t <= to).OrderByDescending(Total).ThenBy(t => t).Cast<long?>().FirstOrDefault();
		if (mostTurn == startTurn || mostTurn == endTurn)
		{
			mostTurn = null;
		}

		(CWikiMapShade shade1, CWikiMapShade shade2) = CWikiMapFactions.Of(r, lead1, lead2, new[] { to, from });
		var scene = new CWikiMapScene { View = view, Prefers = EWikiMapMode.Factions, FactionTint = CWikiMapFactions.Tint, NeutralFade = CWikiMapFactions.Fade };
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
			(long[] Men, double[] X, double[] Y)? counted = turn is long t && Total(t) > 0 ? men[t] : null;
			if (counted is not null)
			{
				caption += (turn == hour, partial) switch
				{
					(true, false) => w.Text("WIKI_CAMPAIGN_MAP_MEN_THEN", "; men in its battles' provinces and beside them then"),
					(false, false) => w.Text("WIKI_CAMPAIGN_MAP_MEN_ON", "; men in its battles' provinces and beside them on $DATE$", ("DATE", w.ShortDate(turn!.Value))),
					(true, true) => w.Text("WIKI_CAMPAIGN_MAP_MEN_THEN_SHOWN", "; men in the provinces of its battles on this map and beside them then"),
					(false, true) => w.Text("WIKI_CAMPAIGN_MAP_MEN_ON_SHOWN", "; men in the provinces of its battles on this map and beside them on $DATE$",
						("DATE", w.ShortDate(turn!.Value))),
				};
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
			if (counted is { } m)
			{
				// Written near the front: at its side's province on it in the area nearest the middle of them all - a front bent
				// like a bow has its middle off it - else at the middle of its men.
				var front = new List<int>[] { new(), new() };
				foreach ((int a, int b) in borders.Stressed)
				{
					foreach (int p in new[] { a, b })
					{
						if (area.Contains(p) && borders.Sides.GetValueOrDefault(p) is int side and (1 or 2) && !front[side - 1].Contains(p))
						{
							front[side - 1].Add(p);
						}
					}
				}
				var onFront = new (double X, double Y, int N)[2];
				for (int side = 0; side < 2; side++)
				{
					if (front[side].Count > 0)
					{
						double mx = front[side].Average(p => (double)map.Positions[p].X), my = front[side].Average(p => (double)map.Positions[p].Y);
						int nearest = front[side].OrderBy(p => (map.Positions[p].X - mx) * (map.Positions[p].X - mx) + (map.Positions[p].Y - my) * (map.Positions[p].Y - my))
							.ThenBy(p => p).First();
						onFront[side] = (map.Positions[nearest].X, map.Positions[nearest].Y, 1);
					}
				}
				var armies = new List<CWikiVideoArmy>();
				for (int side = 1; side <= 2; side++)
				{
					long count = m.Men[side - 1];
					if (count > 0)
					{
						(double fx, double fy, int n) = onFront[side - 1];
						(double x, double y) = n > 0 ? (fx / n, fy / n) : (m.X[side - 1] / count, m.Y[side - 1] / count);
						armies.Add(new CWikiVideoArmy(side, 3 - side, count, x, y, new HashSet<int> { side }));
					}
				}
				moment.Layers.Add(Labels(map, view, borders, armies));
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
		scene.Sides.Add((shade1, sideName1));
		scene.Sides.Add((shade2, sideName2));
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
	/// Each side's men written over its land as a video writes its armies (<see cref="CWikiVideoLabels"/>), from where each
	/// army stands - near the front, its side's province on it nearest their middle: sized by its men, kept on its own land, its middle and both its ends - nudged
	/// there where it would straddle the front - and never over the other's figure. Nothing is kept clear at the top: a page's map has no title band.
	/// </summary>
	public static CWikiMapItems<CWikiMapLabel> Labels(CMap map, CWikiMapView view, CWikiMapBorders borders, IEnumerable<CWikiVideoArmy> armies) =>
		Labels(view, map.ProvinceAt, map.IsSea, borders, armies);

	/// <summary>The labels as <see cref="Labels(CMap, CWikiMapView, CWikiMapBorders, IEnumerable{CWikiVideoArmy})"/>, the map's provinces by a map pixel (y counting north) and its sea given.</summary>
	public static CWikiMapItems<CWikiMapLabel> Labels(CWikiMapView view, Func<int, int, int> provinceAt, Func<int, bool> isSea, CWikiMapBorders borders,
		IEnumerable<CWikiVideoArmy> armies)
	{
		var placer = new CWikiVideoLabels(view) { HeightShare = LabelShare, TopBand = 0 };
		List<CWikiVideoArmy> given = armies.ToList();
		// A figure is on its side's land where its middle and both its ends are - so that it reads as that side's, not
		// straddling the front: a little past the widest figure's ends.
		double half = given.Select(a => CWikiVideoLabels.SizeOf(CWikiWords.Figure(a.Men), placer.HeightOf(a.Men)).W).DefaultIfEmpty(0).Max() * 0.6;
		int SideAt(double x, double y) => borders.Sides.GetValueOrDefault(provinceAt((int)Math.Round(x), (int)Math.Round(y)));
		var labels = new CWikiMapItems<CWikiMapLabel>();
		labels.Items.AddRange(placer.Place(given, (x, y) => SideAt(x, y) is var side && SideAt(x - half, y) == side && SideAt(x + half, y) == side ? side : 0, (x, y) =>
		{
			// The sea 0, a side's land its side, land of none -1.
			int id = provinceAt(x, y);
			return id <= 0 || isSea(id) ? 0 : borders.Sides.TryGetValue(id, out int side) ? side : -1;
		}));
		return labels;
	}
}
