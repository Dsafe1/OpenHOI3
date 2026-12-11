using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Production of the war (<c>docs/mechanics/wiki.md</c>, section 4, <i>Topics</i>), <c>wiki://topic/production</c>: the
/// brigades, ships and air groups each country's production delivered (<c>produced</c>, kept from 4 December 2026), by
/// country, by alliance as it stands, by year and by type; and, for every record, those that came into service after the
/// record's first day (<c>brigade_created</c>) - built, or given by an event - by country.
/// </summary>
public static class CWikiProductionPage
{
	public static string Title(CWikiWords w) => w.Text("WIKI_TOPIC_PRODUCTION", "Production of the war");

	/// <summary>What a unit type is counted as: 0 a brigade, 1 a ship, 2 an air group; a type the game does not know, a brigade.</summary>
	public static int Branch(CWikiRecord r, string type) => r.State.SubUnitTypes.TryGetValue(type, out var t) ? t.Branch switch
	{
		EUnitBranch.Naval => 1,
		EUnitBranch.Air => 2,
		_ => 0,
	} : 0;

	/// <summary>The delivered rows of a table, as (country, type, hour).</summary>
	public static List<(string Tag, string Type, long Hour)> Delivered(CWikiRecord r)
	{
		CPlaythroughTable produced = r.T("produced");
		var rows = new List<(string, string, long)>(produced.Count);
		for (int row = 0; row < produced.Count; row++)
		{
			rows.Add((r.Text(produced[row, CWikiRecord.C(produced, "country")]), r.Text(produced[row, CWikiRecord.C(produced, "type")]), produced.Hours[row]));
		}
		return rows;
	}

	public static CWikiPage Build(CWikiRecord r, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		bool restricted = access is { FullAccess: false };
		bool RowVisible(string tag, long hour) => !restricted || access!.HasFullCountryAccess(tag) || hour <= access.KnownUpToHour(tag);
		var page = new CWikiPage(CWikiTopics.Address("production"), Title(w))
		{
			Kind = w.Text("WIKI_KIND_TOPIC", "Article"),		};
		var delivered = restricted ? Delivered(r).Where(d => RowVisible(d.Tag, d.Hour)).ToList() : Delivered(r);
		CPlaythroughTable created = r.T("brigade_created");
		var service = new List<(string Tag, string Type, long Hour)>();
		for (int row = 0; row < created.Count; row++)
		{
			if (!r.AtStart(created.Hours[row]))
			{
				string owner = r.Text(created[row, CWikiRecord.C(created, "owner")]);
				if (RowVisible(owner, created.Hours[row]))
				{
					service.Add((owner, r.Text(created[row, CWikiRecord.C(created, "type")]), created.Hours[row]));
				}
			}
		}

		// The lead: what was built, and by whom most.
		if (delivered.Count > 0)
		{
			long[] all = Sum(r, delivered);
			string most = delivered.GroupBy(d => d.Tag).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).First().Key;
			// A kind of none left out of the sentence.
			var kinds = new List<List<CWikiRun>>();
			foreach ((long n, string key, string one, string many) in new[] { (all[0], "WIKI_N_BRIGADES", "brigade", "brigades"), (all[1], "WIKI_N_SHIPS", "ship", "ships"),
				(all[2], "WIKI_N_AIR_GROUPS", "air group", "air groups") })
			{
				if (n > 0)
				{
					kinds.Add(Plain(w.Counted(n, key, one, many)));
				}
			}
			page.Lead.AddRange(w.Runs("WIKI_PRODUCTION_LEAD_SINCE", "Since $START$, the world's factories have delivered $WHAT$, the first on $DATE$. ",
				("START", Plain(w.Date(r.Began))), ("DATE", Plain(w.Date(delivered[0].Hour))), ("WHAT", List(w, kinds))));
			// A sentence's first word: "The Soviet Union built the most".
			page.Lead.AddRange(w.Runs("WIKI_PRODUCTION_MOST", "$C$ built the most, $N$ of them.", ("C", Capitalised(Prose(r, most))),
				("N", Plain(w.Count(delivered.Count(d => d.Tag == most))))));
		}
		else
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_PRODUCTION_NONE", "The record holds no production yet; a game recorded before the Wiki kept what a country's factories deliver has none of it. Below is what came into service, built or given.")));
		}

		if (delivered.Count > 0)
		{
			var byCountry = new CWikiSection(w.Text("WIKI_SECTION_PRODUCTION_BY_COUNTRY", "By country"));
			byCountry.Blocks.Add(new CWikiBlock { Table = ByCountry(r, delivered, alliance: true),
				Hint = w.Text("WIKI_NOTE_PRODUCED", "What each country's production delivered to its deployment queue, a brigade, ship or air group each; the alliance as it stands today.") });
			page.Sections.Add(byCountry);
			AddByAlliance(r, page, delivered);
			AddByYear(r, page, delivered);
			AddByType(r, page, delivered);
		}
		if (service.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_SECTION_INTO_SERVICE", "Came into service"));
			section.Blocks.Add(new CWikiBlock { Table = ByCountry(r, service, alliance: false),
				Hint = w.Text("WIKI_NOTE_INTO_SERVICE", "Brigades, ships and air groups first seen on the map after the record's first day: built, or given by an event.") });
			(delivered.Count > 0 ? page.Statistics : page.Sections).Add(section);
		}
		return page;
	}

	/// <summary>Brigades, ships and air groups in rows.</summary>
	private static long[] Sum(CWikiRecord r, IEnumerable<(string Tag, string Type, long Hour)> rows)
	{
		var sums = new long[3];
		foreach (var row in rows)
		{
			sums[Branch(r, row.Type)]++;
		}
		return sums;
	}

	private static CWikiTable ByCountry(CWikiRecord r, List<(string Tag, string Type, long Hour)> rows, bool alliance)
	{
		CWikiWords w = r.Words;
		var table = new CWikiTable { Sortable = true, Cap = 25 };
		table.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
		if (alliance)
		{
			table.Columns.Add((w.Text("WIKI_COL_ALLIANCE", "Alliance"), false));
		}
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BRIGADES", "Brigades"), true), (w.Text("WIKI_COL_SHIPS", "Ships"), true),
			(w.Text("WIKI_COL_AIR_GROUPS", "Air groups"), true), (w.Text("WIKI_COL_TOTAL", "Total"), true) });
		foreach (var group in rows.GroupBy(x => x.Tag).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
		{
			long[] s = Sum(r, group);
			string faction = Faction(r, group.Key);
			var cells = new List<List<CWikiRun>> { Country(r, group.Key) };
			var keys = new List<IComparable> { r.Country(group.Key) };
			if (alliance)
			{
				cells.Add(Plain(faction.Length > 0 ? w.Game(faction) : "–"));
				keys.Add(faction);
			}
			cells.AddRange(new[] { Plain(CWikiWords.Figure(s[0])), Plain(CWikiWords.Figure(s[1])), Plain(CWikiWords.Figure(s[2])), Plain(CWikiWords.Figure(s.Sum())) });
			keys.AddRange(new IComparable[] { s[0], s[1], s[2], s.Sum() });
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		long[] all = Sum(r, rows);
		var total = new List<List<CWikiRun>> { Plain(w.Text("WIKI_TOTAL", "Total")) };
		if (alliance)
		{
			total.Add(Plain(""));
		}
		total.AddRange(new[] { Plain(CWikiWords.Figure(all[0])), Plain(CWikiWords.Figure(all[1])), Plain(CWikiWords.Figure(all[2])), Plain(CWikiWords.Figure(all.Sum())) });
		table.Rows.Add((total, true));
		return table;
	}

	/// <summary>A country's alliance as it stands; empty for none, or a country the game does not hold.</summary>
	private static string Faction(CWikiRecord r, string tag) => r.State.Country(new CCountryTag(tag))?.Faction ?? "";

	/// <summary>Each alliance's production, its members as they stand; and the ratio of the two largest, where there are two.</summary>
	private static void AddByAlliance(CWikiRecord r, CWikiPage page, List<(string Tag, string Type, long Hour)> delivered)
	{
		CWikiWords w = r.Words;
		var groups = delivered.GroupBy(d => Faction(r, d.Tag)).Where(g => g.Key.Length > 0).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).ToList();
		if (groups.Count == 0)
		{
			return;
		}
		var table = new CWikiTable { Fit = true };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_ALLIANCE", "Alliance"), false), (w.Text("WIKI_COL_BRIGADES", "Brigades"), true), (w.Text("WIKI_COL_SHIPS", "Ships"), true),
			(w.Text("WIKI_COL_AIR_GROUPS", "Air groups"), true), (w.Text("WIKI_COL_TOTAL", "Total"), true) });
		foreach (var g in groups)
		{
			long[] s = Sum(r, g);
			table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Game(g.Key)), Plain(CWikiWords.Figure(s[0])), Plain(CWikiWords.Figure(s[1])), Plain(CWikiWords.Figure(s[2])),
				Plain(CWikiWords.Figure(s.Sum())) }, false));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_PRODUCTION_BY_ALLIANCE", "By alliance"));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_BY_ALLIANCE", "Each alliance's members as they stand today, whenever they built; a country in none is left out.") });
		page.Sections.Add(section);
	}

	/// <summary>The world's production a year.</summary>
	private static void AddByYear(CWikiRecord r, CWikiPage page, List<(string Tag, string Type, long Hour)> delivered)
	{
		CWikiWords w = r.Words;
		var table = new CWikiTable { Fit = true };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_YEAR", "Year"), false), (w.Text("WIKI_COL_BRIGADES", "Brigades"), true), (w.Text("WIKI_COL_SHIPS", "Ships"), true),
			(w.Text("WIKI_COL_AIR_GROUPS", "Air groups"), true), (w.Text("WIKI_COL_TOTAL", "Total"), true) });
		foreach (var g in delivered.GroupBy(d => CWikiRecord.DateOf(d.Hour).Year).OrderBy(g => g.Key))
		{
			long[] s = Sum(r, g);
			table.Rows.Add((new List<List<CWikiRun>> { new() { new CWikiRun(g.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), CWikiAddress.OfYear(g.Key)) },
				Plain(CWikiWords.Figure(s[0])), Plain(CWikiWords.Figure(s[1])), Plain(CWikiWords.Figure(s[2])), Plain(CWikiWords.Figure(s.Sum())) }, false));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_PRODUCTION_BY_YEAR", "By year"));
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Statistics.Add(section);
	}

	/// <summary>The types most built, the most first.</summary>
	private static void AddByType(CWikiRecord r, CWikiPage page, List<(string Tag, string Type, long Hour)> delivered)
	{
		CWikiWords w = r.Words;
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_TYPE", "Type"), false), (w.Text("WIKI_COL_BUILT", "Built"), true), (w.Text("WIKI_COL_BUILDERS", "Countries"), true) });
		foreach (var g in delivered.GroupBy(d => d.Type).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
		{
			string name = w.Game(g.Key);
			int builders = g.Select(d => d.Tag).Distinct().Count();
			table.Rows.Add((new List<List<CWikiRun>> { Plain(name), Plain(CWikiWords.Figure(g.Count())), Plain(CWikiWords.Figure(builders)) }, false));
			table.Keys.Add(new IComparable[] { name, g.Count(), builders });
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_PRODUCTION_BY_TYPE", "By type"));
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Statistics.Add(section);
	}
}
