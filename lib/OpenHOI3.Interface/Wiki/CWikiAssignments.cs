using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A division's assignments over time (<c>docs/mechanics/wiki.md</c>, section 4, <i>Unit</i>): each stay of a week or more
/// under a headquarters (<see cref="CWikiLineage.Assignments"/>, from <c>unit_parent</c>), with the chain of command above
/// it as it stood the day the stay began - its corps, army, army group and theatre command, each in its column.
/// </summary>
public static class CWikiAssignments
{
	/// <summary>The levels of command, highest last, as the table's columns run.</summary>
	private static readonly EUnitKind[] Levels = { EUnitKind.Corps, EUnitKind.Army, EUnitKind.ArmyGroup, EUnitKind.Theatre };

	public static void Add(CWikiRecord r, CWikiPage page, int id)
	{
		if (r.UnitKind(id) != EUnitKind.Division)
		{
			return;
		}
		var stays = CWikiLineage.Assignments(r, id);
		if (stays.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		// Each stay's chain: its headquarters, then each one's own at the stay's first hour, up to the top - a headquarters
		// of a kind put in that kind's column, the first of a kind kept where the chain holds two.
		var rows = new List<(long From, long To, Dictionary<EUnitKind, int> Chain)>();
		foreach ((int headquarters, long from, long to) in stays)
		{
			var chain = new Dictionary<EUnitKind, int>();
			int at = headquarters;
			for (int depth = 0; at != 0 && depth < 8; depth++)
			{
				chain.TryAdd(r.UnitKind(at), at);
				at = CWikiLineage.ParentAt(r, at, from);
			}
			rows.Add((from, to, chain));
		}
		var levels = Levels.Where(level => rows.Any(row => row.Chain.ContainsKey(level))).ToList();
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_FROM", "From"), false), (w.Text("WIKI_COL_TO", "To"), false), (w.Text("WIKI_COL_DAYS", "Days"), true) });
		foreach (EUnitKind level in levels)
		{
			table.Columns.Add((CWikiWords.Capital(CWikiUnitPage.KindName(w, level)), false));
		}
		foreach ((long from, long to, var chain) in rows)
		{
			long until = to >= 0 ? to : r.Now;
			// The days between the two dates shown, not whole spans of 24 hours: 3 Sep to 10 Dec is 98, even where the stay
			// began later in the day than it ended.
			long days = until / OpenHOI3.Sim.CGameState.HoursPerDay - from / OpenHOI3.Sim.CGameState.HoursPerDay;
			var cells = new List<List<CWikiRun>> { Plain(CWikiUnitPage.Begun(r, from)), Plain(to >= 0 ? w.ShortDate(to) : w.Text("WIKI_PRESENT", "present")),
				Plain(CWikiWords.Figure(days)) };
			var keys = new List<System.IComparable> { from, to < 0 ? long.MaxValue : to, days };
			foreach (EUnitKind level in levels)
			{
				cells.Add(chain.TryGetValue(level, out int unit) ? Unit(r, unit) : new List<CWikiRun> { new("–", Muted: true) });
				keys.Add(chain.TryGetValue(level, out unit) ? r.UnitName(unit) : "");
			}
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_ASSIGNMENTS", "Assignments"));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_ASSIGNMENTS",
			"Each stay of a week or more under a headquarters, a return within a week one stay; the command above it as it stood the day the stay began. Days: the days from the first date to the second, to today for the present one.") });
		page.Sections.Add(section);
	}
}
