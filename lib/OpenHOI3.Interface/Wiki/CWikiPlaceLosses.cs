using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a province's page adds from the memorial and the air war (<c>docs/mechanics/wiki.md</c>, section 4, *The
/// memorial*): a sea zone's losses - its warships sunk, its convoy raids and battles, its place among the sea zones - and
/// a land province's airfield, the air wings based there.
/// </summary>
public static class CWikiPlaceLosses
{
	/// <summary>A sea zone's "Losses at sea": what went down there, in words and a table of its warships.</summary>
	public static void AddSeaLosses(CWikiRecord r, CWikiPage page, int province, CWikiAccess access)
	{
		if (province <= 0 || province >= r.State.Provinces.Count || !r.State.Province(province).IsSea)
		{
			return;
		}
		CWikiWords w = r.Words;
		var zones = CWikiSeaAirLists.SeaZoneRows(r, access);
		int rank = zones.FindIndex(z => z.Zone == province);
		if (rank < 0)
		{
			return;
		}
		var zone = zones[rank];
		var said = new List<CWikiRun>();
		string name = r.Province(province);
		var parts = new List<string>();
		if (zone.Warships > 0)
		{
			parts.Add(w.Counted(zone.Warships, "WIKI_N_WARSHIPS", "warship", "warships"));
		}
		if (zone.Convoy > 0)
		{
			parts.Add(w.Text("WIKI_SEA_LOSSES_CONVOY", "$N$ in $R$", ("N", w.Counted(zone.Convoy, "WIKI_N_CONVOY_SHIPS", "convoy ship", "convoy ships")),
				("R", w.Counted(zone.Raids, "WIKI_N_RAIDS", "raid", "raids"))));
		}
		said.AddRange(Plain(zone.Warships + zone.Convoy == 1
			? w.Text("WIKI_SEA_LOSSES_LEAD_ONE", "One ship has gone down in this sea zone: $PARTS$. ", ("PARTS", w.And(parts)))
			: w.Text("WIKI_SEA_LOSSES_LEAD", "$N$ have gone down in this sea zone: $PARTS$. ", ("N", CWikiWords.Capital(w.Counted(zone.Warships + zone.Convoy, "WIKI_N_SHIPS", "ship", "ships"))),
				("PARTS", w.And(parts)))));
		said.AddRange(w.Runs("WIKI_SEA_LOSSES_RANK", "It ranks $RANK$ among the sea zones by ships sunk.", ("RANK", new List<CWikiRun>
			{ new(w.Ordinal(rank + 1).ToLowerInvariant(), new CWikiAddress(EWikiKind.List, "sea-zones-by-ships-sunk")) })));
		var section = new CWikiSection(w.Text("WIKI_SECTION_LOSSES_AT_SEA", "Losses at sea"));
		section.Text(said);
		// The ships the reader knows of, as the zones' ranks count them (wiki.md, section 10).
		var sunk = r.Fallen.All.Where(l => l.IsSunk && l.Province == province && (access.FullAccess || access.IsShipKnown(l.Id))).ToList();
		if (sunk.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_DATE", "Date"), false), (w.Text("WIKI_COL_SHIP", "Ship"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false),
				(w.Text("WIKI_COL_TYPE", "Type"), false), (w.Text("WIKI_COL_CAUSE", "Cause"), false) });
			foreach (CWikiLoss loss in sunk)
			{
				var cause = r.Fallen.Cause(loss);
				table.Rows.Add((new List<List<CWikiRun>> { Plain(w.ShortDate(loss.Hour)), Ship(r, loss.Id),
					new() { new(r.Country(loss.Owner), new CWikiAddress(EWikiKind.Country, loss.Owner), Flag: loss.Owner, FlagOnly: true) }, Plain(r.Fallen.What(loss)), cause }, false));
				table.Keys.Add(new IComparable[] { loss.Hour, r.ShipName(loss.Id), r.Country(loss.Owner), r.Fallen.What(loss), string.Concat(cause.Select(c => c.Text)) });
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
		}
		page.Sections.Add(section);
	}

	/// <summary>
	/// A land province's "Airfield": every air wing that stood there a day or more at a time, as a wing's page counts its
	/// bases - its flights on missions left out - with when it first came, last left and its days there; null where none
	/// did, or for a sea zone. A subsection of the province's history.
	/// </summary>
	public static CWikiSection? Airfield(CWikiRecord r, int province)
	{
		if (province <= 0 || province >= r.State.Provinces.Count || r.State.Province(province).IsSea)
		{
			return null;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable created = r.T("unit_created"), removed = r.T("unit_removed");
		var based = new List<(int Wing, long From, long To, long Days, bool Now)>();
		int unitColumn = CWikiRecord.C(created, "unit"), kindColumn = CWikiRecord.C(created, "kind"), provinceColumn = CWikiRecord.C(created, "province");
		// The units ever made or moved here: no road but theirs can come here, so no other is read.
		CPlaythroughTable moved = r.T("unit_moved");
		int movedUnit = CWikiRecord.C(moved, "unit");
		var cameHere = new HashSet<int>();
		foreach (int row in r.MovedTo(province))
		{
			cameHere.Add(moved[row, movedUnit]);
		}
		for (int row = 0; row < created.Count; row++)
		{
			if (created[row, provinceColumn] == province)
			{
				cameHere.Add(created[row, unitColumn]);
			}
		}
		for (int row = 0; row < created.Count; row++)
		{
			int wing = created[row, unitColumn];
			if ((EUnitKind)created[row, kindColumn] != EUnitKind.Air || !cameHere.Contains(wing) || !r.HeldAny(wing))
			{
				continue;
			}
			var road = r.Road(wing);
			if (!road.Any(step => step.Province == province))
			{
				continue;
			}
			int gone = removed.Where(CWikiRecord.C(removed, "unit"), wing).FirstOrDefault(-1);
			long end = gone >= 0 ? removed.Hours[gone] : r.Now;
			long first = -1, last = -1, hours = 0;
			bool now = false;
			for (int i = 0; i < road.Count; i++)
			{
				long to = i + 1 < road.Count ? road[i + 1].Hour : end;
				if (road[i].Province != province || to - road[i].Hour < OpenHOI3.Sim.CGameState.HoursPerDay)
				{
					continue;
				}
				first = first < 0 ? road[i].Hour : first;
				last = to;
				hours += to - road[i].Hour;
				now = gone < 0 && i == road.Count - 1;
			}
			if (first >= 0)
			{
				based.Add((wing, first, last, hours / OpenHOI3.Sim.CGameState.HoursPerDay, now));
			}
		}
		if (based.Count == 0)
		{
			return null;
		}
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_WING", "Air wing"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_FIRST", "First"), false),
			(w.Text("WIKI_COL_LAST", "Last"), false), (w.Text("WIKI_COL_DAYS", "Days"), true) });
		foreach (var b in based.OrderByDescending(b => b.Days).ThenBy(b => b.From))
		{
			string owner = r.Fallen.OfUnit(b.Wing)?.Owner ?? CWikiSeaAirLists.LastOwner(r, b.Wing);
			table.Rows.Add((new List<List<CWikiRun>> { Unit(r, b.Wing),
				owner.Length > 0 ? new() { new(r.Country(owner), new CWikiAddress(EWikiKind.Country, owner), Flag: owner, FlagOnly: true) } : Plain("–"),
				Plain(CWikiUnitPage.Begun(r, b.From)), Plain(b.Now ? w.Text("WIKI_PRESENT", "present") : w.ShortDate(b.To)), Plain(CWikiWords.Figure(b.Days)) }, false));
			table.Keys.Add(new IComparable[] { r.UnitName(b.Wing), r.Country(owner), b.From, b.Now ? long.MaxValue : b.To, b.Days });
		}
		int here = based.Count(b => b.Now);
		var section = new CWikiSection(w.Text("WIKI_SECTION_AIRFIELD", "Airfield"));
		// One wing "has been" and "still is"; a phrase for each count of one, as the verbs agree.
		string n = CWikiWords.Capital(w.Counted(based.Count, "WIKI_N_AIR_WINGS", "air wing", "air wings")), since = w.Date(r.Began);
		section.Text(Plain(based.Count == 1
			? here > 0
				? w.Text("WIKI_AIRFIELD_LEAD_ONE_NOW_SINCE", "$N$ has been based here since $START$, and it still is.", ("N", n), ("START", since))
				: w.Text("WIKI_AIRFIELD_LEAD_ONE_SINCE", "$N$ has been based here since $START$.", ("N", n), ("START", since))
			: here == 1 ? w.Text("WIKI_AIRFIELD_LEAD_NOW_ONE_SINCE", "$N$ have been based here since $START$; one still is.", ("N", n), ("START", since))
			: here > 0 ? w.Text("WIKI_AIRFIELD_LEAD_NOW_SINCE", "$N$ have been based here since $START$; $M$ still are.", ("N", n), ("M", w.Count(here)), ("START", since))
			: w.Text("WIKI_AIRFIELD_LEAD_SINCE", "$N$ have been based here since $START$.", ("N", n), ("START", since))));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_AIRFIELD",
			"Each air wing that stood here a day or more at a time, as a wing's page counts its bases - its flights through on missions left out - with when it first came, last left and its days here in all.") });
		return section;
	}
}
