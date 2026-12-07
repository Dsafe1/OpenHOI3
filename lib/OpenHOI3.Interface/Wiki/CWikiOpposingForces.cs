using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A battle's opposing forces (<c>docs/mechanics/wiki.md</c>, section 4, <i>Battle</i>): each camp's units that fought in
/// it, as a tree under the headquarters they stood under at the battle's first hour - each headquarters' own above it in
/// turn, as they stood then - the two camps side by side, as an encyclopedia's article sets out the opposing armies.
/// </summary>
public static class CWikiOpposingForces
{
	/// <summary>The lines a camp's tree shows; past them, how many more units fought.</summary>
	public const int Most = 40;

	/// <summary>A non-breaking space, so that a line's indent is kept as drawn and as saved.</summary>
	private const string Indent = "\u00a0\u00a0\u00a0\u00a0";

	public static void Add(CWikiRecord r, CWikiPage page, int battle)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit");
		long start = r.Eng(battle).Start;
		// Each camp's units, in the order the record told them; a unit on both - a fleet changing hands - in its first.
		var camps = new Dictionary<int, List<int>> { [1] = new(), [2] = new() };
		var seen = new HashSet<int>();
		foreach (int engagement in r.EngagementsOf(battle))
		{
			var rows = units.Where(CWikiRecord.C(units, "battle"), engagement)
				.Select(row => (Unit: units[row, CWikiRecord.C(units, "unit")], Side: r.UnitSide(units, row)))
				.Concat(r.OpenLosses(engagement).Select(o => (o.Unit, o.Side)));
			foreach ((int unit, int side) in rows)
			{
				int camp = side is 1 or 2 ? r.Camp(engagement, side) : 0;
				if (camp is 1 or 2 && seen.Add(unit))
				{
					camps[camp].Add(unit);
				}
			}
		}
		// Each unit's headquarters at the battle's first hour - or as it was made, for one made since - and theirs above.
		var parent = new Dictionary<int, int>();
		int ParentOf(int unit)
		{
			if (!parent.TryGetValue(unit, out int p))
			{
				p = CWikiLineage.ParentAt(r, unit, start);
				if (p == 0)
				{
					CPlaythroughTable created = r.T("unit_created");
					int made = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
					p = made >= 0 && created.Hours[made] > start ? created[made, CWikiRecord.C(created, "parent")] : 0;
				}
				parent[unit] = p;
			}
			return p;
		}
		// A battle at sea's ships, under the fleet each fought in (CWikiBattleShips): a fleet's own line below it.
		var ships = (r.Eng(battle).Kind == ECombatKind.Naval ? CWikiBattleShips.Of(r, r.EngagementsOf(battle)) : new List<CWikiBattleShip>())
			.GroupBy(s => (s.Camp, s.Fleet)).ToDictionary(g => g.Key,
				g => g.OrderBy(s => r.CapitalShip(r.Brigade(s.Ship).Type) == true ? 0 : 1).ThenBy(s => s.Ship).ToList());
		if (!camps.Values.SelectMany(c => c).Any(u => ParentOf(u) != 0) && ships.Count == 0)
		{
			return;
		}
		var cells = new List<List<CWikiRun>>();
		foreach (int camp in new[] { 1, 2 })
		{
			var fought = camps[camp].ToHashSet();
			// The tree: every unit that fought, and every headquarters above one; children in the order they were told.
			var children = new Dictionary<int, List<int>>();
			var roots = new List<int>();
			var placed = new HashSet<int>();
			void Place(int unit, int depth)
			{
				if (!placed.Add(unit) || depth > 8)
				{
					return;
				}
				int p = ParentOf(unit);
				if (p == 0 || p == unit)
				{
					roots.Add(unit);
					return;
				}
				(children.TryGetValue(p, out var list) ? list : children[p] = new()).Add(unit);
				Place(p, depth + 1);
			}
			foreach (int unit in camps[camp])
			{
				Place(unit, 0);
			}
			var lines = new List<CWikiRun>();
			int shown = 0, hidden = 0;
			void Walk(int unit, int depth, HashSet<int> path)
			{
				if (!path.Add(unit))
				{
					return;
				}
				if (shown < Most)
				{
					if (lines.Count > 0)
					{
						lines.Add(CWikiRun.Plain("\n"));
					}
					lines.Add(CWikiRun.Plain(string.Concat(Enumerable.Repeat(Indent, depth)) + (depth == 0 ? "" : "• ")));
					// A headquarters that did not fight itself is the frame of those that did: muted.
					lines.AddRange(fought.Contains(unit) ? Unit(r, unit)
						: new List<CWikiRun> { new(r.UnitName(unit), new CWikiAddress(EWikiKind.Unit, unit.ToString(CultureInfo.InvariantCulture)), Muted: true) });
					shown++;
					// A fleet's ships on a line of their own below it, each with its type as the game names it.
					if (fought.Contains(unit) && ships.TryGetValue((camp, unit), out var its))
					{
						lines.Add(CWikiRun.Plain("\n" + string.Concat(Enumerable.Repeat(Indent, depth + 1))));
						for (int i = 0; i < its.Count; i++)
						{
							if (i > 0)
							{
								lines.Add(CWikiRun.Plain(", "));
							}
							lines.AddRange(CWikiNavalOrderOfBattle.Name(r, its[i].Ship));
							string type = r.Brigade(its[i].Ship).Type;
							if (type.Length > 0)
							{
								lines.Add(new CWikiRun(" (" + w.Game(type) + ")", Muted: true));
							}
						}
					}
				}
				else if (fought.Contains(unit))
				{
					hidden++;
				}
				foreach (int child in children.GetValueOrDefault(unit) ?? new())
				{
					Walk(child, depth + 1, path);
				}
			}
			foreach (int root in roots)
			{
				Walk(root, 0, new HashSet<int>());
			}
			if (hidden > 0)
			{
				lines.Add(CWikiRun.Plain("\n"));
				lines.Add(new CWikiRun(w.Text("WIKI_OPPOSING_MORE", "and $N$", ("N", w.Counted(hidden, "WIKI_N_MORE_UNITS", "more unit", "more units"))), Muted: true));
			}
			cells.Add(lines.Count > 0 ? lines : Plain("–"));
		}
		// Each camp as the battle's page names it, by its adjective, or by its name where the page is phrased around names ("Allies").
		(CWikiCamp one1, CWikiCamp other1) = CWikiCampName.OfBattle(r, battle);
		bool nouns = CWikiCamp.Nouns(one1, other1);
		string a = one1.Label(nouns), b = other1.Label(nouns);
		if (a == b)
		{
			a = w.And(r.CampCountries(battle, 1).Select(r.Country).Distinct());
			b = w.And(r.CampCountries(battle, 2).Select(r.Country).Distinct());
		}
		var table = new CWikiTable();
		table.Columns.Add((a, false));
		table.Columns.Add((b, false));
		table.Rows.Add((cells, false));
		var section = new CWikiSection(w.Text("WIKI_SECTION_OPPOSING_FORCES", "Opposing forces"));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = ships.Count > 0
			? w.Text("WIKI_NOTE_OPPOSING_FORCES_SHIPS",
				"The units that fought, under the headquarters each stood under at the battle's first hour, and those above them as they stood then; below each fleet, its ships that fought.")
			: w.Text("WIKI_NOTE_OPPOSING_FORCES",
				"The units that fought, under the headquarters each stood under at the battle's first hour, and those above them as they stood then.") });
		page.Sections.Add(section);
	}
}
