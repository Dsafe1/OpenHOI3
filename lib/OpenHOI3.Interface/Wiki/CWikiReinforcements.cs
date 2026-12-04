using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A division's reinforcement track, in its statistics (<c>docs/mechanics/wiki.md</c>, section 4, <i>Unit</i>): month by
/// month its men on the first of the month (<c>unit_month</c>), the men it lost in the month by every cause
/// (<c>losses</c>), and the brigades that joined it - made in it after its first day, or moved in - and left it for another
/// unit (<c>brigade_created</c>, <c>brigade_moved</c>).
/// </summary>
public static class CWikiReinforcements
{
	public static void Add(CWikiRecord r, CWikiPage page, int id)
	{
		if (r.UnitKind(id) != EUnitKind.Division)
		{
			return;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable months = r.T("unit_month"), losses = r.T("losses"), made = r.T("brigade_created"), moved = r.T("brigade_moved"), created = r.T("unit_created");
		int c = created.Where(CWikiRecord.C(created, "unit"), id).FirstOrDefault(-1);
		if (c < 0)
		{
			return;
		}
		long madeAt = created.Hours[c];
		static int MonthOf(long hour)
		{
			CDate d = CWikiRecord.DateOf(hour);
			return d.Year * 12 + d.Month - 1;
		}
		var strength = new Dictionary<int, long>();
		foreach (int row in months.Where(CWikiRecord.C(months, "unit"), id))
		{
			strength[MonthOf(months.Hours[row])] = months[row, CWikiRecord.C(months, "strength")];
		}
		// A month's losses are written at its turn: the row an hour into the next month is the month before's.
		var lost = new Dictionary<int, long>();
		foreach (int row in losses.Where(CWikiRecord.C(losses, "unit"), id))
		{
			int month = MonthOf(losses.Hours[row] - 1);
			lost[month] = lost.GetValueOrDefault(month) + losses[row, CWikiRecord.C(losses, "strength")];
		}
		// Brigades in and out: made in it after its first day, moved in; moved out, to which unit.
		var joined = new Dictionary<int, List<int>>();
		var left = new Dictionary<int, List<(int Brigade, int To)>>();
		foreach (int row in made.Where(CWikiRecord.C(made, "unit"), id, madeAt + CGameState.HoursPerDay))
		{
			int month = MonthOf(made.Hours[row]);
			(joined.TryGetValue(month, out var list) ? list : joined[month] = new()).Add(made[row, CWikiRecord.C(made, "brigade")]);
		}
		foreach (int row in moved.Where(CWikiRecord.C(moved, "to"), id))
		{
			int month = MonthOf(moved.Hours[row]);
			(joined.TryGetValue(month, out var list) ? list : joined[month] = new()).Add(moved[row, CWikiRecord.C(moved, "brigade")]);
		}
		foreach (int row in moved.Where(CWikiRecord.C(moved, "from"), id))
		{
			int month = MonthOf(moved.Hours[row]);
			(left.TryGetValue(month, out var list) ? list : left[month] = new()).Add((moved[row, CWikiRecord.C(moved, "brigade")], moved[row, CWikiRecord.C(moved, "to")]));
		}
		var all = strength.Keys.Concat(lost.Keys).Concat(joined.Keys).Concat(left.Keys).Distinct().OrderBy(m => m).ToList();
		// Nothing but a month or two of strength says no more than the chart: a track only where something came or went.
		if (all.Count < 2 || (joined.Count == 0 && left.Count == 0 && lost.Count == 0))
		{
			return;
		}
		string Type(int brigade) => r.Brigade(brigade).Type is { Length: > 0 } t ? w.Game(t) : "–";
		var table = new CWikiTable { Sortable = true, Cap = 25 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_MONTH", "Month"), false), (w.Text("WIKI_COL_MEN", "Men"), true), (w.Text("WIKI_COL_LOST_IN_MONTH", "Lost in the month"), true),
			(w.Text("WIKI_COL_BRIGADES_JOINED", "Brigades joined"), false), (w.Text("WIKI_COL_BRIGADES_LEFT", "Brigades left"), false) });
		foreach (int month in all)
		{
			long hour = (long)new CDate(month / 12, month % 12 + 1, 1).DayNumber * CGameState.HoursPerDay;
			string name = CWikiWords.MonthYear(w, hour);
			long men = strength.TryGetValue(month, out long s) ? CWikiRecord.Men(s) : -1;
			long gone = CWikiRecord.Men(lost.GetValueOrDefault(month));
			string came = joined.TryGetValue(month, out var into) ? string.Join(", ", into.GroupBy(Type).Select(g => g.Count() == 1 ? g.Key : $"{g.Key} ×{g.Count()}")) : "";
			var went = new List<CWikiRun>();
			foreach (var group in left.GetValueOrDefault(month) ?? new())
			{
				if (went.Count > 0)
				{
					went.Add(CWikiRun.Plain(", "));
				}
				went.Add(CWikiRun.Plain(Type(group.Brigade) + (group.To != 0 ? " → " : "")));
				if (group.To != 0)
				{
					went.AddRange(Unit(r, group.To));
				}
			}
			table.Rows.Add((new List<List<CWikiRun>> { Plain(name), Plain(men >= 0 ? CWikiWords.Figure(men) : "–"), Plain(gone > 0 ? CWikiWords.Figure(gone) : "–"),
				Plain(came.Length > 0 ? came : "–"), went.Count > 0 ? went : Plain("–") }, false));
			table.Keys.Add(new System.IComparable[] { month, men, gone, came, went.Count });
		}
		var section = new CWikiSection(w.Text("WIKI_STAT_MONTH_BY_MONTH", "Strength, losses and brigades by month"));
		section.Blocks.Add(new CWikiBlock { Table = table, Note = w.Text("WIKI_NOTE_MONTH_BY_MONTH",
			"Men on the first of the month; men lost in the month, every cause; brigades made in it after its first day or moved in, and moved out to another unit. A point of a brigade's strength is a hundred men. The record keeps no brigade's loss, nor the men a month's replacements brought.") });
		page.Statistics.Add(section);
	}
}
