using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A land battle's air war, "In the air" (<c>docs/mechanics/wiki.md</c>, section 4, *The memorial*): the air battles and
/// air attacks on troops fought over its province while it was fought - an engagement of theirs begun before it ended and
/// ended after it began - and every air wing that flew in them, by side. Tied only by the place and the hours, which the
/// record holds exactly; an air unit's order to cover a province is not counted, which is no flight over it.
/// </summary>
public static class CWikiSkyOverBattle
{
	public static void Add(CWikiRecord r, CWikiPage page, int battle)
	{
		if (!r.IsEngagement(battle))
		{
			return;
		}
		battle = r.BattleOf(battle);
		var first = r.Eng(battle);
		if (first.Kind != ECombatKind.Land)
		{
			return;
		}
		CWikiWords w = r.Words;
		long start = first.Start, end = r.BattleEnd(battle);
		var over = new List<int>();
		foreach (int other in r.AllBattles())
		{
			var e = r.Eng(other);
			if (e.Province == first.Province && e.Kind is ECombatKind.Air or ECombatKind.LandBombing
				&& r.EngagementsOf(other).Any(n => r.Eng(n).Start <= end && r.Eng(n).End >= start))
			{
				over.Add(other);
			}
		}
		if (over.Count == 0)
		{
			return;
		}
		// Each wing in the engagements that overlapped the battle: its country, and how many of each kind it flew in.
		CPlaythroughTable units = r.T("battle_unit");
		var wings = new Dictionary<int, (string Owner, HashSet<int> Air, HashSet<int> Attacks)>();
		foreach (int other in over)
		{
			foreach (int n in r.EngagementsOf(other).Where(n => r.Eng(n).Start <= end && r.Eng(n).End >= start))
			{
				foreach (int row in units.Where(CWikiRecord.C(units, "battle"), n))
				{
					int unit = units[row, CWikiRecord.C(units, "unit")];
					if (r.UnitKind(unit) != EUnitKind.Air)
					{
						continue;
					}
					if (!wings.TryGetValue(unit, out var was))
					{
						wings[unit] = was = (r.Text(units[row, CWikiRecord.C(units, "owner")]), new HashSet<int>(), new HashSet<int>());
					}
					(r.Eng(n).Kind == ECombatKind.Air ? was.Air : was.Attacks).Add(other);
				}
			}
		}
		int air = over.Count(b => r.Eng(b).Kind == ECombatKind.Air), attacks = over.Count - air;
		var parts = new List<string>();
		if (air > 0)
		{
			parts.Add(w.Counted(air, "WIKI_N_AIR_BATTLES", "air battle", "air battles"));
		}
		if (attacks > 0)
		{
			parts.Add(w.Counted(attacks, "WIKI_N_TROOP_ATTACKS", "attack on troops", "attacks on troops"));
		}
		string place = r.Province(first.Province);
		string fought = string.Join(w.Text("WIKI_LIST_AND", " and "), parts);
		var section = new CWikiSection(w.Text("WIKI_SECTION_IN_THE_AIR", "In the air"));
		section.Text(Plain(wings.Count > 0
			? w.Text(r.BattleOver(battle) ? "WIKI_SKY_LEAD" : "WIKI_SKY_LEAD_NOW", r.BattleOver(battle)
				? "While the battle was fought, $FOUGHT$ were fought over $PLACE$, with $N$ taking part."
				: "Since the battle began, $FOUGHT$ have been fought over $PLACE$, with $N$ taking part.",
				("FOUGHT", fought), ("PLACE", place), ("N", w.Counted(wings.Count, "WIKI_N_AIR_WINGS", "air wing", "air wings")))
			: w.Text(r.BattleOver(battle) ? "WIKI_SKY_LEAD_NO_WINGS" : "WIKI_SKY_LEAD_NO_WINGS_NOW", r.BattleOver(battle)
				? "While the battle was fought, $FOUGHT$ were fought over $PLACE$." : "Since the battle began, $FOUGHT$ have been fought over $PLACE$.",
				("FOUGHT", fought), ("PLACE", place))));
		if (wings.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_WING", "Air wing"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false) });
			if (air > 0)
			{
				table.Columns.Add((w.Text("WIKI_COL_AIR_BATTLES", "Air battles"), true));
			}
			if (attacks > 0)
			{
				table.Columns.Add((w.Text("WIKI_COL_TROOP_ATTACKS", "Attacks on troops"), true));
			}
			foreach (var pair in wings.OrderByDescending(p => p.Value.Air.Count + p.Value.Attacks.Count).ThenBy(p => r.UnitName(p.Key)))
			{
				var cells = new List<List<CWikiRun>> { Unit(r, pair.Key),
					new() { new(r.Country(pair.Value.Owner), new CWikiAddress(EWikiKind.Country, pair.Value.Owner), Flag: pair.Value.Owner, FlagOnly: true) } };
				var keys = new List<IComparable> { r.UnitName(pair.Key), r.Country(pair.Value.Owner) };
				if (air > 0)
				{
					cells.Add(Plain(pair.Value.Air.Count > 0 ? CWikiWords.Figure(pair.Value.Air.Count) : "–"));
					keys.Add((long)pair.Value.Air.Count);
				}
				if (attacks > 0)
				{
					cells.Add(Plain(pair.Value.Attacks.Count > 0 ? CWikiWords.Figure(pair.Value.Attacks.Count) : "–"));
					keys.Add((long)pair.Value.Attacks.Count);
				}
				table.Rows.Add((cells, false));
				table.Keys.Add(keys.ToArray());
			}
			section.Blocks.Add(new CWikiBlock { Table = table, Note = w.Text("WIKI_NOTE_SKY",
				"The air battles and air attacks on troops fought over the province while the battle was - an engagement of theirs begun before it ended and ended after it began - and the wings in them, each battle counted once. An air unit ordered to cover the province but in no fight there is not counted.") });
		}
		page.Sections.Add(section);
	}
}
