using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's figures beside the world's (<c>docs/mechanics/wiki.md</c>, section 4, <i>A country's figures</i>): its
/// industry, men under arms, manpower and national unity on the first of the record's last month counted, each with its
/// rank among the countries that held land then and the highest and lowest of them - a section of its statistics. A
/// country with no government (<see cref="CWikiRanking"/>) is in none of the ranks, counts or extremes; on its own page its
/// figures are given, "Not ranked" where its rank would be, and why it is not ranked behind the section's "[?]".
/// </summary>
public static class CWikiCountryFigures
{
	/// <summary>
	/// The country's figures beside the world's, a section of its statistics; nothing where the record has no month or the
	/// country held no land that month. A figure kept in thousandths of a point - national unity - is given to a tenth,
	/// rounded half up, as the home front gives it (<see cref="CWikiWords.Tenths"/>): 91.7.
	/// </summary>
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
		// The countries ranked: those that held land then and have a government.
		var ranked = rows.Keys.Where(t => CWikiRanking.Ranked(r, t)).ToList();
		var unranked = rows.Keys.Where(t => !CWikiRanking.Ranked(r, t)).OrderBy(r.Country, StringComparer.Ordinal).ToList();
		bool mineRanked = ranked.Contains(tag);
		if (!rows.ContainsKey(tag) || ranked.Count < (mineRanked ? 2 : 1))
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
		static string Points(long thousandths) => CWikiWords.Tenths(thousandths) + "%";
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
			var all = ranked.Select(t => (Tag: t, Value: of(t))).OrderByDescending(x => x.Value).ThenBy(x => r.Country(x.Tag), StringComparer.Ordinal).ToList();
			long mine = of(tag);
			int rank = 1 + all.Count(x => x.Value > mine);
			bool shared = all.Count(x => x.Value == mine) > 1;
			string place = !mineRanked ? w.Text("WIKI_NOT_RANKED", "Not ranked")
				: w.Text(shared ? "WIKI_RANK_SHARED" : "WIKI_RANK_OF", shared ? "$RANK$ of $N$, shared" : "$RANK$ of $N$",
					("RANK", w.Numbered(rank)), ("N", CWikiWords.Figure(all.Count)));
			var top = all[0];
			// Of equals at the foot, too, the first by name.
			var bottom = all.First(x => x.Value == all[^1].Value);
			table.Rows.Add((new List<List<CWikiRun>> { Plain(label), Plain(say(mine)), Plain(place),
				Join(Country(r, top.Tag), Plain(" (" + say(top.Value) + ")")), Join(Country(r, bottom.Tag), Plain(" (" + say(bottom.Value) + ")")) }, false));
		}
		// What was left out is named, and why: a country with no government is not ranked.
		string left = w.And(unranked.Select(r.Country));
		// How it is counted, and who is not ranked and why, behind the "[?]".
		string hint = !mineRanked
			? w.Text("WIKI_HINT_FIGURES_NOT_RANKED", "On $DATE$, the record's last month counted. The other $N$ countries that held land then are ranked, and the highest and lowest are theirs; a figure several share, they share the rank, and of equals the first by name is shown. Men under arms are divisions' strength, a point of a brigade's strength a hundred men; national unity to a tenth of a point.",
				("DATE", w.Date(hour)), ("N", CWikiWords.Figure(ranked.Count)))
			: unranked.Count > 0
			? w.Text("WIKI_HINT_FIGURES_LEFT_OUT", "On $DATE$, the record's last month counted, among the $N$ countries that held land then and had a government; a figure several share, they share the rank, and of equals the first by name is shown. Men under arms are divisions' strength, a point of a brigade's strength a hundred men; national unity to a tenth of a point.",
				("DATE", w.Date(hour)), ("N", CWikiWords.Figure(ranked.Count)))
			: w.Text("WIKI_NOTE_FIGURES", "On $DATE$, the record's last month counted, among the $N$ countries that held land then; a figure several share, they share the rank, and of equals the first by name is shown. Men under arms are divisions' strength, a point of a brigade's strength a hundred men; national unity to a tenth of a point.",
				("DATE", w.Date(hour)), ("N", CWikiWords.Figure(ranked.Count)));
		string? unrankedWhy = !mineRanked
			? w.Text("WIKI_NOTE_FIGURES_NOT_RANKED", "$C$ is not ranked: its files declare no minister, so it has no government.", ("C", r.Country(tag)))
			: unranked.Count == 1
			? w.Text("WIKI_NOTE_FIGURES_ONE_LEFT_OUT", "$LEFT$ is not ranked: its files declare no minister, so it has no government.", ("LEFT", left))
			: unranked.Count > 1
			? w.Text("WIKI_NOTE_FIGURES_LEFT_OUT", "$LEFT$ are not ranked: their files declare no minister, so they have no government.", ("LEFT", left))
			: null;
		var section = new CWikiSection(w.Text("WIKI_STAT_FIGURES", "Beside the world"));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = unrankedWhy is null ? hint : hint + "\n\n" + unrankedWhy });
		page.Statistics.Add(section);
	}
}
