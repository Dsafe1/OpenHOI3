using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A war's fronts on maps (<c>docs/mechanics/wiki.md</c>, sections 4 and 5a): each side's land shaded - a country's while it
/// was in the war on that side (<see cref="CWikiRecord.WarSpans"/>) - and the front stressed where the two sides' land
/// meets, at its start, at each side's largest and at its end or today; a slider through them in a section, each named, the
/// last in the infobox. The view is about where it was fought: the provinces that passed between its sides while it was fought and
/// its land battles' provinces. A side's count of provinces is of all its land, exact (<see cref="CWikiMapExtent"/>).
/// </summary>
public static class CWikiWarMap
{
	/// <summary>The infobox's map and the section of the fronts; nothing where the Wiki has no map or the war no ground.</summary>
	public static void AddTo(CWikiRecord r, CWikiPage page, int war, string lead1, string lead2, long begun, long ended)
	{
		if (r.Map is not { } map || Scene(r, CWikiMapPlaces.Of(map), war, lead1, lead2, begun, ended) is not { } scene)
		{
			return;
		}
		page.InfoboxMap = Last(scene);
		if (Fronts(r.Words, scene) is { } section)
		{
			page.Sections.Add(section);
		}
	}

	/// <summary>
	/// The section of the fronts, where the war has more than one moment: one picture stepped through by the slider, each
	/// moment named on it, not a column of world-sized pictures held at once (<c>wiki.md</c>, section 5a).
	/// </summary>
	public static CWikiSection? Fronts(CWikiWords w, CWikiMapScene scene)
	{
		if (scene.Moments.Count < 2)
		{
			return null;
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_FRONTS", "The fronts"));
		section.Blocks.Add(new CWikiBlock { MapStrip = CWikiMapStrip.Of(scene, EWikiMapLayout.Slider) });
		return section;
	}

	/// <summary>A scene of its last moment alone, its view, sides, colours and legend the scene's.</summary>
	public static CWikiMapScene Last(CWikiMapScene scene) => Alone(scene, scene.Moments.Count - 1, scene.Mode);

	/// <summary>
	/// A scene of one of its moments alone, drawn in a mode - null for the window's choice - its view, layers, sides, colours
	/// and legend the scene's: a map for an infobox.
	/// </summary>
	public static CWikiMapScene Alone(CWikiMapScene scene, int moment, EWikiMapMode? mode)
	{
		var alone = new CWikiMapScene { View = scene.View, Mode = mode, FactionTint = scene.FactionTint, NeutralFade = scene.NeutralFade };
		alone.Layers.AddRange(scene.Layers);
		alone.Moments.Add(scene.Moments[moment]);
		alone.Sides.AddRange(scene.Sides);
		alone.Legend.AddRange(scene.Legend);
		foreach ((string tag, CWikiMapShade colour) in scene.Countries)
		{
			alone.Countries[tag] = colour;
		}
		return alone;
	}

	/// <summary>How large a stretch of a war's ground the view keeps beside its largest: a quarter of it or more.</summary>
	public const int MainShare = 4;

	/// <summary>
	/// The main stretches of a war's ground, where its view is drawn about: its pieces - provinces of it two steps apart or
	/// nearer, by their neighbours, one piece - the largest, and every other at least <see cref="MainShare"/>th its size; so
	/// that a war fought across Europe and in a corner of Asia is drawn about Europe.
	/// </summary>
	public static List<int> Main(CWikiMapPlaces places, IReadOnlyCollection<int> ground)
	{
		List<List<int>> pieces = Pieces(places, ground);
		int largest = pieces.Max(p => p.Count);
		return pieces.Where(p => p.Count * MainShare >= largest).SelectMany(p => p).ToList();
	}

	/// <summary>
	/// Some ground's pieces: provinces of it two steps apart or nearer, by their neighbours, one piece; in the order of each
	/// piece's lowest province.
	/// </summary>
	public static List<List<int>> Pieces(CWikiMapPlaces places, IReadOnlyCollection<int> ground)
	{
		var set = ground.ToHashSet();
		var done = new HashSet<int>();
		var pieces = new List<List<int>>();
		foreach (int start in ground.OrderBy(id => id))
		{
			if (!done.Add(start))
			{
				continue;
			}
			var piece = new List<int> { start };
			for (int i = 0; i < piece.Count; i++)
			{
				foreach (int near in places.Neighbours(piece[i]))
				{
					foreach (int next in places.Neighbours(near).Append(near))
					{
						if (set.Contains(next) && done.Add(next))
						{
							piece.Add(next);
						}
					}
				}
			}
			pieces.Add(piece);
		}
		return pieces;
	}

	/// <summary>
	/// Where a war was fought from <paramref name="begun"/> to <paramref name="last"/>: its land battles' provinces, and every
	/// province that passed between its sides then (<see cref="SideAt"/>, <paramref name="end"/> its end or -1) - those the
	/// map draws.
	/// </summary>
	public static HashSet<int> Ground(CWikiRecord r, CWikiMapPlaces places, int war, long end, long begun, long last)
	{
		HashSet<int> ground = Passed(r, places, war, end, begun, last);
		foreach (int engagement in r.EngagementsOfWar(war))
		{
			if (r.Eng(engagement).Kind == ECombatKind.Land && places.Drawn(r.Eng(engagement).Province))
			{
				ground.Add(r.Eng(engagement).Province);
			}
		}
		return ground;
	}

	/// <summary>
	/// The provinces that passed between a war's sides from <paramref name="begun"/> to <paramref name="last"/>
	/// (<see cref="SideAt"/>, <paramref name="end"/> its end or -1) - those the map draws.
	/// </summary>
	public static HashSet<int> Passed(CWikiRecord r, CWikiMapPlaces places, int war, long end, long begun, long last)
	{
		var ground = new HashSet<int>();
		for (int id = 1; id < r.State.Provinces.Count; id++)
		{
			foreach ((long hour, string from, string to) in r.ControlOf(id))
			{
				if (hour >= begun && hour <= last && SideAt(r, war, end, from, hour) is > 0 and int a && SideAt(r, war, end, to, hour) is > 0 and int b && a != b)
				{
					ground.Add(id);
					break;
				}
			}
		}
		ground.RemoveWhere(id => !places.Drawn(id));
		return ground;
	}

	/// <summary>
	/// A country's side in the war at an hour - 1 the attackers', 2 the defenders' - while it was in it and the war fought,
	/// the side it was on then (<see cref="CWikiRecord.SideIn"/>); else 0.
	/// </summary>
	public static int SideAt(CWikiRecord r, int war, long end, string tag, long hour) =>
		tag.Length > 0 && (end < 0 || hour < end) ? r.SideIn(war, tag, hour) : 0;

	/// <summary>
	/// Each side's land at its largest over the war, from its start to its last hour: the most provinces its countries in the
	/// war held, and the first hour they held so.
	/// </summary>
	public static (int Count, long Hour)[] Largest(CWikiRecord r, int war, Dictionary<string, (int Side, List<(long From, long To)> Spans)> members, long end,
		long from, long to)
	{
		CWikiMapExtent extent = r.Extent;
		var counts = new Dictionary<string, int>(extent.Start);
		int i = 0;
		for (; i < extent.Changes.Count && extent.Changes[i].Hour <= from; i++)
		{
			counts[extent.Changes[i].Tag] = counts.GetValueOrDefault(extent.Changes[i].Tag) + extent.Changes[i].Delta;
		}
		var best = new (int Count, long Hour)[3];
		void Look(long hour)
		{
			var sums = new int[3];
			foreach ((string tag, _) in members)
			{
				int side = SideAt(r, war, end, tag, hour);
				if (side > 0)
				{
					sums[side] += counts.GetValueOrDefault(tag);
				}
			}
			for (int side = 1; side <= 2; side++)
			{
				if (sums[side] > best[side].Count)
				{
					best[side] = (sums[side], hour);
				}
			}
		}
		Look(from);
		var joins = members.Values.SelectMany(m => m.Spans).SelectMany(s => new[] { s.From, s.To }).Where(h => h > from && h <= to).ToHashSet();
		var hours = new SortedSet<long>(joins);
		var hourChanges = new Dictionary<long, List<(string Tag, int Delta)>>();
		for (; i < extent.Changes.Count && extent.Changes[i].Hour <= to; i++)
		{
			(long hour, string tag, int delta) = extent.Changes[i];
			if (!members.ContainsKey(tag))
			{
				counts[tag] = counts.GetValueOrDefault(tag) + delta;
				continue;
			}
			if (!hourChanges.TryGetValue(hour, out var list))
			{
				hourChanges[hour] = list = new List<(string, int)>();
				hours.Add(hour);
			}
			list.Add((tag, delta));
		}
		foreach (long hour in hours)
		{
			if (hourChanges.TryGetValue(hour, out var list))
			{
				foreach ((string tag, int delta) in list)
				{
					counts[tag] = counts.GetValueOrDefault(tag) + delta;
				}
			}
			Look(hour);
		}
		return best;
	}

	public static CWikiMapScene? Scene(CWikiRecord r, CWikiMapPlaces places, int war, string lead1, string lead2, long begun, long ended)
	{
		CWikiWords w = r.Words;
		var members = r.WarSpans(war);
		long end = CWikiMapLand.WarEnd(r, war);
		// Its last hour fought: the hour before it ended, every country having left it as it ends; or today.
		long last = ended >= 0 ? Math.Max(begun, ended - 1) : r.Now;
		// A war the record found over at a load, its end unseen: its last map is as the record found it, not as it ended.
		bool unseen = ended >= 0 && r.WarEndUnseen(war) >= 0;
		int Side(string tag, long hour) => SideAt(r, war, end, tag, hour);
		// A war the record does not see begin, whose countries it saw join later, is first shown as the first of them joined.
		bool joined = false;
		if (!members.Keys.Any(tag => Side(tag, begun) > 0)
			&& members.Values.SelectMany(m => m.Spans).Select(s => s.From).Where(h => h > begun && h <= last).DefaultIfEmpty(-1).Min() is > 0 and long first)
		{
			begun = first;
			joined = true;
		}

		// Where it was fought: what passed between its sides while it was fought, and its land battles.
		HashSet<int> ground = Ground(r, places, war, end, begun, last);
		if (ground.Count == 0)
		{
			return null;
		}
		CWikiMapView view = places.ViewInside(Main(places, ground));
		if (view.Width == 0)
		{
			return null;
		}
		List<int> inView = places.InView(view);
		(int Count, long Hour)[] largest = Largest(r, war, members, end, begun, last);
		// Each side as it stood at an hour (CWikiWarSide), as the page's course names it: its leader's faction - "the Allies" -
		// else its leader's side, "Germany's side"; the game's first of the side where the record holds none of it then.
		(string Leader, string Faction) SideThen(int side, long hour) => CWikiWarSide.At(r, war, side, hour) is { Leader.Length: > 0 } then
			? then : (side == 1 ? lead1 : lead2, "");
		string Label(int side, long hour) => CWikiWarSide.Label(r, SideThen(side, hour));
		// A side at its largest: "Germany's side at its largest", and a faction, whose name may be plural, "the most land held by the Allies".
		string AtLargest(int side, long hour, bool first, bool step, int count)
		{
			var then = SideThen(side, hour);
			string name = Label(side, hour);
			string text = then.Faction.Length > 0
				? step ? w.Text("WIKI_WAR_MAP_STEP_MOST", "most land held by $SIDE$", ("SIDE", name))
				: first ? w.Text("WIKI_WAR_MAP_MOST", "the most land held by $SIDE$, $DATE$: $N$", ("SIDE", name), ("DATE", w.Date(hour)), ("N", Provinces(count)))
				: w.Text("WIKI_WAR_MAP_ALSO_MOST", "the most held by $SIDE$: $N$", ("SIDE", name), ("N", Provinces(count)))
				: step ? w.Text("WIKI_WAR_MAP_STEP_LARGEST", "$SIDE$ at its largest", ("SIDE", name))
				: first ? w.Text("WIKI_WAR_MAP_LARGEST", "$SIDE$ at its largest, $DATE$: $N$", ("SIDE", name), ("DATE", w.Date(hour)), ("N", Provinces(count)))
				: w.Text("WIKI_WAR_MAP_ALSO_LARGEST", "$SIDE$ at its largest: $N$", ("SIDE", name), ("N", Provinces(count)));
			return first ? CWikiWords.Capital(text) : text;
		}
		string Provinces(int n) => w.Counted(n, "WIKI_N_PROVINCES", "province", "provinces");
		// The moments: its start, each side's largest and its last; one an hour, its captions joined - a side at its largest as
		// the war began told with its start.
		var hours = new SortedSet<long> { begun, last };
		for (int side = 1; side <= 2; side++)
		{
			if (largest[side].Count > 0)
			{
				hours.Add(largest[side].Hour);
			}
		}
		var scene = new CWikiMapScene { View = view, FactionTint = CWikiMapFactions.Tint, NeutralFade = CWikiMapFactions.Fade };
		foreach (long hour in hours)
		{
			var parts = new List<string>();
			// Its short name, for the slider the fronts are stepped through by: "At its start", "Germany's side at its largest".
			var names = new List<string>();
			if (hour == begun)
			{
				parts.Add(joined ? w.Text("WIKI_WAR_MAP_JOINED", "As its first countries joined, $DATE$", ("DATE", w.Date(hour)))
					: w.Text("WIKI_WAR_MAP_START", "At its start, $DATE$", ("DATE", w.Date(hour))));
				names.Add(joined ? w.Text("WIKI_WAR_MAP_STEP_JOINED", "As its first countries joined") : w.Text("WIKI_WAR_MAP_STEP_START", "At its start"));
			}
			else if (hour == last)
			{
				// The land as it stood in its last hour fought, dated as the page dates its end.
				parts.Add(unseen ? w.Text("WIKI_WAR_MAP_FOUND_OVER", "As the record found it over, $DATE$", ("DATE", w.Date(Math.Max(ended, hour))))
					: ended >= 0 ? w.Text("WIKI_WAR_MAP_END", "As it ended, $DATE$", ("DATE", w.Date(Math.Max(ended, hour))))
					: w.Text("WIKI_WAR_MAP_NOW", "As it stands, $DATE$", ("DATE", w.Date(hour))));
				names.Add(unseen ? w.Text("WIKI_WAR_MAP_STEP_FOUND_OVER", "As found over")
					: ended >= 0 ? w.Text("WIKI_WAR_MAP_STEP_END", "As it ended") : w.Text("WIKI_WAR_MAP_STEP_NOW", "As it stands"));
			}
			for (int side = 1; side <= 2; side++)
			{
				if (largest[side].Count > 0 && largest[side].Hour == hour)
				{
					parts.Add(AtLargest(side, hour, parts.Count == 0, step: false, largest[side].Count));
					names.Add(AtLargest(side, hour, names.Count == 0, step: true, largest[side].Count));
				}
			}
			CWikiMapMoment moment = CWikiMapLand.Moment(r, places, inView, string.Join("; ", parts), hour, Side);
			moment.Name = string.Join("; ", names);
			// The key names the sides as they stood at the moment shown.
			moment.SideLabels = new[] { CWikiWords.Capital(Label(1, hour)), CWikiWords.Capital(Label(2, hour)) };
			CWikiMapLand.StressFronts(moment.Layers.OfType<CWikiMapBorders>().Single(), places);
			scene.Moments.Add(moment);
		}
		// Each side in its leading country's faction's colour, as a video of the war draws it; named, where no moment is
		// shown, as it stood at the last.
		(CWikiMapShade shade1, CWikiMapShade shade2) = CWikiMapFactions.Of(r, lead1, lead2, new[] { last, begun });
		string side1 = scene.Moments[^1].SideLabels![0], side2 = scene.Moments[^1].SideLabels![1];
		scene.Sides.Add((shade1, side1));
		scene.Sides.Add((shade2, side2));
		CWikiMapLand.ColourHolders(scene, r);
		CWikiUnitMap.Legend(scene, side1, side2, w);
		return scene;
	}
}
