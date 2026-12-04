using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page's history (<c>docs/mechanics/wiki.md</c>, section 9), <c>wiki://history/country/GER</c>: the months in which the
/// record told something of the page's subject - its rows that name it, the monthly counts aside, which every month has -
/// the latest first, each a link to the page as it read at the month's end, and to what changed in it since the month
/// listed before and up to today, as an encyclopedia's revision history lists "prev" and "cur".
/// </summary>
public static class CWikiHistoryPage
{
	public static CWikiAddress Address(CWikiAddress page) => new(EWikiKind.History, page.Present.ToString()[CWikiAddress.Scheme.Length..]);

	/// <summary>The page a history's address is of; null where it names none, or one the record keeps no past of.</summary>
	public static CWikiAddress? Subject(string id) => CWikiAddress.Parse(id) is { } page && CWikiAsOf.Kept(page.Kind) && page.Kind != EWikiKind.Redirect ? page.Present : null;

	/// <summary>Whether a page has a history to list: one of a kind kept for past days.</summary>
	public static bool Has(CWikiAddress page) => CWikiAsOf.Kept(page.Kind) && page.Kind != EWikiKind.Redirect;

	public static CWikiPage? Build(CWikiRecord r, string id, Func<CWikiAddress, string?> title)
	{
		if (Subject(id) is not { } subject || title(subject) is not { } name)
		{
			return null;
		}
		CWikiWords w = r.Words;
		var page = new CWikiPage(new CWikiAddress(EWikiKind.History, id), w.Text("WIKI_HISTORY_TITLE", "$NAME$: Revision history", ("NAME", name)))
		{
			Kind = w.Text("WIKI_KIND_HISTORY", "Page history"),
			From = Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.Today)))),
		};
		var months = new SortedDictionary<int, int>();
		foreach (long hour in Hours(r, subject))
		{
			CDate date = CWikiRecord.DateOf(hour);
			int month = date.Year * 12 + date.Month - 1;
			months[month] = months.GetValueOrDefault(month) + 1;
		}
		var back = new List<CWikiRun> { new(name, subject) };
		if (months.Count == 0)
		{
			page.Lead.AddRange(w.Runs("WIKI_HISTORY_NONE", "The record has told nothing of $PAGE$ in any month: its page has read the same since the record began.", ("PAGE", back)));
			return page;
		}
		page.Lead.AddRange(w.Runs("WIKI_HISTORY_LEAD", "The months in which the record told something of $PAGE$, the latest first: $N$. Each opens the page as it read at the month's end; \"prev\" shows what changed in it since the month listed before, and \"cur\" what has changed since then.",
			("PAGE", back), ("N", Plain(w.Counted(months.Count, "WIKI_N_MONTHS", "month", "months")))));
		var table = new CWikiTable { Fit = true, Cap = 25 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_MONTH", "Month"), false), (w.Text("WIKI_COL_ENTRIES", "Entries"), true), (w.Text("WIKI_COL_COMPARE", "Compare"), false) });
		int today = r.Today.DayNumber;
		var list = months.Keys.ToList();
		for (int i = list.Count - 1; i >= 0; i--)
		{
			int end = Math.Min(EndOf(list[i]), today);
			var at = subject with { AsOfDay = end >= today ? 0 : end };
			var compare = new List<CWikiRun>();
			if (i > 0)
			{
				compare.Add(new CWikiRun(w.Text("WIKI_HISTORY_PREV", "prev"), CWikiComparePage.Address(EndOf(list[i - 1]), end, subject)));
			}
			if (end < today)
			{
				if (compare.Count > 0)
				{
					compare.Add(CWikiRun.Plain(" · "));
				}
				compare.Add(new CWikiRun(w.Text("WIKI_HISTORY_CUR", "cur"), CWikiComparePage.Address(end, today, subject)));
			}
			long first = (long)new CDate(list[i] / 12, list[i] % 12 + 1, 1).DayNumber * CGameState.HoursPerDay;
			table.Rows.Add((new List<List<CWikiRun>>
			{
				new() { new CWikiRun(CWikiWords.MonthYear(w, first), at) },
				Plain(CWikiWords.Figure(months[list[i]])), compare,
			}, false));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_REVISIONS", "Revisions"));
		section.Blocks.Add(new CWikiBlock { Table = table });
		section.Blocks.Add(new CWikiBlock { Note = w.Text("WIKI_HISTORY_NOTE", "Entries: the record's rows naming the page's subject that month, those of the monthly counts left out. A month's page is as it read on its last day, the current month's as it stands.") });
		page.Sections.Add(section);
		return page;
	}

	/// <summary>The last day of a month counted from year 0 (year × 12 + month - 1).</summary>
	private static int EndOf(int month) => new CDate((month + 1) / 12, (month + 1) % 12 + 1, 1).DayNumber - 1;

	/// <summary>
	/// The hours of the rows naming a page's subject: a country's in every column of a country, a unit's, a commander's, a
	/// war's, a battle's engagements', a campaign's battles', a province's, an encirclement's - a siege's, its pocket's - or a
	/// ship's; the main page's every row.
	/// The monthly counts are left out.
	/// </summary>
	public static IEnumerable<long> Hours(CWikiRecord r, CWikiAddress subject)
	{
		int.TryParse(subject.Id, out int id);
		var values = new HashSet<int>();
		string[] columns;
		bool text = false;
		switch (subject.Kind)
		{
			case EWikiKind.Country:
				values.Add(r.Record.Texts.Find(subject.Id.ToUpperInvariant()));
				columns = Array.Empty<string>();
				text = true;
				break;
			case EWikiKind.Unit:
				values.Add(id);
				columns = new[] { "unit", "carrier" };
				break;
			case EWikiKind.Leader:
				values.Add(id);
				columns = new[] { "leader", "attacker_leader", "defender_leader", "unit_leader.from", "unit_leader.to" };
				break;
			case EWikiKind.War:
				values.Add(id);
				columns = new[] { "war" };
				break;
			case EWikiKind.Battle when r.IsEngagement(id):
				values.UnionWith(r.EngagementsOf(r.BattleOf(id)));
				columns = new[] { "battle" };
				break;
			case EWikiKind.Campaign when r.Campaign(id) is { } campaign:
				values.UnionWith(campaign.Battles.SelectMany(r.EngagementsOf));
				columns = new[] { "battle" };
				break;
			case EWikiKind.Province:
				values.Add(id);
				columns = new[] { "province" };
				break;
			// A siege is numbered by its pocket: the pocket's rows.
			case EWikiKind.Pocket or EWikiKind.Siege:
				values.Add(id);
				columns = new[] { "pocket" };
				break;
			case EWikiKind.Ship:
				values.Add(id);
				columns = new[] { "brigade", "ship" };
				break;
			case EWikiKind.Main or EWikiKind.Year or EWikiKind.Day or EWikiKind.Battles or EWikiKind.Wall:
				foreach (CPlaythroughTable table in r.Record.Tables.Where(t => !t.Name.EndsWith("_month", StringComparison.Ordinal)))
				{
					for (int row = 0; row < table.Count; row++)
					{
						yield return table.Hours[row];
					}
				}
				yield break;
			default:
				yield break;
		}
		values.Remove(0);
		if (values.Count == 0)
		{
			yield break;
		}
		foreach (CPlaythroughTable table in r.Record.Tables.Where(t => !t.Name.EndsWith("_month", StringComparison.Ordinal)))
		{
			var rows = new HashSet<int>();
			for (int column = 0; column < table.Columns.Length; column++)
			{
				string name = table.Columns[column];
				bool takes = text ? table.IsText[column] && table.IsIndexed[column]
					: !table.IsText[column] && (columns.Contains(name) || columns.Contains(table.Name + "." + name));
				if (!takes || (!text && name is "from" or "to" && !columns.Contains(table.Name + "." + name)))
				{
					continue;
				}
				foreach (int value in values)
				{
					rows.UnionWith(table.Where(column, value));
				}
			}
			foreach (int row in rows)
			{
				yield return table.Hours[row];
			}
		}
	}
}
