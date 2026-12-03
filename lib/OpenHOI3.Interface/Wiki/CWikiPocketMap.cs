using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim.Playthrough;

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
		if (r.Record.TableNamed("pocket_province") is { } t)
		{
			int stage = CWikiRecord.C(t, "stage"), province = CWikiRecord.C(t, "province"), at = CWikiRecord.C(t, "at"), divisions = CWikiRecord.C(t, "divisions");
			foreach (var group in t.Where(CWikiRecord.C(t, "pocket"), pocket).GroupBy(row => t[row, stage]).OrderBy(g => g.Key))
			{
				int first = group.First();
				stages.Add((group.Key, group.Select(row => t[row, province]).ToHashSet(), t[first, at], t[first, divisions]));
			}
		}
		if (stages.Count == 0 && r.Record.Pockets.Open.FirstOrDefault(p => p.Number == pocket) is { } open)
		{
			for (int s = CPlaythroughPockets.StageFormed; s <= CPlaythroughPockets.StageLast; s++)
			{
				(IReadOnlyCollection<int> land, long hour, int divisions) = open.Stage(s, r.State.TotalHours);
				stages.Add((s, land.ToHashSet(), hour, divisions));
			}
		}
		return stages;
	}

	/// <summary>
	/// Who held a land province at an hour, as the record's changes of control tell it: the last change at or before the
	/// hour; before the first, whom that took it from; with none recorded, who holds it now.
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
		return province > 0 && province < r.State.Provinces.Count ? r.State.Province(province).Controller?.Value ?? "" : "";
	}

	/// <summary>
	/// A province's role in a frame: the pocket's where its land holds it; else by its holder then - the encircler's side
	/// where the encircler or one on its side in the war holds it, the trapped side's likewise, anyone else's other.
	/// </summary>
	public static EWikiMapRole Role(bool encircled, string holder, string trapped, string encircler, IReadOnlyDictionary<string, int> sides)
	{
		if (encircled)
		{
			return EWikiMapRole.Encircled;
		}
		if (holder.Length == 0)
		{
			return EWikiMapRole.Other;
		}
		int side = sides.TryGetValue(holder, out int s) ? s : 0;
		int encirclerSide = sides.TryGetValue(encircler, out int e) ? e : 0, trappedSide = sides.TryGetValue(trapped, out int t) ? t : 0;
		if (holder == encircler || (encirclerSide != 0 && side == encirclerSide))
		{
			return EWikiMapRole.EncirclerSide;
		}
		if (holder == trapped || (trappedSide != 0 && side == trappedSide))
		{
			return EWikiMapRole.TrappedSide;
		}
		return EWikiMapRole.Other;
	}

	/// <summary>The strip of a pocket, or null where the Wiki has no map or the record no land of it: its scene, a frame a moment.</summary>
	public static CWikiMapStrip? Strip(CWikiRecord r, int pocket, string trapped, string encircler, int war, bool holding) =>
		Scene(r, pocket, trapped, encircler, war, holding) is { } scene ? CWikiMapStrip.Of(scene) : null;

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
		CWikiMapView view = CWikiMapPainter.View(map, stages.SelectMany(s => s.Land));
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
		Dictionary<string, int> sides = war != 0 ? r.WarSides(war) : new();
		var scene = new CWikiMapScene { View = view };
		var shown = new HashSet<EWikiMapRole>();
		foreach ((int stage, HashSet<int> land, long hour, int divisions) in stages)
		{
			string date = w.ShortDate(hour), held = w.Counted(divisions, "WIKI_N_DIVISIONS", "division", "divisions");
			string caption = stage switch
			{
				CPlaythroughPockets.StageFormed => w.Text("WIKI_POCKET_MAP_FORMED", "As it formed, $DATE$: $D$", ("DATE", date), ("D", held)),
				CPlaythroughPockets.StageLargest => w.Text("WIKI_POCKET_MAP_LARGEST", "At its largest, $DATE$: $D$", ("DATE", date), ("D", held)),
				_ when holding => w.Text("WIKI_POCKET_MAP_NOW", "As it stands, $DATE$: $D$", ("DATE", date), ("D", held)),
				_ => w.Text("WIKI_POCKET_MAP_LAST", "Its last land, $DATE$: $D$", ("DATE", date), ("D", held)),
			};
			CWikiMapMoment moment = Moment(caption, hour, inView, map.IsSea, province => HolderAt(r, province, hour),
				(province, holder) => Role(land.Contains(province), holder, trapped, encircler, sides));
			foreach (CWikiMapFills fills in moment.Layers.OfType<CWikiMapFills>())
			{
				shown.UnionWith(fills.Shades.Values.Where(shade => !shade.IsSea).Select(shade => shade.Role));
			}
			scene.Moments.Add(moment);
		}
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
	/// A moment of a pocket's scene, at an hour: each province of the view shaded - a sea the sea's, a land province its role
	/// given who held it then - in one fills layer, and each land province's holder given to a borders layer over it, a thin
	/// line between provinces.
	/// </summary>
	public static CWikiMapMoment Moment(string caption, long hour, IEnumerable<int> inView, Func<int, bool> isSea, Func<int, string> holderAt,
		Func<int, string, EWikiMapRole> role)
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
			fills.Shades[province] = CWikiMapShade.Of(role(province, holder));
		}
		moment.Layers.Add(fills);
		moment.Layers.Add(borders);
		return moment;
	}
}
