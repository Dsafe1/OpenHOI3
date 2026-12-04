using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The navies' superlatives (<c>docs/mechanics/wiki.md</c>, section 4, *The memorial*), told as trivia at the foot of the
/// lists of shipwrecks: the ship hit in most battles and never sunk, the one sunk soonest after it entered service, and the
/// largest fleet that never fought - each only where one ship or fleet holds it alone, each with its rule.
/// </summary>
public static class CWikiNavalTrivia
{
	public static void Add(CWikiRecord r, CWikiPage page)
	{
		var items = new List<List<CWikiRun>>();
		if (MostHitNeverSunk(r) is { } hit)
		{
			items.Add(hit);
		}
		if (ShortestService(r) is { } shortest)
		{
			items.Add(shortest);
		}
		if (NeverFought(r) is { } never)
		{
			items.Add(never);
		}
		Trivia(r.Words, page, items, r.Words.Text("WIKI_NOTE_NAVAL_TRIVIA",
			"Hit: in a battle where an enemy's fire took strength off it; a record begun before the Wiki kept the ships hit counts none. Service: from the day the record told it made; ships of the start left out. A fleet that never fought: in no battle and no convoy raid, ranked by the ships that ever served in it. Each told only where one ship or fleet holds it alone."));
	}

	/// <summary>
	/// A page's trivia: a section titled "Trivia" at its end, a bullet each, and its rules in a note - written through this
	/// one helper so that it may be moved onto a shared trivia chapter. Nothing where there is nothing to tell.
	/// </summary>
	private static void Trivia(CWikiWords w, CWikiPage page, List<List<CWikiRun>> items, string note)
	{
		if (items.Count == 0)
		{
			return;
		}
		var list = new CWikiList();
		list.Items.AddRange(items);
		var section = new CWikiSection(w.Text("WIKI_SECTION_TRIVIA", "Trivia"));
		section.Blocks.Add(new CWikiBlock { List = list, Note = note });
		page.Sections.Add(section);
	}

	/// <summary>The ship hit in most battles that was never sunk: "… was hit in 14 battles and never sunk, more than any other ship."</summary>
	private static List<CWikiRun>? MostHitNeverSunk(CWikiRecord r)
	{
		CPlaythroughTable hit = r.T("ship_hit"), sunk = r.T("ship_sunk");
		// "Stayed afloat": on no row of ship_sunk - not sunk, nor taken away by an event or with its fleet, which the
		// memorial does not count lost - as the story of ships hit and never sunk ranks them (CWikiAfloatPattern).
		var gone = new HashSet<int>();
		for (int row = 0; row < sunk.Count; row++)
		{
			gone.Add(sunk[row, CWikiRecord.C(sunk, "brigade")]);
		}
		var battles = new Dictionary<int, HashSet<int>>();
		for (int row = 0; row < hit.Count; row++)
		{
			int ship = hit[row, CWikiRecord.C(hit, "ship")];
			int n = hit[row, CWikiRecord.C(hit, "battle")];
			if (!gone.Contains(ship) && !r.IsConvoyShip(ship) && r.IsEngagement(n))
			{
				if (!battles.TryGetValue(ship, out var set))
				{
					battles[ship] = set = new HashSet<int>();
				}
				set.Add(r.BattleOf(n));
			}
		}
		var top = battles.OrderByDescending(p => p.Value.Count).Take(2).ToList();
		if (top.Count == 0 || top[0].Value.Count < 2 || (top.Count > 1 && top[1].Value.Count == top[0].Value.Count))
		{
			return null;
		}
		CWikiWords w = r.Words;
		return w.Runs("WIKI_TRIVIA_MOST_HIT", "$SHIP$ was hit in $N$ and never sunk, more than any other ship that has stayed afloat.",
			("SHIP", Ship(r, top[0].Key)), ("N", Plain(w.Counted(top[0].Value.Count, "WIKI_N_BATTLES", "battle", "battles"))));
	}

	/// <summary>The ship sunk soonest after it entered service: "… was sunk three days after it entered service, the shortest service of any ship sunk."</summary>
	private static List<CWikiRun>? ShortestService(CWikiRecord r)
	{
		CPlaythroughTable created = r.T("brigade_created");
		var services = new List<(int Ship, long Days)>();
		foreach (CWikiLoss loss in r.Fallen.All.Where(l => l.Kind == EWikiLossKind.Ship))
		{
			int made = created.Where(CWikiRecord.C(created, "brigade"), loss.Id).FirstOrDefault(-1);
			if (made >= 0 && !r.AtStart(created.Hours[made]))
			{
				services.Add((loss.Id, loss.Hour / OpenHOI3.Sim.CGameState.HoursPerDay - created.Hours[made] / OpenHOI3.Sim.CGameState.HoursPerDay));
			}
		}
		var top = services.OrderBy(s => s.Days).Take(2).ToList();
		if (top.Count == 0 || (top.Count > 1 && top[1].Days == top[0].Days))
		{
			return null;
		}
		CWikiWords w = r.Words;
		return top[0].Days == 0
			? w.Runs("WIKI_TRIVIA_SUNK_FIRST_DAY", "$SHIP$ was sunk on the day it entered service, the shortest service of any ship sunk.", ("SHIP", Ship(r, top[0].Ship)))
			: w.Runs("WIKI_TRIVIA_SHORTEST", "$SHIP$ was sunk $N$ after it entered service, the shortest service of any ship sunk.", ("SHIP", Ship(r, top[0].Ship)),
				("N", Plain(w.Counted(top[0].Days, "WIKI_N_DAYS", "day", "days"))));
	}

	/// <summary>The largest fleet - by the ships that ever served in it - that fought no battle and struck no convoy.</summary>
	private static List<CWikiRun>? NeverFought(CWikiRecord r)
	{
		CPlaythroughTable created = r.T("unit_created"), units = r.T("battle_unit"), raids = r.T("convoy_raid"), removed = r.T("unit_removed");
		var fleets = new List<(int Fleet, int Ships)>();
		for (int row = 0; row < created.Count; row++)
		{
			int fleet = created[row, CWikiRecord.C(created, "unit")];
			if ((EUnitKind)created[row, CWikiRecord.C(created, "kind")] != EUnitKind.Navy || !r.HeldAny(fleet)
				|| units.Where(CWikiRecord.C(units, "unit"), fleet).Count > 0 || raids.Where(CWikiRecord.C(raids, "unit"), fleet).Count > 0)
			{
				continue;
			}
			fleets.Add((fleet, r.BrigadesOf(fleet).Count));
		}
		var top = fleets.OrderByDescending(f => f.Ships).Take(2).ToList();
		if (top.Count == 0 || top[0].Ships < 2 || (top.Count > 1 && top[1].Ships == top[0].Ships))
		{
			return null;
		}
		CWikiWords w = r.Words;
		bool gone = removed.Where(CWikiRecord.C(removed, "unit"), top[0].Fleet).Count > 0;
		return w.Runs(gone ? "WIKI_TRIVIA_NEVER_FOUGHT_WAS" : "WIKI_TRIVIA_NEVER_FOUGHT",
			gone ? "The $FLEET$ never fought a battle or struck a convoy, though $N$ served in it - more than in any other fleet that never fought."
				: "The $FLEET$ has never fought a battle or struck a convoy, though $N$ have served in it - more than in any other fleet that never fought.",
			("FLEET", Unit(r, top[0].Fleet)), ("N", Plain(w.Counted(top[0].Ships, "WIKI_N_SHIPS", "ship", "ships"))));
	}
}
