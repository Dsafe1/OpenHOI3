using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Revolts;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// An encirclement's strip of small maps (<c>docs/mechanics/wiki.md</c>, sections 4, 5 and 5a): its land as it formed, at
/// its largest and its last - from the record's <c>pocket_province</c> once it has ended, from the pocket followed while
/// it holds - a scene of one view about all three, a moment a stage, every province in it given its role at its hour.
/// </summary>
public static class CWikiPocketMap
{
	/// <summary>
	/// A pocket's land at each stage, the hour it stood so and the divisions it held: as the record wrote it as it ended,
	/// or for one still holding, as it is followed - its last stage as it now stands. None for a pocket recorded before
	/// its land was kept.
	/// </summary>
	public static List<(int Stage, HashSet<int> Land, long Hour, int Divisions)> Stages(CWikiRecord r, int pocket)
	{
		var stages = new List<(int, HashSet<int>, long, int)>();
		if (r.Record.TableNamed("pocket_province") is not null && r.T("pocket_province") is { } t)
		{
			int stage = CWikiRecord.C(t, "stage"), province = CWikiRecord.C(t, "province"), at = CWikiRecord.C(t, "at"), divisions = CWikiRecord.C(t, "divisions");
			foreach (var group in t.Where(CWikiRecord.C(t, "pocket"), pocket).GroupBy(row => t[row, stage]).OrderBy(g => g.Key))
			{
				int first = group.First();
				stages.Add((group.Key, group.Select(row => t[row, province]).ToHashSet(), t[first, at], t[first, divisions]));
			}
		}
		if (stages.Count == 0 && !r.Past && r.Record.Pockets.Open.FirstOrDefault(p => p.Number == pocket) is { } open)
		{
			for (int s = CPlaythroughPockets.StageFormed; s <= CPlaythroughPockets.StageLast; s++)
			{
				(IReadOnlyCollection<int> land, long hour, int divisions) = open.Stage(s, r.Now);
				stages.Add((s, land.ToHashSet(), hour, divisions));
			}
		}
		return stages;
	}

	/// <summary>
	/// Who held a land province at an hour, as the record's changes of control tell it: the last change at or before the
	/// hour; before the first, whom that took it from; with none recorded, who held it before the whole record's first
	/// change of it - as of a past day, one the cut record has not reached - else who holds it now.
	/// </summary>
	public static string HolderAt(CWikiRecord r, int province, long hour)
	{
		var changes = r.ControlOf(province);
		for (int i = changes.Count - 1; i >= 0; i--)
		{
			if (changes[i].Hour <= hour)
			{
				return changes[i].To;
			}
		}
		if (changes.Count > 0)
		{
			return changes[0].From;
		}
		return r.FirstHolder(province);
	}

	/// <summary>
	/// A province's role in a frame: the pocket's where its land holds it; else by its holder's side then
	/// (<see cref="Side"/>) - the encircler's side, the trapped side, or other.
	/// </summary>
	public static EWikiMapRole Role(bool encircled, string holder, string trapped, string encircler, IReadOnlyDictionary<string, int> sides) =>
		encircled ? EWikiMapRole.Encircled : Side(holder, trapped, encircler, sides) switch
		{
			EncirclerSide => EWikiMapRole.EncirclerSide,
			TrappedSide => EWikiMapRole.TrappedSide,
			_ => EWikiMapRole.Other,
		};

	/// <summary>A pocket's scene's sides, numbered as its <see cref="CWikiMapScene.Sides"/>: the encircler's first, the trapped country's second.</summary>
	public const int EncirclerSide = 1, TrappedSide = 2;

	/// <summary>
	/// The side a holder stood on: the encircler's where it is the encircler or one on its side in the war, the trapped
	/// side's likewise - the encircler's asked first - and none (0) for anyone else or nobody.
	/// </summary>
	public static int Side(string holder, string trapped, string encircler, IReadOnlyDictionary<string, int> sides)
	{
		if (holder.Length == 0)
		{
			return 0;
		}
		int side = sides.TryGetValue(holder, out int s) ? s : 0;
		int encirclerSide = sides.TryGetValue(encircler, out int e) ? e : 0, trappedSide = sides.TryGetValue(trapped, out int t) ? t : 0;
		if (holder == encircler || (encirclerSide != 0 && side == encirclerSide))
		{
			return EncirclerSide;
		}
		if (holder == trapped || (trappedSide != 0 && side == trappedSide))
		{
			return TrappedSide;
		}
		return 0;
	}

	/// <summary>
	/// The strip of a pocket, or null where the Wiki has no map or the record no land of it: its scene, a frame a moment, in a
	/// row of small ones - its views are small, so three side by side cost little and read best.
	/// </summary>
	public static CWikiMapStrip? Strip(CWikiRecord r, int pocket, string trapped, string encircler, int war, bool holding) =>
		Scene(r, pocket, trapped, encircler, war, holding) is { } scene ? CWikiMapStrip.Of(scene, EWikiMapLayout.Row) : null;

	/// <summary>
	/// The scene of a pocket (<c>wiki.md</c>, section 5a), or null where the Wiki has no map or the record no land of it: one
	/// view about its stages' land, a moment a stage - each province in the view shaded by its role then, and its holder
	/// given to the borders - and the legend of the roles shown.
	/// </summary>
	public static CWikiMapScene? Scene(CWikiRecord r, int pocket, string trapped, string encircler, int war, bool holding)
	{
		if (r.Map is not { } map)
		{
			return null;
		}
		var stages = Stages(r, pocket);
		if (stages.Count == 0)
		{
			return null;
		}
		CWikiMapView view = View(map, stages.Select(s => s.Land));
		if (view.Width == 0)
		{
			return null;
		}
		var inView = new List<int>();
		for (int id = 1; id < map.Shapes.Count; id++)
		{
			CProvinceShape shape = map.Shapes[id];
			if (!shape.IsEmpty && view.Overlaps(shape.MinX, shape.MinY, shape.MaxX, shape.MaxY))
			{
				inView.Add(id);
			}
		}
		CWikiWords w = r.Words;
		var scene = new CWikiMapScene { View = view };
		var shown = new HashSet<EWikiMapRole>();
		(long Hour, HashSet<int> Land)? formed = null;
		foreach ((int stage, HashSet<int> land, long hour, int divisions) in stages)
		{
			// Each of the war's countries on the side it was on at the stage's hour: one that changed sides is of each in its turn.
			Dictionary<string, int> sides = war != 0 ? r.SideSpans(war).Keys.ToDictionary(t => t, t => r.SideAt(war, t, hour)) : new();
			// A pocket at its largest as it formed is one frame, not the same picture twice.
			if (stage == CPlaythroughPockets.StageFormed)
			{
				formed = (hour, land);
			}
			else if (stage == CPlaythroughPockets.StageLargest && formed is { } first && first.Hour == hour && first.Land.SetEquals(land))
			{
				continue;
			}
			string date = w.ShortDate(hour), held = w.Counted(divisions, "WIKI_N_DIVISIONS", "division", "divisions");
			string caption = stage switch
			{
				CPlaythroughPockets.StageFormed => w.Text("WIKI_POCKET_MAP_FORMED", "As it formed, $DATE$: $D$", ("DATE", date), ("D", held)),
				CPlaythroughPockets.StageLargest => w.Text("WIKI_POCKET_MAP_LARGEST", "At its largest, $DATE$: $D$", ("DATE", date), ("D", held)),
				_ when holding => w.Text("WIKI_POCKET_MAP_NOW", "As it stands, $DATE$: $D$", ("DATE", date), ("D", held)),
				_ => w.Text("WIKI_POCKET_MAP_LAST", "Its last land, $DATE$: $D$", ("DATE", date), ("D", held)),
			};
			(string more, List<CWikiMapLayer> over) = Overlays(r, map, view, pocket, stage, land, hour, divisions, trapped, encircler, sides, holding);
			CWikiMapMoment moment = Moment(caption + more, hour, inView, map.IsSea, province => HolderAt(r, province, hour),
				(province, holder) => Role(land.Contains(province), holder, trapped, encircler, sides), holder => Side(holder, trapped, encircler, sides));
			moment.Layers.AddRange(over);
			foreach (CWikiMapFills fills in moment.Layers.OfType<CWikiMapFills>())
			{
				shown.UnionWith(fills.Shades.Values.Where(shade => !shade.IsSea).Select(shade => shade.Role));
			}
			scene.Moments.Add(moment);
		}
		// Each holder's colour for the political and mixed modes, and the two sides.
		foreach (CWikiMapBorders borders in scene.Moments.SelectMany(m => m.Layers).OfType<CWikiMapBorders>())
		{
			foreach (string holder in borders.Holders.Values)
			{
				if (holder.Length > 0 && !scene.Countries.ContainsKey(holder) && CountryColour(r, holder) is { } colour)
				{
					scene.Countries[holder] = colour;
				}
			}
		}
		scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), w.Text("WIKI_POCKET_MAP_KEY_ENCIRCLER", "$C$ and allies", ("C", r.Country(encircler)))));
		scene.Sides.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), w.Text("WIKI_POCKET_MAP_KEY_TRAPPED", "$C$'s side", ("C", r.Country(trapped)))));
		// The legend: each role a frame shows, the sea aside.
		if (shown.Contains(EWikiMapRole.Encircled))
		{
			scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Encircled), w.Text("WIKI_POCKET_MAP_KEY_ENCIRCLED", "Encircled")));
		}
		if (shown.Contains(EWikiMapRole.EncirclerSide))
		{
			scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), w.Text("WIKI_POCKET_MAP_KEY_ENCIRCLER", "$C$ and allies", ("C", r.Country(encircler)))));
		}
		if (shown.Contains(EWikiMapRole.TrappedSide))
		{
			scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.TrappedSide), w.Text("WIKI_POCKET_MAP_KEY_TRAPPED", "$C$'s side", ("C", r.Country(trapped)))));
		}
		if (shown.Contains(EWikiMapRole.Other))
		{
			scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Other), w.Text("WIKI_POCKET_MAP_KEY_OTHER", "Others")));
		}
		return scene;
	}

	/// <summary>
	/// A country's colour as the game's political map colours its land (<c>CCountry.Color</c>), undimmed - a page tells of
	/// what was, not of what the player knows; none for a tag the game has no country of.
	/// </summary>
	public static CWikiMapShade? CountryColour(CWikiRecord r, string tag)
	{
		if (r.State.Country(new CCountryTag(tag)) is not { } country)
		{
			return null;
		}
		static byte Byte(float f) => (byte)Math.Clamp((int)Math.Round(f * 255), 0, 255);
		return CWikiMapShade.Colour(Byte(country.Color.R), Byte(country.Color.G), Byte(country.Color.B));
	}

	/// <summary>
	/// A moment of a pocket's scene, at an hour: each province of the view shaded - a sea the sea's, a land province its role
	/// given who held it then - in one fills layer, and each land province's holder given to a borders layer over it, a thin
	/// line between provinces.
	/// </summary>
	public static CWikiMapMoment Moment(string caption, long hour, IEnumerable<int> inView, Func<int, bool> isSea, Func<int, string> holderAt,
		Func<int, string, EWikiMapRole> role) => Moment(caption, hour, inView, isSea, holderAt, role, null);

	/// <summary>A moment as <see cref="Moment(string, long, IEnumerable{int}, Func{int, bool}, Func{int, string}, Func{int, string, EWikiMapRole})"/>, each land province's side given to the borders as well, where it is on one.</summary>
	public static CWikiMapMoment Moment(string caption, long hour, IEnumerable<int> inView, Func<int, bool> isSea, Func<int, string> holderAt,
		Func<int, string, EWikiMapRole> role, Func<string, int>? side)
	{
		var moment = new CWikiMapMoment { Caption = caption, Hour = hour };
		var fills = new CWikiMapFills();
		var borders = new CWikiMapBorders();
		foreach (int province in inView)
		{
			if (isSea(province))
			{
				fills.Shades[province] = CWikiMapShade.Of(EWikiMapRole.Sea);
				continue;
			}
			string holder = holderAt(province);
			borders.Holders[province] = holder;
			if (side?.Invoke(holder) is > 0 and int on)
			{
				borders.Sides[province] = on;
			}
			fills.Shades[province] = CWikiMapShade.Of(role(province, holder));
		}
		moment.Layers.Add(fills);
		moment.Layers.Add(borders);
		return moment;
	}

	/// <summary>A pocket's figure of its men trapped: its capitals 1/<see cref="LabelShare"/> of the view's height.</summary>
	public const int LabelShare = 13;

	/// <summary>
	/// What a stage of a pocket shows over its land, and the words its caption takes for it (<c>wiki.md</c>, section 5a): the trapped divisions as counters where
	/// they stood at its hour - every division of the trapped side in its land then, drawn only where they are as many as the
	/// record counted for the stage - and the enemy's divisions in the land beside it, each stack's men as of the last month's
	/// turn where every unit of it was counted then; and over the pocket, large, its men: as it formed and at its last the
	/// record's own count of that look (<c>pocket_started</c>, <c>pocket_ended</c>, or the pocket followed now), at its
	/// largest the month's turn's sum of the divisions drawn. The caption says each figure's date.
	/// </summary>
	public static (string Caption, List<CWikiMapLayer> Layers) Overlays(CWikiRecord r, CMap map, CWikiMapView view, int pocket, int stage, HashSet<int> land,
		long hour, int divisions, string trapped, string encircler, IReadOnlyDictionary<string, int> sides, bool holding)
	{
		string caption = "";
		var layers = new List<CWikiMapLayer>();
		CWikiWords w = r.Words;
		// The holders of its land then: the divisions the record counted in it are theirs, a rising's aside.
		var holders = land.Select(p => HolderAt(r, p, hour)).Where(h => h.Length > 0).ToHashSet();
		bool OfTrapped(string owner) => holders.Contains(owner);
		var ring = new HashSet<int>();
		foreach (int province in land)
		{
			foreach (int n in map.Neighbours[province])
			{
				if (n > 0 && n < map.Shapes.Count && !map.IsSea(n) && !land.Contains(n) && !map.Shapes[n].IsEmpty
					&& view.Overlaps(map.Shapes[n].MinX, map.Shapes[n].MinY, map.Shapes[n].MaxX, map.Shapes[n].MaxY))
				{
					ring.Add(n);
				}
			}
		}
		var places = new HashSet<int>(land);
		places.UnionWith(ring);
		var inside = new List<(int Unit, int Province)>();
		var around = new List<(int Unit, int Province)>();
		var owners = new Dictionary<int, string>();
		foreach ((int unit, string owner, int province) in CWikiMapMen.StandingIn(r, places, hour))
		{
			if (!r.IsDivision(unit) || CRebelFactions.IsRebels(new CCountryTag(owner)))
			{
				continue;
			}
			if (land.Contains(province) && OfTrapped(owner))
			{
				inside.Add((unit, province));
				owners[unit] = owner;
			}
			else if (ring.Contains(province) && Side(owner, trapped, encircler, sides) == EncirclerSide)
			{
				around.Add((unit, province));
				owners[unit] = owner;
			}
		}
		// The trapped as the record counted them, or none drawn: a count that differs is no picture of the stage. It differs
		// where a division was counted at the next step of a move it was making out of the enemy's land, which the record
		// does not keep. The caption says so.
		int found = inside.Count;
		if (inside.Count != divisions)
		{
			inside.Clear();
		}

		(long turn, Dictionary<int, long> month) = CWikiMapMen.Month(r, hour);
		// A stack in its owner's colour where one country owns it all, else in its side's role shade; and every stack in its
		// side's role shade where a country of one side is coloured near one of the other's (CloseColours) - two greens
		// side by side tell nothing apart.
		CWikiMapShade? Owned(IEnumerable<int> units) => units.Select(u => owners[u]).Distinct().ToList() is { Count: 1 } one && CountryColour(r, one[0]) is { } c ? c : null;
		var ownColours = new List<(int Side, CWikiMapShade Shade)>();
		foreach ((var units, int side) in new[] { (around, EncirclerSide), (inside, TrappedSide) })
		{
			foreach (var stack in units.GroupBy(u => u.Province))
			{
				if (Owned(stack.Select(u => u.Unit)) is { } shade)
				{
					ownColours.Add((side, shade));
				}
			}
		}
		bool roles = ownColours.Any(a => a.Side == EncirclerSide && ownColours.Any(b => b.Side == TrappedSide && CloseColours(a.Shade, b.Shade)));
		var markers = new CWikiMapItems<CWikiMapMarker>();
		bool stackMen = false;
		void Stacks(List<(int Unit, int Province)> units, EWikiMapRole role)
		{
			foreach (var stack in units.GroupBy(u => u.Province).OrderBy(g => g.Key))
			{
				List<int> ids = stack.Select(u => u.Unit).ToList();
				CWikiMapShade shade = !roles && Owned(ids) is { } own ? own : CWikiMapShade.Of(role);
				long? men = ids.All(month.ContainsKey) ? ids.Sum(u => month[u]) : null;
				stackMen |= men is not null;
				CWikiMapPoint at = CWikiMapPoint.Of(map, stack.Key);
				for (int i = 0; i < ids.Count; i++)
				{
					markers.Items.Add(new CWikiMapMarker
					{
						At = at,
						Type = r.CounterTypeNow(ids[i]),
						Shade = shade,
						Size = CWikiBattleMap.CounterSize(r, ids[i]),
						Label = i == ids.Count - 1 && men is { } sum ? CWikiWords.Figure(sum) : "",
						Link = new CWikiAddress(EWikiKind.Unit, ids[i].ToString(System.Globalization.CultureInfo.InvariantCulture)),
					});
				}
			}
		}
		Stacks(around, EWikiMapRole.EncirclerSide);
		Stacks(inside, EWikiMapRole.TrappedSide);

		// Its men: the record's own count where the look of the stage wrote one, else the month's sum of the divisions drawn.
		long? trappedMen = null;
		bool ofMonth = false;
		if (stage == CPlaythroughPockets.StageFormed && StartedMen(r, pocket) is { } formedMen)
		{
			trappedMen = formedMen;
		}
		else if (stage == CPlaythroughPockets.StageLast && LastMen(r, pocket, divisions, holding) is { } lastMen)
		{
			trappedMen = lastMen;
		}
		else if (inside.Count > 0 && inside.All(u => month.ContainsKey(u.Unit)))
		{
			trappedMen = inside.Sum(u => month[u.Unit]);
			ofMonth = true;
		}
		if (trappedMen is { } m && m > 0)
		{
			caption += ofMonth
				? w.Text("WIKI_POCKET_MAP_MEN_ON", " ($M$ men on $DATE$)", ("M", CWikiWords.Figure(m)), ("DATE", w.ShortDate(turn)))
				: w.Text("WIKI_POCKET_MAP_MEN", ", $M$ men", ("M", CWikiWords.Figure(m)));
			var labels = new CWikiMapItems<CWikiMapLabel>();
			labels.Items.Add(Label(map, view, land, CWikiWords.Figure(m), markers.Items.Select(k => (k.At.X, k.At.Y)).Distinct().ToList()));
			layers.Add(labels);
		}
		if (markers.Items.Count > 0)
		{
			// Those beside it by their country only where every one of them is the encircler's own; else by its side.
			bool ownAround = around.All(u => owners[u.Unit] == encircler);
			string side = CWikiWarPage.NameText(r, encircler);
			string who = (inside.Count > 0, around.Count > 0) switch
			{
				(true, true) => ownAround ? w.Text("WIKI_POCKET_MAP_COUNTERS_BOTH", "the divisions in it and the $E$ ones beside it", ("E", r.Adjective(encircler)))
					: w.Text("WIKI_POCKET_MAP_COUNTERS_BOTH_SIDE", "the divisions in it and those of $C$'s side beside it", ("C", side)),
				(true, false) => w.Text("WIKI_POCKET_MAP_COUNTERS_IN", "the divisions in it"),
				_ => ownAround ? w.Text("WIKI_POCKET_MAP_COUNTERS_AROUND", "the $E$ divisions beside it", ("E", r.Adjective(encircler)))
					: w.Text("WIKI_POCKET_MAP_COUNTERS_AROUND_SIDE", "the divisions of $C$'s side beside it", ("C", side)),
			};
			// Two dates in one picture said apart: where the figure over the pocket is of the stage's hour and the stacks' men
			// of the month's turn before it.
			bool twoDates = stackMen && !ofMonth && trappedMen is > 0 && CWikiRecord.DateOf(turn) != CWikiRecord.DateOf(hour);
			caption += twoDates
				? w.Text("WIKI_POCKET_MAP_COUNTERS_MEN_TURN", ". Counters: $WHO$ on $HOUR$, each stack's men as of the month's turn before, $DATE$",
					("WHO", who), ("HOUR", w.ShortDate(hour)), ("DATE", w.ShortDate(turn)))
				: stackMen
				? w.Text("WIKI_POCKET_MAP_COUNTERS_MEN", ". Counters: $WHO$ then, each stack's men as of $DATE$", ("WHO", who), ("DATE", w.ShortDate(turn)))
				: w.Text("WIKI_POCKET_MAP_COUNTERS", ". Counters: $WHO$ then", ("WHO", who));
			layers.Add(markers);
		}
		// The trapped not drawn, and why: those found in its land at the hour were not the divisions the record counted.
		if (inside.Count == 0 && divisions > 0)
		{
			caption += w.Text("WIKI_POCKET_MAP_TRAPPED_NOT_DRAWN", ". The trapped are not drawn: $M$ found in its land at that hour, not the $N$ the record counted",
				("M", found == 0 ? w.Text("WIKI_NONE_WERE", "none were") : w.Counted(found, "WIKI_N_DIVISIONS_WERE", "division was", "divisions were")), ("N", CWikiWords.Figure(divisions)));
		}
		return (caption, layers);
	}

	/// <summary>
	/// Whether two countries' colours are too near to tell two sides' counters apart: closer than 180 by the weighted RGB
	/// distance ("redmean", red and blue weighted by how red the pair is), on which the United States' olive green
	/// (107, 142, 35) and Italy's green (116, 195, 101) are 150 apart.
	/// </summary>
	public static bool CloseColours(CWikiMapShade a, CWikiMapShade b)
	{
		double mean = (a.R + b.R) / 2.0, dr = a.R - b.R, dg = a.G - b.G, db = a.B - b.B;
		return Math.Sqrt((2 + mean / 256) * dr * dr + 4 * dg * dg + (2 + (255 - mean) / 256) * db * db) < 180;
	}

	/// <summary>A pocket's men as it formed, as the record told it (<c>pocket_started</c>); null where it has no row.</summary>
	private static long? StartedMen(CWikiRecord r, int pocket)
	{
		CPlaythroughTable started = r.T("pocket_started");
		int row = started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
		return row < 0 ? null : started[row, CWikiRecord.C(started, "men")];
	}

	/// <summary>
	/// A pocket's men at its last look: as it ended, the record's <c>pocket_ended</c>, counted at the look its last land is
	/// of - only where it counts the stage's divisions too; or, still holding, as it is followed now.
	/// </summary>
	private static long? LastMen(CWikiRecord r, int pocket, int divisions, bool holding)
	{
		CPlaythroughTable ended = r.T("pocket_ended");
		int row = ended.Where(CWikiRecord.C(ended, "pocket"), pocket).FirstOrDefault(-1);
		if (row >= 0)
		{
			return ended[row, CWikiRecord.C(ended, "divisions")] == divisions ? ended[row, CWikiRecord.C(ended, "men")] : null;
		}
		return holding && !r.Past && r.Record.Pockets.Open.FirstOrDefault(p => p.Number == pocket) is { } open && open.Units.Count == divisions ? open.Men : null;
	}

	/// <summary>
	/// The pocket's figure, large: over the middle of its land's box, just north of it where there is room in the view, else
	/// just south of it, else on it - then moved to the nearest place clear of the stacks of counters, so that it covers
	/// none, if there is one near - and kept inside the view. <paramref name="stacks"/> are the points counters stand at.
	/// </summary>
	public static CWikiMapLabel Label(CMap map, CWikiMapView view, IEnumerable<int> land, string text, IReadOnlyList<(int X, int Y)>? stacks = null)
	{
		int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
		foreach (int p in land.Where(p => p > 0 && p < map.Shapes.Count && !map.Shapes[p].IsEmpty))
		{
			CProvinceShape shape = map.Shapes[p];
			(minX, minY, maxX, maxY) = (Math.Min(minX, shape.MinX), Math.Min(minY, shape.MinY), Math.Max(maxX, shape.MaxX), Math.Max(maxY, shape.MaxY));
		}
		return Label(view, minX == int.MaxValue ? null : (minX, minY, maxX, maxY), text, stacks ?? Array.Empty<(int, int)>());
	}

	/// <summary>The figure as <see cref="Label(CMap, CWikiMapView, IEnumerable{int}, string, IReadOnlyList{ValueTuple{int, int}}?)"/>, the land's box given (map pixels, y counting north).</summary>
	public static CWikiMapLabel Label(CWikiMapView view, (int MinX, int MinY, int MaxX, int MaxY)? box, string text, IReadOnlyList<(int X, int Y)> stacks)
	{
		int height = Math.Max(6, view.Height / LabelShare);
		(double w, double t) = CWikiVideoLabels.SizeOf(text, height);
		double left = view.X + w / 2, right = Math.Max(left, view.X + view.Width - w / 2);
		double top = view.Y + view.Height - t / 2, bottom = view.Y + t / 2;
		if (box is not { } b)
		{
			return new CWikiMapLabel { At = CWikiMapPoint.At(view.X + view.Width / 2, view.Y + view.Height / 2), Text = text, Height = height };
		}
		double x = (b.MinX + b.MaxX + 1) / 2.0, y;
		if (b.MaxY + 1 + t / 2 <= top)
		{
			y = b.MaxY + 1 + t / 2;
		}
		else if (b.MinY - t / 2 >= bottom)
		{
			y = b.MinY - t / 2;
		}
		else
		{
			y = (b.MinY + b.MaxY + 1) / 2.0;
		}
		x = Math.Clamp(x, left, right);
		y = Math.Clamp(y, bottom, top);
		// A stack of counters and the words under it, near enough: some two counters across and high about its point, a
		// counter a twentieth of the view's height.
		double counter = view.Height / 20.0;
		bool Clear(double cx, double cy) => stacks.All(p => Math.Abs(p.X - cx) >= (w + 2.4 * counter) / 2 || Math.Abs(p.Y - 0.3 * counter - cy) >= (t + 2.6 * counter) / 2);
		if (!Clear(x, y))
		{
			// The nearest place clear of them, a fifth of a capital's height a step, up to four capitals' height away.
			double step = height * 0.2;
			foreach ((int i, int j) in Enumerable.Range(-20, 41).SelectMany(i => Enumerable.Range(-20, 41).Select(j => (i, j)))
				.OrderBy(s => s.i * s.i + s.j * s.j).ThenBy(s => -s.j).ThenBy(s => s.i))
			{
				double cx = x + i * step, cy = y + j * step;
				if (cx >= left && cx <= right && cy >= bottom && cy <= top && Clear(cx, cy))
				{
					(x, y) = (cx, cy);
					break;
				}
			}
		}
		return new CWikiMapLabel { At = CWikiMapPoint.At((int)Math.Round(x), (int)Math.Round(y)), Text = text, Height = height };
	}

	/// <summary>How many provinces a pocket's close view reaches past its land and the land beside it, on each side.</summary>
	public const double CloseMargin = 2;

	/// <summary>The least a pocket's close view shows, in map pixels: a battle's close-up's (<see cref="CWikiBattleMap.ViewMinWidth"/>).</summary>
	public const int CloseMinWidth = CWikiBattleMap.ViewMinWidth;

	/// <summary>
	/// The view of a pocket's strip (<c>wiki.md</c>, section 5a). The far one,
	/// <see cref="CWikiMapPainter.View(CMap, IEnumerable{int})"/> about the stages' land - half its size again on each side,
	/// at least 165 by 110 map pixels - frames a large pocket, and is kept wherever it is more than its least. Where it is
	/// its least, the pocket too small to frame itself, the close one where that is narrower: <see cref="Close"/> about the
	/// land and every land province beside it in any stage, where the encircler's counters stand - so that a pocket of a
	/// province or two, which the far one left a speck among a dozen provinces each way, fills the picture with its
	/// counters about it.
	/// </summary>
	public static CWikiMapView View(CMap map, IEnumerable<HashSet<int>> lands) => View(map.Shapes, map.Neighbours, map.IsSea, lands, map.Width, map.Height);

	/// <summary>The view as <see cref="View(CMap, IEnumerable{HashSet{int}})"/>, the map's shapes, neighbours and sea given.</summary>
	public static CWikiMapView View(IReadOnlyList<CProvinceShape> shapes, IReadOnlyList<int[]> neighbours, Func<int, bool> isSea, IEnumerable<HashSet<int>> lands,
		int mapWidth, int mapHeight)
	{
		var land = new HashSet<int>();
		foreach (HashSet<int> stage in lands)
		{
			land.UnionWith(stage);
		}
		CWikiMapView far = CWikiMapPainter.View(shapes, land, mapWidth, mapHeight);
		if (far.Width == 0 || far.Width > CWikiMapPainter.MinWidth)
		{
			return far;
		}
		bool Drawn(int p) => p > 0 && p < shapes.Count && !shapes[p].IsEmpty;
		var about = new HashSet<int>(land.Where(Drawn));
		foreach (int province in land.Where(Drawn))
		{
			about.UnionWith(neighbours[province].Where(n => Drawn(n) && !isSea(n)));
		}
		CWikiMapView close = Close(shapes, about.Where(p => !isSea(p)), about, mapWidth, mapHeight);
		return close.Width > 0 && close.Width < far.Width ? close : far;
	}

	/// <summary>
	/// A close view of some provinces: their box, reaching <see cref="CloseMargin"/> provinces further on each side - a
	/// province the median of <paramref name="land"/>'s, as the square root of its pixels - made 3:2 about its centre, at
	/// least <see cref="CloseMinWidth"/> wide, and moved inside the map. Empty where none is on the raster or none is land.
	/// </summary>
	public static CWikiMapView Close(IReadOnlyList<CProvinceShape> shapes, IEnumerable<int> land, IEnumerable<int> provinces, int mapWidth, int mapHeight)
	{
		List<double> sizes = land.Where(p => p > 0 && p < shapes.Count && !shapes[p].IsEmpty).Select(p => Math.Sqrt(shapes[p].PixelCount)).OrderBy(s => s).ToList();
		List<CProvinceShape> boxes = provinces.Where(p => p > 0 && p < shapes.Count && !shapes[p].IsEmpty).Select(p => shapes[p]).ToList();
		if (sizes.Count == 0 || boxes.Count == 0 || mapWidth <= 0 || mapHeight <= 0)
		{
			return default;
		}
		double reach = CloseMargin * sizes[sizes.Count / 2];
		int minX = boxes.Min(b => b.MinX), maxX = boxes.Max(b => b.MaxX), minY = boxes.Min(b => b.MinY), maxY = boxes.Max(b => b.MaxY);
		double centreX = (minX + maxX + 1) / 2.0, centreY = (minY + maxY + 1) / 2.0;
		double width = maxX - minX + 1 + 2 * reach, height = maxY - minY + 1 + 2 * reach;
		if (width < height * CWikiMapPainter.Aspect)
		{
			width = height * CWikiMapPainter.Aspect;
		}
		height = Math.Max(width, CloseMinWidth) / CWikiMapPainter.Aspect;
		width = height * CWikiMapPainter.Aspect;
		if (height > mapHeight)
		{
			height = mapHeight;
			width = height * CWikiMapPainter.Aspect;
		}
		if (width > mapWidth)
		{
			width = mapWidth;
			height = width / CWikiMapPainter.Aspect;
		}
		int w = Math.Max(1, (int)Math.Round(width)), h = Math.Max(1, (int)Math.Round(height));
		int x = Math.Clamp((int)Math.Round(centreX - w / 2.0), 0, mapWidth - w);
		int y = Math.Clamp((int)Math.Round(centreY - h / 2.0), 0, mapHeight - h);
		return new CWikiMapView(x, y, w, h);
	}
}
