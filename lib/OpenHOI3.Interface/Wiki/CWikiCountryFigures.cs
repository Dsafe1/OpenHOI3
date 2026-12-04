using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's figures beside the world's (<c>docs/mechanics/wiki.md</c>, section 4, <i>A country's figures</i>): its
/// industry, men under arms, manpower and national unity on the first of the record's last month counted, each with its
/// rank among the countries that held land then and the highest and lowest of them - a section of its statistics.
/// </summary>
public static class CWikiCountryFigures
{
	/// <summary>
	/// A figure kept in thousandths of a point - national unity, dissent, war exhaustion - to a tenth, rounded half up, as
	/// both this table and the home front give it: 91.7.
	/// </summary>
	public static string Tenths(long thousandths) => ((Math.Max(0, thousandths) + 50) / 100 / 10.0).ToString("0.0", CultureInfo.InvariantCulture);

	public static void Add(CWikiRecord r, CWikiPage page, string tag)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable months = r.T("country_month"), units = r.T("unit_month");
		if (months.Count == 0)
		{
			return;
		}
		long hour = months.Hours[months.Count - 1];
		var rows = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int row = months.Count - 1; row >= 0 && months.Hours[row] == hour; row--)
		{
			rows[r.Text(months[row, CWikiRecord.C(months, "country")])] = row;
		}
		if (!rows.ContainsKey(tag) || rows.Count < 2)
		{
			return;
		}
		// Men under arms: each country's divisions' strength in the month's rows of units, a point of a brigade's strength a hundred men.
		var men = rows.Keys.ToDictionary(t => t, _ => 0L, StringComparer.Ordinal);
		for (int row = units.Count - 1; row >= 0 && units.Hours[row] >= hour; row--)
		{
			if (units.Hours[row] == hour && men.ContainsKey(r.Text(units[row, CWikiRecord.C(units, "owner")])) && r.IsDivision(units[row, CWikiRecord.C(units, "unit")]))
			{
				string owner = r.Text(units[row, CWikiRecord.C(units, "owner")]);
				men[owner] += units[row, CWikiRecord.C(units, "strength")];
			}
		}
		static string Points(long thousandths) => Tenths(thousandths) + "%";
		var figures = new List<(string Label, Func<string, long> Of, Func<long, string> Say)>
		{
			(w.Text("WIKI_FIGURE_IC", "Industrial capacity"), t => months[rows[t], CWikiRecord.C(months, "ic")], v => CWikiWords.Figure(v)),
			(w.Text("WIKI_FIGURE_MEN", "Men under arms"), t => men[t] / 10, v => CWikiWords.Figure(v)),
			(w.Text("WIKI_FIGURE_MANPOWER", "Manpower pool"), t => months[rows[t], CWikiRecord.C(months, "manpower")], v => CWikiWords.Figure(v)),
			(w.Text("WIKI_FIGURE_UNITY", "National unity"), t => months[rows[t], CWikiRecord.C(months, "unity")], Points),
		};
		var table = new CWikiTable();
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_FIGURE", "Figure"), false), (w.Text("WIKI_COL_VALUE", "Value"), true), (w.Text("WIKI_COL_RANK", "Rank"), false),
			(w.Text("WIKI_COL_HIGHEST", "Highest"), false), (w.Text("WIKI_COL_LOWEST", "Lowest"), false) });
		foreach (var (label, of, say) in figures)
		{
			var all = rows.Keys.Select(t => (Tag: t, Value: of(t))).OrderByDescending(x => x.Value).ThenBy(x => r.Country(x.Tag), StringComparer.Ordinal).ToList();
			long mine = of(tag);
			int rank = 1 + all.Count(x => x.Value > mine);
			bool shared = all.Count(x => x.Value == mine) > 1;
			string place = w.Text(shared ? "WIKI_RANK_SHARED" : "WIKI_RANK_OF", shared ? "$RANK$ of $N$, shared" : "$RANK$ of $N$",
				("RANK", Ranked(rank)), ("N", CWikiWords.Figure(all.Count)));
			var top = all[0];
			// Of equals at the foot, too, the first by name.
			var bottom = all.First(x => x.Value == all[^1].Value);
			table.Rows.Add((new List<List<CWikiRun>> { Plain(label), Plain(say(mine)), Plain(place),
				Join(Country(r, top.Tag), Plain(" (" + say(top.Value) + ")")), Join(Country(r, bottom.Tag), Plain(" (" + say(bottom.Value) + ")")) }, false));
		}
		var section = new CWikiSection(w.Text("WIKI_STAT_FIGURES", "Beside the world"));
		section.Blocks.Add(new CWikiBlock
		{
			Table = table,
			Note = w.Text("WIKI_NOTE_FIGURES", "On $DATE$, the record's last month counted, among the $N$ countries that held land then; a figure several share, they share the rank, and of equals the first by name is shown. Men under arms are divisions' strength, a point of a brigade's strength a hundred men; national unity to a tenth of a point. A country a mod keeps for its own workings is ranked with the rest where it holds land: the game marks none apart.",
				("DATE", w.Date(hour)), ("N", CWikiWords.Figure(rows.Count))),
		});
		page.Statistics.Add(section);
	}

	/// <summary>A rank as English writes it: "1st", "2nd", "11th", "23rd".</summary>
	public static string Ranked(int n)
	{
		string suffix = (n % 100) is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
		return n.ToString(CultureInfo.InvariantCulture) + suffix;
	}
}
