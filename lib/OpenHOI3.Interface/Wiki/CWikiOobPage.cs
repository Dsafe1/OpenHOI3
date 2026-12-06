using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's order of battle, <c>wiki://oob/GER</c> (<c>docs/mechanics/wiki.md</c>, section 4): its units now as the
/// game's order of battle browser holds them - a fold a headquarters, its units under it in the browser's order - and
/// every unit it has had that is gone, by the headquarters it served under last, each with when and how it went.
/// </summary>
public static class CWikiOobPage
{
	/// <summary>An order of battle of this many units or fewer shows every headquarters open; a larger one only the topmost.</summary>
	public const int AllOpenUpTo = 60;

	/// <summary>A history of this many units gone or fewer shows every group open; a longer one every group shut.</summary>
	public const int HistoryOpenUpTo = 25;

	/// <summary>How many units a list or a group's timeline shows before "Show all".</summary>
	public const int Cap = 15;

	/// <summary>How many of a unit's brigade types are named before "…".</summary>
	private const int ShownTypes = 4;

	public static CWikiAddress Address(string tag) => new(EWikiKind.Oob, tag);

	/// <summary>"Order of battle of Germany", "Order of battle of the United Kingdom".</summary>
	public static string Title(CWikiRecord r, string tag) => r.Words.Text("WIKI_OOB_TITLE", "Order of battle of $COUNTRY$",
		("COUNTRY", (r.TakesThe(tag) ? r.Words.Text("WIKI_THE", "the") + " " : "") + r.Country(tag)));

	private static bool IsHeadquarters(EUnitKind kind) => kind is EUnitKind.Theatre or EUnitKind.ArmyGroup or EUnitKind.Army or EUnitKind.Corps;

	/// <summary>
	/// A unit gone from a country: when, why, where, who had it after where it was handed over, the headquarters it
	/// served under last (0 none) and what it was.
	/// </summary>
	private readonly record struct Gone(int Unit, long Hour, EUnitRemoval Reason, int Province, string HandedTo, int Headquarters, EUnitKind Kind);

	public static CWikiPage? Build(CWikiRecord r, string tag)
	{
		if (r.State.Country(new CCountryTag(tag)) is not { } country)
		{
			return null;
		}
		CWikiWords w = r.Words;
		// The browser's roots: every unit nothing commands, in the order the country keeps them.
		var roots = new List<CUnit>();
		int total = 0;
		foreach (CUnit unit in country.UnitsInOrder())
		{
			total++;
			if (unit.Parent is null)
			{
				roots.Add(unit);
			}
		}
		// Where each unit stands in the tree, top down: the history's groups follow it.
		var order = new Dictionary<int, int>();
		void Walk(CUnit unit)
		{
			order[unit.Id] = order.Count;
			foreach (CUnit child in unit.Children)
			{
				Walk(child);
			}
		}
		roots.ForEach(Walk);
		var gone = GoneFrom(r, tag, country);

		var page = new CWikiPage(Address(tag), Title(r, tag))
		{
			Kind = w.Text("WIKI_KIND_OOB", "Order of battle"),			Flag = tag,
		};
		Lead(r, tag, country, gone, page.Lead);

		// Its order of battle now: an army's headquarters with everything under them, then the fleets and wings no
		// headquarters commands, then what it has lent.
		var current = new CWikiSection(w.Text("WIKI_SECTION_CURRENT_OOB", "Current order of battle"));
		bool allOpen = total <= AllOpenUpTo;
		var land = roots.Where(u => u.Kind is not (EUnitKind.Navy or EUnitKind.Air)).ToList();
		if (land.Count > 0)
		{
			current.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_OOB_ARMY", "Army") });
			AddTree(r, tag, current.Blocks, land);
			// The same as a list, shut: what each division holds and its strength, and words that find in page and a copy read.
			var asList = new CWikiFold { Label = w.Text("WIKI_OOB_AS_LIST", "The army as a list"), Count = Kinds(w, 0, land.Sum(u => Count(u, EUnitKind.Division)),
				land.Sum(u => Count(u, EUnitKind.Navy)), land.Sum(u => Count(u, EUnitKind.Air))) };
			AddUnits(r, asList.Blocks, land, 0, allOpen);
			current.Blocks.Add(new CWikiBlock { Fold = asList });
		}
		foreach ((EUnitKind kind, string heading) in new[] { (EUnitKind.Navy, w.Text("WIKI_OOB_NAVY", "Navy")), (EUnitKind.Air, w.Text("WIKI_OOB_AIR", "Air force")) })
		{
			var units = roots.Where(u => u.Kind == kind).ToList();
			if (units.Count > 0)
			{
				current.Blocks.Add(new CWikiBlock { Subheading = heading });
				AddUnits(r, current.Blocks, units, 0, allOpen);
			}
		}
		var lentOut = Lent(country);
		if (lentOut.Count > 0)
		{
			var lent = new CWikiList { Cap = Cap };
			foreach ((CUnit unit, CCountryTag holder) in lentOut)
			{
				int under = Below(unit).Count(b => b.Kind == EUnitKind.Division);
				lent.Items.Add(Join(UnitRun(r, unit), w.Runs("WIKI_OOB_LENT_TO", " ($KIND$$UNDER$), lent to $COUNTRY$", ("KIND", Plain(CWikiUnitPage.KindName(w, unit.Kind))),
					("UNDER", Plain(under > 0 ? w.Text("WIKI_OOB_WITH", " with $N$", ("N", w.Counted(under, "WIKI_N_DIVISIONS", "division", "divisions"))) : "")),
					("COUNTRY", Country(r, holder.Value)))));
			}
			current.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_OOB_LENT", "Lent to other countries") });
			current.Blocks.Add(new CWikiBlock { List = lent });
		}
		if (current.Blocks.Count > 0)
		{
			page.Sections.Add(current);
		}

		if (gone.Count > 0)
		{
			page.Sections.Add(History(r, gone, order));
		}
		AddDivisionFlow(r, page, country, gone);
		return page;
	}

	/// <summary>
	/// The lead: what it has now by kind, and what it has lost since the start - in war, and otherwise.
	/// </summary>
	private static void Lead(CWikiRecord r, string tag, CCountry country, List<Gone> gone, List<CWikiRun> lead)
	{
		CWikiWords w = r.Words;
		int headquarters = 0, divisions = 0, fleets = 0, wings = 0;
		foreach (CUnit unit in country.AllUnits())
		{
			switch (unit.Kind)
			{
				case EUnitKind.Division: divisions++; break;
				case EUnitKind.Navy: fleets++; break;
				case EUnitKind.Air: wings++; break;
				default: headquarters++; break;
			}
		}
		List<CWikiRun> named = Capitalised(Prose(r, tag));
		var now = Kinds(w, headquarters, divisions, fleets, wings);
		int lentOut = Lent(country).Count;
		string lent = lentOut > 0
			? w.Text("WIKI_OOB_LEAD_LENT", ", and has lent $N$ to other countries", ("N", w.Counted(lentOut, "WIKI_N_UNITS", "unit", "units")))
			: "";
		lead.AddRange(now.Length > 0
			? w.Runs("WIKI_OOB_LEAD", "$NAME$ has $UNITS$$LENT$. ", ("NAME", named), ("UNITS", Plain(now)), ("LENT", Plain(lent)))
			: w.Runs("WIKI_OOB_LEAD_NONE", "$NAME$ has no units$LENT$. ", ("NAME", named), ("LENT", Plain(lent))));
		var lost = gone.Where(g => g.HandedTo.Length == 0 && IsLoss(g.Reason)).ToList();
		string lostKinds = Kinds(w, lost.Count(g => IsHeadquarters(g.Kind)), lost.Count(g => g.Kind == EUnitKind.Division),
			lost.Count(g => g.Kind == EUnitKind.Navy), lost.Count(g => g.Kind == EUnitKind.Air));
		int otherwise = gone.Count - lost.Count;
		if (lostKinds.Length > 0)
		{
			lead.AddRange(Plain(w.Text("WIKI_OOB_LEAD_LOST", "Since the start it has lost $UNITS$", ("UNITS", lostKinds))
				+ (otherwise == 1 ? w.Text("WIKI_OOB_LEAD_LOST_AND_ONE", "; one more has been merged, disbanded or handed over")
					: otherwise > 1 ? w.Text("WIKI_OOB_LEAD_LOST_AND", "; $N$ more have been merged, disbanded or handed over", ("N", w.Count(otherwise))) : "") + "."));
		}
		else if (otherwise > 0)
		{
			lead.AddRange(Plain(otherwise == 1 ? w.Text("WIKI_OOB_LEAD_OTHERWISE_ONE", "Since the start one of its units has been merged, disbanded or handed over.")
				: w.Text("WIKI_OOB_LEAD_OTHERWISE", "Since the start $N$ of its units have been merged, disbanded or handed over.", ("N", w.Count(otherwise)))));
		}
	}

	/// <summary>"31 headquarters, 142 divisions, 12 fleets and 40 air wings", a kind of none left out; empty for none at all.</summary>
	private static string Kinds(CWikiWords w, int headquarters, int divisions, int fleets, int wings)
	{
		var parts = new List<string>();
		if (headquarters > 0)
		{
			parts.Add(w.Counted(headquarters, "WIKI_N_HEADQUARTERS", "headquarters", "headquarters"));
		}
		if (divisions > 0)
		{
			parts.Add(w.Counted(divisions, "WIKI_N_DIVISIONS", "division", "divisions"));
		}
		if (fleets > 0)
		{
			parts.Add(w.Counted(fleets, "WIKI_N_FLEETS", "fleet", "fleets"));
		}
		if (wings > 0)
		{
			parts.Add(w.Counted(wings, "WIKI_N_AIR_WINGS", "air wing", "air wings"));
		}
		return w.And(parts);
	}

	/// <summary>How many units of a kind a unit is and has under it.</summary>
	private static int Count(CUnit unit, EUnitKind kind) => (unit.Kind == kind ? 1 : 0) + Below(unit).Count(u => u.Kind == kind);

	/// <summary>
	/// The army now as a tree (<see cref="CWikiTreeLayout"/>), after Niehorster's charts: the country at the top, every
	/// headquarters and unit under nothing below it in the browser's order, and each with what it commands; then the
	/// names too long for their boxes, numbered top down, whole.
	/// </summary>
	private static void AddTree(CWikiRecord r, string tag, List<CWikiBlock> into, List<CUnit> land)
	{
		CWikiWords w = r.Words;
		string country = r.Country(tag);
		var top = new CWikiTreeNode
		{
			Key = 0,
			Name = country,
			Headquarters = true,
			Link = new CWikiAddress(EWikiKind.Country, tag),
			Tip = country,
			Under = Kinds(w, 0, land.Sum(u => Count(u, EUnitKind.Division)),
				land.Sum(u => Count(u, EUnitKind.Navy)), land.Sum(u => Count(u, EUnitKind.Air))),
		};
		top.Children.AddRange(land.Select(u => TreeNode(r, u)));
		LeafWords(w, top, land);
		CountedWords(w, top.UnderWords, land.Sum(u => Count(u, EUnitKind.Division)), land.Sum(u => Count(u, EUnitKind.Navy)), land.Sum(u => Count(u, EUnitKind.Air)));
		// The names cut short, numbered as they come top down.
		var notes = new CWikiList { Cap = Cap };
		void Number(CWikiTreeNode node)
		{
			if (node.Key != 0)
			{
				CWikiTreeLayout.Lines(node.Name, out bool whole);
				if (!whole)
				{
					node.Note = notes.Items.Count + 1;
					notes.Items.Add(new List<CWikiRun> { new(node.Name, node.Link) });
					notes.Numbers.Add(true);
				}
			}
			node.Children.ForEach(Number);
		}
		Number(top);
		into.Add(new CWikiBlock
		{
			Chart = new CWikiChart { Style = Charts.EWikiChartStyle.Tree, Unit = w.Text("WIKI_OOB_ARMY", "Army"), Tree = top },
			Hint = w.Text("WIKI_NOTE_OOB_TREE", "After Niehorster's charts of the armies of the war: each box a unit, its size marked over it as the game's counters mark it - X a lone brigade or an air wing, XX a division or a fleet, XXX a corps, XXXX an army, XXXXX an army group, XXXXXX a theatre - its commander under it, and where a headquarters stands beside its flag. A plus opens what a headquarters commands and a minus shuts it; many units under one stand as one box until it is opened. A click on a box opens its page; a name too long for its box is numbered and given whole under the chart."),
		});
		if (notes.Items.Count > 0)
		{
			into.Add(new CWikiBlock { List = notes });
		}
	}

	/// <summary>A unit as a box of the tree, with every unit under it.</summary>
	private static CWikiTreeNode TreeNode(CWikiRecord r, CUnit unit)
	{
		CWikiWords w = r.Words;
		bool headquarters = IsHeadquarters(unit.Kind);
		string name = Name(r, unit);
		var tip = new List<string> { name };
		int divisions = 0, fleets = 0, wings = 0;
		if (headquarters)
		{
			foreach (CUnit beneath in Below(unit))
			{
				switch (beneath.Kind)
				{
					case EUnitKind.Division: divisions++; break;
					case EUnitKind.Navy: fleets++; break;
					case EUnitKind.Air: wings++; break;
				}
			}
			string under = Kinds(w, 0, divisions, fleets, wings);
			tip.Add(CWikiWords.Capital(CWikiUnitPage.KindName(w, unit.Kind)) + (under.Length > 0 ? w.Text("WIKI_OOB_TREE_COMMANDS", ", commanding $UNITS$", ("UNITS", under)) : ""));
		}
		else
		{
			var types = unit.SubUnits.GroupBy(s => s.Type.Key).Select(g => g.Count() == 1 ? w.Game(g.Key) : $"{w.Game(g.Key)} ×{g.Count()}").ToList();
			tip.Add(CWikiWords.Capital(CWikiUnitPage.KindName(w, unit.Kind)) + (types.Count > 0 ? ": " + string.Join(", ", types.Take(ShownTypes)) + (types.Count > ShownTypes ? ", …" : "") : ""));
			long full = CUnitTotals.FullStrength(unit).Raw;
			if (full > 0)
			{
				long strength = CUnitTotals.Strength(unit).Raw * 100 / full;
				long organisation = (CUnitTotals.AverageOrganisation(unit).Raw + CFixedPoint.Scale / 2) / CFixedPoint.Scale;
				tip.Add(w.Text("WIKI_OOB_TREE_FIGURES", "Strength $S$%, organisation $O$", ("S", strength.ToString()), ("O", organisation.ToString())));
			}
		}
		if (unit.Lender is { } lender)
		{
			tip.Add(w.Text("WIKI_OOB_TREE_LENT_BY", "Lent by $COUNTRY$", ("COUNTRY", r.Country(lender.Value))));
		}
		var node = new CWikiTreeNode
		{
			Key = unit.Id,
			Name = name,
			Size = OpenHOI3.Interface.Map.CCounterText.Size(unit) + 1,
			Headquarters = headquarters,
			Rank = headquarters && unit.Leader is { } chief ? Tooltips.CLeaderTooltip.RankName(w.Game, chief) : "",
			Commander = unit.Leader is { } leader ? r.Leader(leader.Id) : "",
			CommanderLink = unit.Leader is { } led ? new CWikiAddress(EWikiKind.Leader, led.Id.ToString()) : null,
			Place = headquarters && unit.Location > 0 ? r.Province(unit.Location) : "",
			PlaceLink = headquarters && unit.Location > 0 ? new CWikiAddress(EWikiKind.Province, unit.Location.ToString()) : null,
			Link = new CWikiAddress(EWikiKind.Unit, unit.Id.ToString()),
			Tip = string.Join("\n", tip),
			Under = headquarters ? Kinds(w, 0, divisions, fleets, wings) : "",
		};
		if (headquarters)
		{
			foreach (CUnit child in unit.Children)
			{
				node.Children.Add(TreeNode(r, child));
			}
			LeafWords(w, node, unit.Children);
			CountedWords(w, node.UnderWords, divisions, fleets, wings);
		}
		return node;
	}

	/// <summary>A headquarters' units that command nothing, a line a kind, for the box that stands for them while shut.</summary>
	private static void LeafWords(CWikiWords w, CWikiTreeNode node, IEnumerable<CUnit> children)
	{
		var leaves = children.Where(c => !IsHeadquarters(c.Kind)).ToList();
		CountedWords(w, node.LeafWords, leaves.Count(c => c.Kind == EUnitKind.Division), leaves.Count(c => c.Kind == EUnitKind.Navy), leaves.Count(c => c.Kind == EUnitKind.Air));
	}

	/// <summary>Divisions, fleets and air wings counted, a line a kind of any: "103 divisions", "one fleet".</summary>
	private static void CountedWords(CWikiWords w, List<string> into, int divisions, int fleets, int wings)
	{
		if (divisions > 0)
		{
			into.Add(w.Counted(divisions, "WIKI_N_DIVISIONS", "division", "divisions"));
		}
		if (fleets > 0)
		{
			into.Add(w.Counted(fleets, "WIKI_N_FLEETS", "fleet", "fleets"));
		}
		if (wings > 0)
		{
			into.Add(w.Counted(wings, "WIKI_N_AIR_WINGS", "air wing", "air wings"));
		}
	}

	/// <summary>
	/// Units in the browser's order: a headquarters a fold of its own, the units between headquarters one bulleted list.
	/// The topmost headquarters' folds open, deeper ones shut - or every one open for a small army.
	/// </summary>
	private static void AddUnits(CWikiRecord r, List<CWikiBlock> into, IEnumerable<CUnit> units, int depth, bool allOpen)
	{
		CWikiList? run = null;
		foreach (CUnit unit in units)
		{
			if (IsHeadquarters(unit.Kind))
			{
				run = null;
				into.Add(new CWikiBlock { Fold = HeadquartersFold(r, unit, depth, allOpen) });
				continue;
			}
			if (run is null)
			{
				run = new CWikiList { Cap = Cap };
				into.Add(new CWikiBlock { List = run });
			}
			run.Items.Add(Item(r, unit));
		}
	}

	/// <summary>A headquarters: its name and what is under it; inside, itself as a link - what it is, who leads it, where - then its units.</summary>
	private static CWikiFold HeadquartersFold(CWikiRecord r, CUnit unit, int depth, bool allOpen)
	{
		CWikiWords w = r.Words;
		int divisions = 0, fleets = 0, wings = 0;
		foreach (CUnit below in Below(unit))
		{
			switch (below.Kind)
			{
				case EUnitKind.Division: divisions++; break;
				case EUnitKind.Navy: fleets++; break;
				case EUnitKind.Air: wings++; break;
			}
		}
		var fold = new CWikiFold { Label = Name(r, unit), Count = Kinds(w, 0, divisions, fleets, wings), Open = allOpen || depth == 0 };
		var line = Join(UnitRun(r, unit), Plain(" (" + CWikiUnitPage.KindName(w, unit.Kind) + ")"));
		if (unit.Leader is { } leader)
		{
			line.AddRange(w.Runs("WIKI_OOB_LED_BY", ", led by $LEADER$", ("LEADER", Leader(r, leader.Id))));
		}
		if (unit.Location > 0)
		{
			line.AddRange(w.Runs("WIKI_OOB_AT", ", at $PLACE$", ("PLACE", Province(r, unit.Location))));
		}
		fold.Blocks.Add(new CWikiBlock { Paragraph = line });
		AddUnits(r, fold.Blocks, unit.Children, depth + 1, allOpen);
		return fold;
	}

	/// <summary>
	/// A division, fleet or wing as a bullet: its name, its brigades, ships or groups by type ("Infantry ×3, Artillery"),
	/// who leads it, who lent it, and muted its strength and organisation.
	/// </summary>
	private static List<CWikiRun> Item(CWikiRecord r, CUnit unit)
	{
		CWikiWords w = r.Words;
		var runs = UnitRun(r, unit);
		var types = unit.SubUnits.GroupBy(s => s.Type.Key).Select(g => g.Count() == 1 ? w.Game(g.Key) : $"{w.Game(g.Key)} ×{g.Count()}").ToList();
		if (types.Count > 0)
		{
			runs.Add(CWikiRun.Plain(" (" + string.Join(", ", types.Take(ShownTypes)) + (types.Count > ShownTypes ? ", …" : "") + ")"));
		}
		if (unit.Leader is { } leader)
		{
			runs.AddRange(w.Runs("WIKI_OOB_LED_BY", ", led by $LEADER$", ("LEADER", Leader(r, leader.Id))));
		}
		if (unit.Lender is { } lender)
		{
			runs.AddRange(w.Runs("WIKI_OOB_LENT_BY", ", lent by $COUNTRY$", ("COUNTRY", Country(r, lender.Value))));
		}
		long full = CUnitTotals.FullStrength(unit).Raw;
		if (full > 0)
		{
			long strength = CUnitTotals.Strength(unit).Raw * 100 / full;
			long organisation = (CUnitTotals.AverageOrganisation(unit).Raw + CFixedPoint.Scale / 2) / CFixedPoint.Scale;
			runs.Add(new CWikiRun(w.Text("WIKI_OOB_FIGURES", " — strength $S$%, organisation $O$", ("S", strength.ToString()), ("O", organisation.ToString())), Muted: true));
		}
		return runs;
	}

	/// <summary>
	/// The units a country has lent and another holds now, each at the top of what was lent - a corps lent with its
	/// divisions is the corps - with who holds it: the owner of the top of the tree it is in.
	/// </summary>
	private static List<(CUnit Unit, CCountryTag Holder)> Lent(CCountry country)
	{
		var lent = new List<(CUnit Unit, CCountryTag Holder)>();
		foreach (CUnit unit in country.LentUnits)
		{
			if (unit.Parent is { } parent && parent.Lender == country.Tag)
			{
				continue;
			}
			CUnit top = unit;
			while (top.Parent is { } above)
			{
				top = above;
			}
			if (top.Owner != country.Tag)
			{
				lent.Add((unit, top.Owner));
			}
		}
		return lent;
	}

	/// <summary>A unit's name without the colour escapes a mod writes in it ("§Y2. Infanterie-Division§W").</summary>
	private static string Name(CWikiRecord r, CUnit unit) => CWikiRecord.Clean(unit.Name.Length > 0 ? unit.Name : r.UnitName(unit.Id));

	private static string Name(CWikiRecord r, int unit) => CWikiRecord.Clean(r.UnitName(unit));

	private static List<CWikiRun> UnitRun(CWikiRecord r, CUnit unit) => new() { new CWikiRun(Name(r, unit), new CWikiAddress(EWikiKind.Unit, unit.Id.ToString())) };

	private static List<CWikiRun> UnitRun(CWikiRecord r, int unit) => new() { new CWikiRun(Name(r, unit), new CWikiAddress(EWikiKind.Unit, unit.ToString())) };

	/// <summary>Every unit under one, at every level.</summary>
	private static IEnumerable<CUnit> Below(CUnit unit)
	{
		foreach (CUnit child in unit.Children)
		{
			yield return child;
			foreach (CUnit deeper in Below(child))
			{
				yield return deeper;
			}
		}
	}

	/// <summary>
	/// Whether a unit went in war - destroyed, sunk, cut off, lost with its country - and not merged, disbanded, upgraded
	/// into another or by a script.
	/// </summary>
	private static bool IsLoss(EUnitRemoval reason) => reason is not (EUnitRemoval.Merged or EUnitRemoval.Disbanded or EUnitRemoval.Script or EUnitRemoval.Unknown or EUnitRemoval.Upgraded);

	/// <summary>
	/// Every unit of a country's that is gone: removed while it was the country's, or handed to another for good (a unit
	/// lent is not gone) - but not one in service at the start and gone in the record's first week, as the AI's first
	/// days shape its forces, nor one that never held anything (<see cref="CWikiRecord.HeldAny"/>).
	/// </summary>
	private static List<Gone> GoneFrom(CWikiRecord r, string tag, CCountry country)
	{
		var list = new List<Gone>();
		int code = r.Record.Texts.Find(tag);
		if (code == 0)
		{
			return list;
		}
		CPlaythroughTable created = r.T("unit_created"), removed = r.T("unit_removed"), owners = r.T("unit_owner"), parents = r.T("unit_parent");
		int createdUnit = CWikiRecord.C(created, "unit"), parentsUnit = CWikiRecord.C(parents, "unit"), parentsTo = CWikiRecord.C(parents, "to");
		var seen = new HashSet<int>();
		(long Made, int Headquarters) Served(int unit)
		{
			int c = created.Where(createdUnit, unit).FirstOrDefault(-1);
			// The headquarters it served under last: its last told, else the one it was made under.
			int hq = parents.Where(parentsUnit, unit).Select(row => parents[row, parentsTo]).Where(p => p != 0).LastOrDefault();
			if (hq == 0 && c >= 0)
			{
				hq = created[c, CWikiRecord.C(created, "parent")];
			}
			return (c >= 0 ? created.Hours[c] : r.Began, hq);
		}
		foreach (int row in removed.Where(CWikiRecord.C(removed, "owner"), code))
		{
			int unit = removed[row, CWikiRecord.C(removed, "unit")];
			(long made, int hq) = Served(unit);
			// A unit that never held a brigade, ship or group - the AI's, made and removed within the hour - is no unit gone.
			if (!r.HeldAny(unit) || !seen.Add(unit) || CWikiUnitPage.Passing(r, made, removed.Hours[row]))
			{
				continue;
			}
			list.Add(new Gone(unit, removed.Hours[row], (EUnitRemoval)removed[row, CWikiRecord.C(removed, "reason")], removed[row, CWikiRecord.C(removed, "province")], "", hq, r.UnitKind(unit)));
		}
		// Handed over for good: its last change of hands was from this country, and it is not one this country lent.
		var mine = new HashSet<int>(country.AllUnits().Select(u => u.Id).Concat(country.LentUnits.Select(u => u.Id)));
		foreach (int row in owners.Where(CWikiRecord.C(owners, "from"), code))
		{
			int unit = owners[row, CWikiRecord.C(owners, "unit")];
			if (mine.Contains(unit) || seen.Contains(unit) || !r.HeldAny(unit) || owners.Where(CWikiRecord.C(owners, "unit"), unit).Last() != row)
			{
				continue;
			}
			(long made, int hq) = Served(unit);
			if (CWikiUnitPage.Passing(r, made, owners.Hours[row]))
			{
				continue;
			}
			seen.Add(unit);
			list.Add(new Gone(unit, owners.Hours[row], EUnitRemoval.Unknown, 0, r.Text(owners[row, CWikiRecord.C(owners, "to")]), hq, r.UnitKind(unit)));
		}
		return list;
	}

	/// <summary>
	/// The units gone, a fold for each headquarters they served under last - those still in service in the tree's order,
	/// then those gone, the highest first - each a timeline of when and how; those under none a fold a kind, a year a
	/// fold inside where there are many.
	/// </summary>
	private static CWikiSection History(CWikiRecord r, List<Gone> gone, Dictionary<int, int> order)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SECTION_HISTORICAL_UNITS", "Historical units"));
		section.Text(Plain(w.Text("WIKI_OOB_HISTORY_INTRO", "The units it has had that are gone, by the headquarters each served under last.")));
		bool open = gone.Count <= HistoryOpenUpTo;
		var goneAt = gone.ToDictionary(g => g.Unit);
		var groups = gone.Where(g => g.Headquarters != 0).GroupBy(g => g.Headquarters)
			.OrderBy(g => order.TryGetValue(g.Key, out int at) ? 0 : 1).ThenBy(g => order.GetValueOrDefault(g.Key))
			.ThenBy(g => r.UnitKind(g.Key)).ThenBy(g => goneAt.TryGetValue(g.Key, out var was) ? was.Hour : long.MaxValue).ThenBy(g => g.Key);
		foreach (var group in groups)
		{
			var fold = new CWikiFold { Label = Name(r, group.Key), Count = w.Counted(group.Count(), "WIKI_N_UNITS", "unit", "units"), Open = open };
			// The headquarters itself: still in service, or how it went.
			var line = Join(UnitRun(r, group.Key), Plain(" (" + CWikiUnitPage.KindName(w, r.UnitKind(group.Key)) + ")"));
			if (goneAt.TryGetValue(group.Key, out var itself))
			{
				line.AddRange(w.Runs("WIKI_OOB_HQ_GONE", " — itself $FATE$ on $DATE$", ("FATE", Fate(r, itself)), ("DATE", Plain(w.Date(itself.Hour)))));
			}
			else if (order.ContainsKey(group.Key))
			{
				line.AddRange(Plain(w.Text("WIKI_OOB_HQ_SERVES", " — still in service")));
			}
			fold.Blocks.Add(new CWikiBlock { Paragraph = line });
			fold.Blocks.Add(new CWikiBlock { Timeline = Timeline(r, group, kinds: true) });
			section.Blocks.Add(new CWikiBlock { Fold = fold });
		}
		foreach ((Func<EUnitKind, bool> of, string label) in new (Func<EUnitKind, bool>, string)[]
		{
			(IsHeadquarters, w.Text("WIKI_OOB_FREE_HEADQUARTERS", "Headquarters under no other")),
			(k => k == EUnitKind.Division, w.Text("WIKI_OOB_FREE_DIVISIONS", "Divisions under no headquarters")),
			(k => k == EUnitKind.Navy, w.Text("WIKI_OOB_FREE_FLEETS", "Fleets")),
			(k => k == EUnitKind.Air, w.Text("WIKI_OOB_FREE_WINGS", "Air wings")),
		})
		{
			var units = gone.Where(g => g.Headquarters == 0 && of(g.Kind)).ToList();
			if (units.Count == 0)
			{
				continue;
			}
			var fold = new CWikiFold { Label = label, Count = w.Counted(units.Count, "WIKI_N_UNITS", "unit", "units"), Open = open };
			if (units.Count <= Cap)
			{
				fold.Blocks.Add(new CWikiBlock { Timeline = Timeline(r, units, kinds: false) });
			}
			else
			{
				// Many: a year a fold, every one shut.
				foreach (var year in units.GroupBy(g => CWikiRecord.DateOf(g.Hour).Year).OrderBy(y => y.Key))
				{
					var inYear = new CWikiFold { Label = year.Key.ToString(), Count = w.Counted(year.Count(), "WIKI_N_UNITS", "unit", "units") };
					inYear.Blocks.Add(new CWikiBlock { Timeline = Timeline(r, year, kinds: false) });
					fold.Blocks.Add(new CWikiBlock { Fold = inYear });
				}
			}
			section.Blocks.Add(new CWikiBlock { Fold = fold });
		}
		return section;
	}

	/// <summary>Units gone, by when: each its name, what it was (but a division) where the group mixes kinds, and how it went.</summary>
	private static CWikiTimeline Timeline(CWikiRecord r, IEnumerable<Gone> units, bool kinds)
	{
		CWikiWords w = r.Words;
		var timeline = new CWikiTimeline { Cap = Cap };
		foreach (Gone g in units.OrderBy(g => g.Hour).ThenBy(g => g.Unit))
		{
			var runs = UnitRun(r, g.Unit);
			if (kinds && g.Kind != EUnitKind.Division)
			{
				runs.Add(CWikiRun.Plain(" (" + CWikiUnitPage.KindName(w, g.Kind) + ")"));
			}
			runs.Add(CWikiRun.Plain(" — "));
			runs.AddRange(Fate(r, g));
			timeline.Entries.Add(new CWikiEntry(w.ShortDate(g.Hour), runs));
		}
		return timeline;
	}

	/// <summary>
	/// How a unit went, in words starting small: "merged into the 2. Panzer-Division", "passed to Italy", "destroyed with no
	/// way to retreat in the Battle of Mlawa", "shattered in the Bûr Sa'îd pocket", "sunk at the Western Approaches".
	/// </summary>
	private static List<CWikiRun> Fate(CWikiRecord r, Gone g)
	{
		CWikiWords w = r.Words;
		if (g.HandedTo.Length > 0)
		{
			return w.Runs("WIKI_OOB_HANDED", "passed to $COUNTRY$", ("COUNTRY", Prose(r, g.HandedTo)));
		}
		if (g.Reason == EUnitRemoval.Merged && MergedInto(r, g) is int into and > 0)
		{
			return w.Runs("WIKI_OOB_MERGED_INTO", "merged into $UNIT$", ("UNIT", UnitRun(r, into)));
		}
		string what = GoneWord(w, g.Reason);
		if (g.Reason is EUnitRemoval.Merged or EUnitRemoval.Disbanded or EUnitRemoval.Script or EUnitRemoval.Unknown
			or EUnitRemoval.Annexed or EUnitRemoval.Exiled or EUnitRemoval.RebelsGone)
		{
			return Plain(what);
		}
		// Where: the pocket it was lost in, else the battle it had just fought, else the place.
		CPlaythroughTable pockets = r.T("pocket_unit"), started = r.T("pocket_started");
		int pocket = pockets.Where(CWikiRecord.C(pockets, "unit"), g.Unit).Select(row => pockets[row, CWikiRecord.C(pockets, "pocket")]).FirstOrDefault();
		int pocketRow = pocket == 0 ? -1 : started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
		if (pocketRow >= 0)
		{
			return w.Runs("WIKI_OOB_LOST_IN", "$WHAT$ in the $WHERE$", ("WHAT", Plain(what)),
				("WHERE", new List<CWikiRun> { new(CWikiPocketPage.Name(r, pocketRow), new CWikiAddress(EWikiKind.Pocket, pocket.ToString())) }));
		}
		if (LastBattle(r, g) is int engagement and > 0)
		{
			return w.Runs("WIKI_OOB_LOST_IN", "$WHAT$ in the $WHERE$", ("WHAT", Plain(what)), ("WHERE", Battle(r, engagement)));
		}
		return g.Province > 0
			? w.Runs("WIKI_OOB_LOST_AT", "$WHAT$ at $WHERE$", ("WHAT", Plain(what)), ("WHERE", Province(r, g.Province)))
			: Plain(what);
	}

	/// <summary>The unit a merged unit's brigades went to in the hour it went, or 0.</summary>
	private static int MergedInto(CWikiRecord r, Gone g)
	{
		CPlaythroughTable moved = r.T("brigade_moved");
		return moved.Where(CWikiRecord.C(moved, "from"), g.Unit, g.Hour, g.Hour + 2).Select(row => moved[row, CWikiRecord.C(moved, "to")]).FirstOrDefault(to => to != 0);
	}

	/// <summary>
	/// The battle a unit fought last before it went, where it ended within a day before: of the unit's own kind - a land
	/// battle for an army's, a naval one for a fleet, an air battle for a wing - else of any; else 0. A division bombed
	/// and then cut off went in its land battle, not the air attack.
	/// </summary>
	private static int LastBattle(CWikiRecord r, Gone g)
	{
		CPlaythroughTable units = r.T("battle_unit");
		ECombatKind own = g.Kind switch { EUnitKind.Navy => ECombatKind.Naval, EUnitKind.Air => ECombatKind.Air, _ => ECombatKind.Land };
		int fitting = 0, any = 0;
		foreach (int row in units.Where(CWikiRecord.C(units, "unit"), g.Unit, 0, g.Hour + 1))
		{
			int engagement = units[row, CWikiRecord.C(units, "battle")];
			if (!r.IsEngagement(engagement) || r.Eng(engagement) is not { } e || e.Start > g.Hour || e.End < g.Hour - CGameState.HoursPerDay)
			{
				continue;
			}
			fitting = e.Kind == own ? engagement : fitting;
			any = engagement;
		}
		return fitting != 0 ? fitting : any;
	}

	/// <summary>Why a unit went, in words starting small, as the middle of a sentence words it.</summary>
	private static string GoneWord(CWikiWords w, EUnitRemoval reason) => reason switch
	{
		EUnitRemoval.Merged => w.Text("WIKI_OOB_GONE_MERGED", "merged into another unit"),
		EUnitRemoval.Disbanded => w.Text("WIKI_OOB_GONE_DISBANDED", "disbanded"),
		EUnitRemoval.NoRetreat => w.Text("WIKI_OOB_GONE_NO_RETREAT", "destroyed with no way to retreat"),
		EUnitRemoval.Shattered => w.Text("WIKI_OOB_GONE_SHATTERED", "shattered"),
		EUnitRemoval.Sunk => w.Text("WIKI_OOB_GONE_SUNK", "sunk"),
		EUnitRemoval.PassengerLost => w.Text("WIKI_OOB_GONE_PASSENGER", "lost with the ships or aircraft carrying it"),
		EUnitRemoval.CutOff => w.Text("WIKI_OOB_GONE_CUT_OFF", "cut off and lost"),
		EUnitRemoval.Landless => w.Text("WIKI_OOB_GONE_LANDLESS", "lost on no ground of its country's"),
		EUnitRemoval.BaseLost => w.Text("WIKI_OOB_GONE_BASE_LOST", "lost with its base"),
		EUnitRemoval.AirLostAwayFromBase => w.Text("WIKI_OOB_GONE_AWAY", "lost away from any base"),
		EUnitRemoval.Annexed => w.Text("WIKI_OOB_GONE_ANNEXED", "lost when its country was annexed"),
		EUnitRemoval.Exiled => w.Text("WIKI_OOB_GONE_EXILED", "lost when its government went into exile"),
		EUnitRemoval.RebelsGone => w.Text("WIKI_OOB_GONE_REBELS", "gone as its rising ended"),
		EUnitRemoval.Script => w.Text("WIKI_OOB_GONE_SCRIPT", "removed by an event"),
		EUnitRemoval.Stranded => w.Text("WIKI_OOB_GONE_STRANDED", "lost stranded at sea"),
		_ => w.Text("WIKI_OOB_GONE_OTHER", "taken out of service"),
	};

	/// <summary>
	/// The country page's link here: its divisions now, else its units, else its former units where the record holds
	/// any gone; null where it has had none.
	/// </summary>
	public static CWikiInfoRow? InfoboxRow(CWikiRecord r, CCountry country)
	{
		CWikiWords w = r.Words;
		int divisions = 0, units = 0;
		foreach (CUnit unit in country.AllUnits())
		{
			units++;
			divisions += unit.Kind == EUnitKind.Division ? 1 : 0;
		}
		string tag = country.Tag.Value;
		int code = r.Record.Texts.Find(tag);
		CPlaythroughTable removed = r.T("unit_removed");
		string? text = divisions > 0 ? w.Counted(divisions, "WIKI_N_DIVISIONS", "division", "divisions")
			: units > 0 ? w.Counted(units, "WIKI_N_UNITS", "unit", "units")
			: code != 0 && removed.Where(CWikiRecord.C(removed, "owner"), code).Any(row => r.HeldAny(removed[row, CWikiRecord.C(removed, "unit")])) ? w.Text("WIKI_OOB_FORMER_UNITS", "Former units")
			: null;
		return text is null ? null : new CWikiInfoRow
		{
			Label = w.Text("WIKI_INFO_OOB", "Order of battle"),
			Value = new() { new CWikiRun(text, Address(tag)) },
		};
	}

	/// <summary>Why a unit went, as the order of battle words it: for another page's table (a day's units lost).</summary>
	public static string GoneWords(CWikiWords w, EUnitRemoval reason) => GoneWord(w, reason);

	/// <summary>
	/// Where its divisions went (<c>wiki.md</c>, section 5b), a Sankey diagram in its statistics: on the left its divisions
	/// by when they were raised - in service as the record began, or the year raised - and on the right their fate: in
	/// service today (lent ones too), destroyed, lost at sea, lost with their country, merged or disbanded, or handed to
	/// another country; a band each pair, as wide as its divisions. Its counts are those of the history above: a division
	/// gone in the record's first week, or one that never held a brigade, is in neither. Only where some division is gone.
	/// </summary>
	private static void AddDivisionFlow(CWikiRecord r, CWikiPage page, CCountry country, List<Gone> gone)
	{
		CWikiWords w = r.Words;
		var divisions = gone.Where(g => g.Kind == EUnitKind.Division).ToList();
		if (divisions.Count == 0)
		{
			return;
		}
		CPlaythroughTable created = r.T("unit_created");
		string Raised(int unit)
		{
			int row = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
			return row < 0 || r.AtStart(created.Hours[row]) ? w.Text("WIKI_FLOW_AT_START", "In service at the start")
				: w.Text("WIKI_FLOW_RAISED", "Raised in $YEAR$", ("YEAR", CWikiRecord.DateOf(created.Hours[row]).Year.ToString(System.Globalization.CultureInfo.InvariantCulture)));
		}
		// The fates, each with its colour: in service blue, destroyed red, the rest quieter.
		var fates = new (string Label, int Colour)[]
		{
			(w.Text("WIKI_FLOW_IN_SERVICE", "In service"), 1), (w.Text("WIKI_FLOW_DESTROYED", "Destroyed"), 0), (w.Text("WIKI_FLOW_SEA", "Lost at sea"), 3),
			(w.Text("WIKI_FLOW_WITH_COUNTRY", "Lost with its country"), 0), (w.Text("WIKI_FLOW_MERGED", "Merged or disbanded"), 2), (w.Text("WIKI_FLOW_HANDED", "Handed over"), 3),
		};
		int Fate(Gone g) => g.HandedTo.Length > 0 ? 5 : g.Reason switch
		{
			EUnitRemoval.Sunk or EUnitRemoval.PassengerLost => 2,
			EUnitRemoval.Annexed or EUnitRemoval.Exiled => 3,
			EUnitRemoval.Merged or EUnitRemoval.Disbanded or EUnitRemoval.Script or EUnitRemoval.RebelsGone or EUnitRemoval.Unknown => 4,
			_ => 1,
		};
		var pairs = new Dictionary<(string Raised, int Fate), int>();
		foreach (Gone g in divisions)
		{
			var key = (Raised(g.Unit), Fate(g));
			pairs[key] = pairs.GetValueOrDefault(key) + 1;
		}
		foreach (CUnit unit in country.AllUnits().Concat(country.LentUnits).Where(u => u.Kind == EUnitKind.Division).DistinctBy(u => u.Id))
		{
			var key = (Raised(unit.Id), 0);
			pairs[key] = pairs.GetValueOrDefault(key) + 1;
		}
		string start = w.Text("WIKI_FLOW_AT_START", "In service at the start");
		var raised = pairs.Keys.Select(k => k.Raised).Distinct().OrderBy(k => k == start ? "" : k, StringComparer.Ordinal).ToList();
		var chart = new CWikiChart { Style = Charts.EWikiChartStyle.Flow, Unit = w.Text("WIKI_CHART_DIVISIONS", "Divisions") };
		foreach (string label in raised)
		{
			chart.Nodes.Add(new Charts.CWikiChartNode(label, 0, 1));
		}
		var fateNode = new Dictionary<int, int>();
		for (int f = 0; f < fates.Length; f++)
		{
			if (pairs.Keys.Any(k => k.Fate == f))
			{
				fateNode[f] = chart.Nodes.Count;
				chart.Nodes.Add(new Charts.CWikiChartNode(fates[f].Label, 1, fates[f].Colour));
			}
		}
		foreach (((string from, int fate), int count) in pairs.OrderBy(p => raised.IndexOf(p.Key.Raised)).ThenBy(p => p.Key.Fate))
		{
			chart.Flows.Add(new Charts.CWikiChartFlow(raised.IndexOf(from), fateNode[fate], count,
				w.Text("WIKI_FLOW_TIP", "$FROM$, $TO$: $N$", ("FROM", from), ("TO", fates[fate].Label.ToLowerInvariant()), ("N", w.Counted(count, "WIKI_N_DIVISIONS", "division", "divisions")))));
		}
		var section = new CWikiSection(w.Text("WIKI_STAT_DIVISION_FLOW", "Where its divisions went"));
		section.Blocks.Add(new CWikiBlock { Chart = chart, Hint = w.Text("WIKI_NOTE_DIVISION_FLOW",
			"Every division of the record, by when it was raised and what became of it; a band as wide as its divisions. Destroyed: lost in the field however it fell; lost at sea: sunk with its transports; lost with its country: as it was annexed or went into exile; merged or disbanded, by its country or an event. Those gone in the record's first week, or that never held a brigade, are not counted, as in the page's history.") });
		page.Statistics.Add(section);
	}
}
