using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki.Maps;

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
	public static CWikiMapScene? Scene(CWikiRecord r, CWikiCampaign c) => Scene(r, c, out _);

	/// <summary>
	/// A campaign's infobox map: one moment over its scene's base alone, in the mixed mode, captioned plainly by the date it
	/// shows - "The campaign map as of 1 Feb 1945." - its men written over it as the moment writes them.
	/// </summary>
	public static CWikiMapScene Infobox(CWikiWords w, CWikiMapScene scene, CWikiMapMoment shown)
	{
		CWikiMapScene alone = CWikiWarMap.Alone(scene, 0, EWikiMapMode.Mixed);
		var plain = new CWikiMapMoment
		{
			Hour = shown.Hour,
			Caption = w.Text("WIKI_CAMPAIGN_INFOBOX_MAP", "The campaign map as of $DATE$.", ("DATE", w.ShortDate(shown.Hour))),
			Name = shown.Name,
			SideLabels = shown.SideLabels,
		};
		plain.Layers.AddRange(shown.Layers);
		alone.Moments[0] = plain;
		return alone;
	}

	/// <summary>
	/// The scene of a campaign, as <see cref="Scene(CWikiRecord, CWikiCampaign)"/>, and the moment for its infobox: drawn at
	/// the very hour of the turn of its most men of both sides together about its battles, else its strength at the
	/// start's turn, so that the map and its caption are of one day. Where that turn is its opening's
	/// or its end's, whose moments are drawn at the campaign's own first or last hour, the infobox's moment is one of its
	/// own, not among the scene's; its opening where no turn counted any.
	/// </summary>
	public static CWikiMapScene? Scene(CWikiRecord r, CWikiCampaign c, out CWikiMapMoment? infobox)
	{
		infobox = null;
		if (r.Map is not { } map)
		{
			return null;
		}
		HashSet<int> fields = Fields(map, c);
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
		HashSet<int> area = Beside(map, shown);
		CWikiMapView view = CWikiMapPainter.View(map.Shapes, area, map.Width, map.Height, ViewMargin, CWikiMapPainter.MinWidth);
		if (view.Width == 0)
		{
			return null;
		}
		CWikiWords w = r.Words;
		// The campaign's first named the war's attackers' side, by their sides as it opened, as its page names them.
		long opened = c.Engagements[0].Start;
		string lead1 = c.First, lead2 = c.Second;
		if (r.SideAt(c.War, lead1, opened) == 2 || r.SideAt(c.War, lead2, opened) == 1)
		{
			(lead1, lead2) = (lead2, lead1);
		}
		// Each holder on the side it was on at the hour, while in the war - from a month before it joined, as a month's row counts it.
		var spans = r.WarSpans(c.War);
		int SideAt(string holder, long hour) => holder.Length > 0 && spans.TryGetValue(holder, out var member) && CWikiRecord.InWarAt(member.Spans, hour)
			? r.SideAt(c.War, holder, hour) : 0;
		bool going = !c.Battles.All(r.BattleOver);
		long from = c.Engagements[0].Start, to = going ? r.Now : c.Engagements.Max(e => e.End);

		// The men a side at each month's turn about the campaign, its land units in the area, and where they stood - the
		// middle of their provinces weighted by their men, where its figure is written.
		List<long> turns = CWikiMapMen.Turns(r, from - TurnReach, to + TurnReach);
		var men = new Dictionary<long, (long[] Men, double[] X, double[] Y)>();
		// And in the whole of its area, the map's or not, as its infobox's strength counts them (<see cref="Fielded"/>).
		HashSet<int> whole = partial ? Beside(map, fields) : area;
		var wholeMen = new Dictionary<long, long[]>();
		foreach (long turn in turns)
		{
			var at = (new long[2], new double[2], new double[2]);
			var all = new long[2];
			foreach ((int unit, string owner, int province, long count) in CWikiMapMen.At(r, turn))
			{
				int side = SideAt(owner, turn);
				if (side != 0 && whole.Contains(province) && r.UnitKind(unit) is not (EUnitKind.Air or EUnitKind.Navy))
				{
					all[side - 1] += count;
					if (area.Contains(province))
					{
						at.Item1[side - 1] += count;
						at.Item2[side - 1] += map.Positions[province].X * (double)count;
						at.Item3[side - 1] += map.Positions[province].Y * (double)count;
					}
				}
			}
			men[turn] = at;
			wholeMen[turn] = all;
		}
		long Total(long turn) => men[turn].Men[0] + men[turn].Men[1];
		long? Near(long hour) => CWikiMapMen.Nearest(turns, hour) is long t && Math.Abs(t - hour) <= TurnReach ? t : null;
		// As it opened, the men as the infobox's strength at the start counts them (<see cref="Fielded"/>): never a turn after it ended.
		long? startTurn = CWikiMapMen.Opening(turns, from, to, TurnReach), endTurn = Near(to);
		// The turn of its most men of both sides together in its whole area: where the map shows a part of it, its men on the
		// map that day.
		long? peakTurn = Peak(wholeMen, from, to), mostTurn = peakTurn;
		// The turn of most men may be its opening's or its end's, whose moments show it: no moment of its own then.
		if (mostTurn == startTurn || mostTurn == endTurn)
		{
			mostTurn = null;
		}
		// The turn the infobox's map is drawn at: its peak, else its start's where that counted men in its whole area. The
		// strength row beside it gives each side's men at the start and at its own most (CWikiCampaignPage, from Fielded).
		long? boxTurn = peakTurn ?? (startTurn is long s && wholeMen[s].Sum() > 0 ? s : null);

		(CWikiMapShade shade1, CWikiMapShade shade2) = CWikiMapFactions.Of(r, lead1, lead2, new[] { to, from });
		var scene = new CWikiMapScene { View = view, FactionTint = CWikiMapFactions.Tint, NeutralFade = CWikiMapFactions.Fade };
		List<int> inView = CWikiMapMen.InView(map, view);
		string sideName1 = w.Text("WIKI_MAP_KEY_SIDE", "$C$'s side", ("C", r.Country(lead1))), sideName2 = w.Text("WIKI_MAP_KEY_SIDE", "$C$'s side", ("C", r.Country(lead2)));
		CWikiMapMoment Make(string stage, long hour, long? turn)
		{
			string date = w.ShortDate(hour);
			string caption = stage switch
			{
				"start" => w.Text("WIKI_CAMPAIGN_MAP_START", "As it opened, $DATE$", ("DATE", date)),
				"most" => w.Text("WIKI_CAMPAIGN_MAP_AS_OF", "The campaign map as of $DATE$", ("DATE", date)),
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
			// Its short name, on the slider its moments are stepped through by.
			moment.Name = stage switch
			{
				"start" => w.Text("WIKI_CAMPAIGN_MAP_STEP_START", "As it opened"),
				"most" => w.Text("WIKI_CAMPAIGN_MAP_STEP_ON", "$DATE$", ("DATE", date)),
				_ when going => w.Text("WIKI_CAMPAIGN_MAP_STEP_NOW", "As it stands"),
				_ => w.Text("WIKI_CAMPAIGN_MAP_STEP_END", "As it ended"),
			};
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
			return moment;
		}
		scene.Moments.Add(Make("start", from, startTurn));
		if (mostTurn is long most)
		{
			scene.Moments.Add(Make("most", most, most));
		}
		scene.Moments.Add(Make("end", to, endTurn));
		// The infobox's: the scene's moment drawn at that turn's hour, else one of its own there.
		infobox = boxTurn is long box ? scene.Moments.FirstOrDefault(m => m.Hour == box) ?? Make("most", box, box) : scene.Moments[0];
		CWikiMapMen.AddCountries(r, scene, infobox);
		scene.Sides.Add((shade1, sideName1));
		scene.Sides.Add((shade2, sideName2));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), sideName1));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), sideName2));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Other), w.Text("WIKI_POCKET_MAP_KEY_OTHER", "Others")));
		return scene;
	}

	/// <summary>The provinces of a campaign's land battles that the map draws as land.</summary>
	public static HashSet<int> Fields(CMap map, CWikiCampaign c) => c.Engagements.Where(e => e.Kind == ECombatKind.Land && e.Province > 0
		&& e.Province < map.Shapes.Count && !map.Shapes[e.Province].IsEmpty && !map.IsSea(e.Province)).Select(e => e.Province).ToHashSet();

	/// <summary>Some land provinces and the land beside them.</summary>
	public static HashSet<int> Beside(CMap map, IEnumerable<int> provinces)
	{
		var area = new HashSet<int>(provinces);
		foreach (int field in area.ToList())
		{
			area.UnionWith(map.Neighbours[field].Where(n => n > 0 && n < map.Shapes.Count && !map.IsSea(n)));
		}
		return area;
	}

	/// <summary>
	/// A campaign's area, where its page counts men and finds its encirclements: the provinces of all its land battles and
	/// the land beside them; null where the Wiki has no map or none of its battles was fought on land.
	/// </summary>
	public static HashSet<int>? Area(CWikiRecord r, CWikiCampaign c) =>
		r.Map is { } map && Fields(map, c) is { Count: > 0 } fields ? Beside(map, fields) : null;

	/// <summary>
	/// Each side's men about a campaign at each month's turn from a month and a day before it opened to as long after its
	/// end - or today, while it is fought: the land units the record counted in its area (<see cref="Area"/>), each holder on
	/// the side it was on at the turn while in the war, as its maps count them; and the turn whose figures are its strength
	/// at the start (<see cref="CWikiMapMen.Opening"/>): the last at or before its opening, within a month and a day, else
	/// the first after it that is not after its end; and each side's turn of its own most men (<see cref="Peak(IReadOnlyDictionary{long, long[]}, long, long, int)"/>).
	/// Null where it has no area.
	/// </summary>
	public static (SortedDictionary<long, long[]> Men, long? Start, long?[] Most)? Fielded(CWikiRecord r, CWikiCampaign c)
	{
		if (Area(r, c) is not { } area)
		{
			return null;
		}
		var spans = r.WarSpans(c.War);
		bool going = !c.Battles.All(r.BattleOver);
		long from = c.Engagements[0].Start, to = going ? r.Now : c.Engagements.Max(e => e.End);
		List<long> turns = CWikiMapMen.Turns(r, from - TurnReach, to + TurnReach);
		var men = new SortedDictionary<long, long[]>();
		foreach (long turn in turns)
		{
			var at = new long[2];
			foreach ((int unit, string owner, int province, long count) in CWikiMapMen.At(r, turn))
			{
				int side = owner.Length > 0 && spans.TryGetValue(owner, out var member) && CWikiRecord.InWarAt(member.Spans, turn) ? r.SideAt(c.War, owner, turn) : 0;
				if (side is 1 or 2 && area.Contains(province) && r.UnitKind(unit) is not (EUnitKind.Air or EUnitKind.Navy))
				{
					at[side - 1] += count;
				}
			}
			men[turn] = at;
		}
		return (men, CWikiMapMen.Opening(turns, from, to, TurnReach), new[] { Peak(men, from, to, 0), Peak(men, from, to, 1) });
	}

	/// <summary>
	/// The month's turn of the most men of both sides together from a campaign's opening to its end - or today, while it
	/// is fought - the earlier of two as many; null where no turn within it counted any. A turn before it opened or after it
	/// ended is never its peak.
	/// </summary>
	public static long? Peak(IReadOnlyDictionary<long, long[]> men, long from, long to) => Most(men, from, to, v => v.Sum());

	/// <summary>The month's turn of one side's own most men (0 the first, 1 the second), by the same rule as <see cref="Peak(IReadOnlyDictionary{long, long[]}, long, long)"/>.</summary>
	public static long? Peak(IReadOnlyDictionary<long, long[]> men, long from, long to, int side) => Most(men, from, to, v => v[side]);

	private static long? Most(IReadOnlyDictionary<long, long[]> men, long from, long to, Func<long[], long> count) =>
		men.Where(p => p.Key >= from && p.Key <= to && count(p.Value) > 0).OrderByDescending(p => count(p.Value)).ThenBy(p => p.Key)
			.Select(p => (long?)p.Key).FirstOrDefault();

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
	/// army stands - near the front, its side's province on it nearest their middle: sized by its men, moved to the nearest
	/// place wholly on its own land, else with its middle there and the rest there or over the sea, else with its middle
	/// there and none of it over the other side's land, so that it never straddles the front - and never over the other's figure. Nothing is kept clear at the top: a page's map has no title band.
	/// </summary>
	public static CWikiMapItems<CWikiMapLabel> Labels(CMap map, CWikiMapView view, CWikiMapBorders borders, IEnumerable<CWikiVideoArmy> armies) =>
		Labels(view, map.ProvinceAt, map.IsSea, borders, armies);

	/// <summary>The labels as <see cref="Labels(CMap, CWikiMapView, CWikiMapBorders, IEnumerable{CWikiVideoArmy})"/>, the map's provinces by a map pixel (y counting north) and its sea given.</summary>
	public static CWikiMapItems<CWikiMapLabel> Labels(CWikiMapView view, Func<int, int, int> provinceAt, Func<int, bool> isSea, CWikiMapBorders borders,
		IEnumerable<CWikiVideoArmy> armies)
	{
		var placer = new CWikiVideoLabels(view) { HeightShare = LabelShare, TopBand = 0 };
		// A figure is wholly on its side's land where every point of what is drawn of it is - its digits and the dark edge
		// round them, about a quarter of a capital apart - and it never straddles the front where no point of it is over the other
		// side's land. Its middle row alone, as until 4 December 2026, let a front that bent in between its middle and an end
		// run under its glyphs. A side has one army here, so its figure's size is known from its side.
		var reach = new Dictionary<int, (double Half, double Tall)>();
		foreach (CWikiVideoArmy army in armies)
		{
			(double, double) box = Reach(army.Men, placer.HeightOf(army.Men));
			reach[army.Side] = reach.TryGetValue(army.Side, out var had) ? (Math.Max(had.Half, box.Item1), Math.Max(had.Tall, box.Item2)) : box;
		}
		(double Half, double Tall) widest = (reach.Values.Select(b => b.Half).DefaultIfEmpty(0).Max(), reach.Values.Select(b => b.Tall).DefaultIfEmpty(0).Max());
		IEnumerable<int> Under(double x, double y, (double Half, double Tall) box)
		{
			double step = Math.Max(1, box.Tall / 3);
			int across = (int)Math.Ceiling(2 * box.Half / step), up = (int)Math.Ceiling(2 * box.Tall / step);
			for (int i = 0; i <= across; i++)
			{
				for (int j = 0; j <= up; j++)
				{
					yield return provinceAt((int)Math.Round(x - box.Half + i * 2 * box.Half / Math.Max(1, across)), (int)Math.Round(y - box.Tall + j * 2 * box.Tall / Math.Max(1, up)));
				}
			}
		}
		bool Wholly(double x, double y, int side) => reach.TryGetValue(side, out var box) && Under(x, y, box).All(id => borders.Sides.GetValueOrDefault(id) == side);
		bool OverSea(double x, double y, int side) => reach.TryGetValue(side, out var box)
			&& borders.Sides.GetValueOrDefault(provinceAt((int)Math.Round(x), (int)Math.Round(y))) == side
			&& Under(x, y, box).All(id => id <= 0 || isSea(id) || borders.Sides.GetValueOrDefault(id) == side);
		bool Clear(double x, double y, int side) => reach.TryGetValue(side, out var box)
			&& borders.Sides.GetValueOrDefault(provinceAt((int)Math.Round(x), (int)Math.Round(y))) == side
			&& Under(x, y, box).All(id => borders.Sides.GetValueOrDefault(id) is var on && (on == side || on is not (1 or 2)));
		// The side whose land its figure's middle would be on here, none of it over the other side's land; else 0.
		int AllOn(double x, double y) => borders.Sides.GetValueOrDefault(provinceAt((int)Math.Round(x), (int)Math.Round(y))) is var side and (1 or 2) && Clear(x, y, side) ? side : 0;
		// Failing that, nudged where the larger figure would be over the sea and one side's land alone: 0 all sea, the side, else -1.
		int Beside(int x, int y)
		{
			int on = 0;
			foreach (int id in Under(x, y, widest))
			{
				int side = id <= 0 || isSea(id) ? 0 : borders.Sides.TryGetValue(id, out int s) ? s : -1;
				if (side == -1 || (side > 0 && on > 0 && side != on))
				{
					return -1;
				}
				on = Math.Max(on, side);
			}
			return on;
		}
		// Each army's figure, the largest first, starts from the nearest place to its own where the whole of it is on its side's
		// land, in the placer's room and clear of the figures before it - some ten capitals about at most, half a capital a
		// step - else the nearest there where its middle is on its land and the rest over it or the sea, else where its middle
		// is on its land and none of it over the other side's (part of it over a third country's): the placer's own nudges
		// reach only about four capitals across, less than a large figure's width, so one written on the front would find no
		// place on its own land. Where there is none, the placer's rules go on.
		var given = new List<CWikiVideoArmy>();
		var taken = new List<(double X, double Y, double W, double H)>();
		foreach (CWikiVideoArmy army in armies.OrderByDescending(a => a.Men))
		{
			int height = placer.HeightOf(army.Men);
			(double w, double t) = CWikiVideoLabels.SizeOf(CWikiWords.Figure(army.Men), height);
			// The placer's room: off the view's sides by a fiftieth of its width and its foot by a twenty-fifth of its height.
			double xLo = view.X + 0.02 * view.Width + w / 2, xHi = view.X + 0.98 * view.Width - w / 2;
			double yLo = view.Y + 0.04 * view.Height + t / 2, yHi = view.Y + view.Height - t / 2;
			double step = Math.Max(1, height / 2.0);
			(double X, double Y)? found = null;
			foreach (Func<double, double, int, bool> fits in new Func<double, double, int, bool>[] { Wholly, OverSea, Clear })
			{
				foreach ((int i, int j) in Spiral)
				{
					double x = army.X + i * step, y = army.Y + j * step;
					if (x >= xLo && x <= xHi && y >= yLo && y <= yHi
						&& taken.All(b => Math.Abs(b.X - x) >= (b.W + w) / 2 || Math.Abs(b.Y - y) >= (b.H + t) / 2) && fits(x, y, army.Side))
					{
						found = (x, y);
						break;
					}
				}
				if (found is not null)
				{
					break;
				}
			}
			if (found is { } at)
			{
				taken.Add((at.X, at.Y, w, t));
				given.Add(army with { X = at.X, Y = at.Y });
			}
			else
			{
				given.Add(army);
			}
		}
		var labels = new CWikiMapItems<CWikiMapLabel>();
		labels.Items.AddRange(placer.Place(given, (x, y) => AllOn(x, y), Beside));
		return labels;
	}

	/// <summary>
	/// How far a figure of so many men, its capitals so high, reaches from its middle as the window draws it (map pixels):
	/// across, its digits' half width - a digit 0.8 of a capital, a comma 0.4 - and up and down, half a capital; each with the
	/// dark edge round the glyphs, about a quarter of a capital, and a comma's tail under the line.
	/// </summary>
	public static (double Half, double Tall) Reach(long men, int height)
	{
		string text = CWikiWords.Figure(men);
		return (height * (0.8 * text.Count(char.IsDigit) + 0.4 * text.Count(c => !char.IsDigit(c))) / 2 + 0.3 * height, 0.8 * height);
	}

	/// <summary>The steps of the search for a figure's place, nearest first: twenty each way.</summary>
	private static readonly (int I, int J)[] Spiral = Enumerable.Range(-20, 41).SelectMany(i => Enumerable.Range(-20, 41).Select(j => (I: i, J: j)))
		.OrderBy(s => s.I * s.I + s.J * s.J).ThenBy(s => Math.Abs(s.I)).ThenBy(s => s.I).ThenBy(s => s.J).ToArray();
}
