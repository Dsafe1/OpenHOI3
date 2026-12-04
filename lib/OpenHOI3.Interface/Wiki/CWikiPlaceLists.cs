using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The list articles of places (<c>docs/mechanics/wiki.md</c>, section 4, <i>List articles</i>), at the lists' addresses
/// beside the registry's own: the most fought-over places, by the battles fought at each; the capitals that never fell,
/// today's capitals that never changed hands; and the longest sieges (<see cref="CWikiSiegePage"/>).
/// </summary>
public static class CWikiPlaceLists
{
	public static readonly string[] Keys = { "most-fought-over", "capitals-never-fell", "longest-sieges" };

	public static string? Title(CWikiWords w, string key) => key switch
	{
		"most-fought-over" => w.Text("WIKI_LIST_FOUGHT_OVER", "List of the most fought-over places"),
		"capitals-never-fell" => w.Text("WIKI_LIST_CAPITALS", "List of capitals that never fell"),
		"longest-sieges" => w.Text("WIKI_LIST_SIEGES", "List of the longest sieges"),
		_ => null,
	};

	private static string Says(CWikiWords w, string key) => key switch
	{
		"most-fought-over" => w.Text("WIKI_LIST_SAYS_FOUGHT_OVER", "The provinces where most battles were fought on land, as the Wiki counts battles, with how often each changed hands."),
		"capitals-never-fell" => w.Text("WIKI_LIST_SAYS_CAPITALS", "Today's capitals of the countries that hold land that have never changed hands since the record began, those where most battles were fought on land first, then by their victory points."),
		_ => w.Text("WIKI_LIST_SAYS_SIEGES", "The places of victory points held inside an encirclement for $N$ days or more, the longest first: from the day the pocket formed to the day the place changed hands, or the pocket ended, or today.",
			("N", CWikiSiegePage.SiegeDays.ToString(CultureInfo.InvariantCulture))),
	};

	/// <summary>A list's page, or null for a key not one of these.</summary>
	public static CWikiPage? Build(CWikiCategories categories, string key)
	{
		CWikiRecord r = categories.Record;
		CWikiWords w = r.Words;
		if (Title(w, key) is not { } title)
		{
			return null;
		}
		var table = Table(r, key, out int count);
		var page = new CWikiPage(new CWikiAddress(EWikiKind.List, key), title)
		{
			Kind = w.Text("WIKI_KIND_LIST", "List"),
			From = Join(Plain(w.Text("WIKI_LIST_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$ · ", ("DATE", w.Date(r.State.Date)))),
				new List<CWikiRun> { new(w.Text("WIKI_LISTS_ALL", "All lists"), new CWikiAddress(EWikiKind.Lists, "")) }),
		};
		page.Lead.AddRange(Plain(Says(w, key) + " " + (count switch
		{
			0 => w.Text("WIKI_LIST_NONE", "There is nothing to rank yet."),
			1 => w.Text("WIKI_LIST_ONE", "One is ranked."),
			< CWikiCategories.Most => w.Text("WIKI_LIST_N", "$N$ are ranked.", ("N", CWikiWords.Capital(w.Count(count)))),
			_ => w.Text("WIKI_LIST_MOST", "The first $N$ are ranked.", ("N", CWikiWords.Figure(CWikiCategories.Most))),
		})));
		if (table.Rows.Count > 0)
		{
			var section = new CWikiSection(title);
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>Each list a line of the lists' index, after the registry's: its title, and who leads it.</summary>
	public static void AddToIndex(CWikiCategories categories, CWikiList list)
	{
		CWikiRecord r = categories.Record;
		CWikiWords w = r.Words;
		foreach (string key in Keys)
		{
			var item = new List<CWikiRun> { new(Title(w, key)!, new CWikiAddress(EWikiKind.List, key)) };
			if (Leader(r, key) is (string name, long figure))
			{
				item.Add(new CWikiRun(" — " + w.Text("WIKI_LISTS_LEADER", "led by $NAME$ ($N$)", ("NAME", name), ("N", CWikiWords.Figure(figure))), Muted: true));
			}
			list.Items.Add(item);
		}
	}

	/// <summary>Who leads a list and by how much, or null for an empty one.</summary>
	private static (string Name, long Figure)? Leader(CWikiRecord r, string key)
	{
		switch (key)
		{
			case "most-fought-over":
				var places = FoughtOver(r);
				return places.Count > 0 ? (r.Province(places[0].Province), places[0].Battles) : null;
			case "capitals-never-fell":
				var capitals = Capitals(r);
				return capitals.Count > 0 && capitals[0].Battles > 0 ? (r.Province(capitals[0].Province), capitals[0].Battles) : null;
			default:
				var sieges = Longest(r);
				return sieges.Count > 0 ? (CWikiSiegePage.Title(r, sieges[0], sieges), sieges[0].Days) : null;
		}
	}

	/// <summary>Each place fought at, by its battles, the most first: at most the lists' most.</summary>
	private static List<(int Province, long Battles, int Hands)> FoughtOver(CWikiRecord r) =>
		r.AllBattles().Where(b => r.Eng(b).Kind == OpenHOI3.Sim.Combat.ECombatKind.Land).GroupBy(b => r.Eng(b).Province).Where(g => g.Key > 0)
			.Select(g => (Province: g.Key, Battles: (long)g.Count(), Hands: r.ControlOf(g.Key).Count))
			.OrderByDescending(x => x.Battles).ThenByDescending(x => x.Hands).ThenBy(x => x.Province).Take(CWikiCategories.Most).ToList();

	/// <summary>
	/// Today's capitals of the countries that hold land, never changed hands since the record began and held by their
	/// country now: by the battles fought there, then their victory points.
	/// </summary>
	private static List<(string Country, int Province, long Battles)> Capitals(CWikiRecord r)
	{
		var holders = new HashSet<string>();
		for (int p = 1; p < r.State.Provinces.Count; p++)
		{
			if (r.State.Province(p).Owner is { } owner)
			{
				holders.Add(owner.Value);
			}
		}
		var battles = r.AllBattles().Where(b => r.Eng(b).Kind == OpenHOI3.Sim.Combat.ECombatKind.Land).GroupBy(b => r.Eng(b).Province)
			.ToDictionary(g => g.Key, g => (long)g.Count());
		return r.State.Countries
			.Where(c => holders.Contains(c.Tag.Value) && c.Capital > 0 && c.Capital < r.State.Provinces.Count
				&& r.State.Province(c.Capital).Controller?.Value == c.Tag.Value && r.ControlOf(c.Capital).Count == 0)
			.Select(c => (Country: c.Tag.Value, Province: c.Capital, Battles: battles.GetValueOrDefault(c.Capital)))
			.OrderByDescending(x => x.Battles).ThenByDescending(x => r.State.Province(x.Province).Points).ThenBy(x => r.Province(x.Province), StringComparer.Ordinal)
			.Take(CWikiCategories.Most).ToList();
	}

	private static List<CWikiSiegePage.CSiege> Longest(CWikiRecord r) =>
		CWikiSiegePage.Sieges(r).OrderByDescending(s => s.Days).ThenBy(s => s.Formed).Take(CWikiCategories.Most).ToList();

	private static CWikiTable Table(CWikiRecord r, string key, out int count)
	{
		CWikiWords w = r.Words;
		var table = new CWikiTable { Sortable = true, Cap = CWikiCategoryPage.Shown };
		table.Columns.Add((w.Text("WIKI_COL_RANK", "#"), true));
		List<CWikiRun> Flag(string tag) => tag.Length > 0 ? new List<CWikiRun> { new(r.Country(tag), new CWikiAddress(EWikiKind.Country, tag), Flag: tag, FlagOnly: true) } : Plain("–");
		switch (key)
		{
			case "most-fought-over":
			{
				var places = FoughtOver(r);
				count = places.Count;
				table.Columns.AddRange(new[] { (w.Text("WIKI_COL_PLACE", "Place"), false), (w.Text("WIKI_COL_HELD_BY", "Held by"), false),
					(w.Text("WIKI_COL_BATTLES", "Battles"), true), (w.Text("WIKI_COL_CHANGED_HANDS", "Changed hands"), true) });
				for (int i = 0; i < places.Count; i++)
				{
					(int p, long battles, int hands) = places[i];
					string holder = r.State.Province(p).Controller?.Value ?? "";
					table.Rows.Add((new List<List<CWikiRun>> { Plain(CWikiWords.Figure(i + 1)), Province(r, p), Flag(holder), Plain(CWikiWords.Figure(battles)),
						Plain(r.State.Province(p).IsSea ? "–" : CWikiWords.Figure(hands)) }, false));
					table.Keys.Add(new IComparable[] { i + 1, r.Province(p), r.Country(holder), battles, hands });
				}
				break;
			}
			case "capitals-never-fell":
			{
				var capitals = Capitals(r);
				count = capitals.Count;
				table.Columns.AddRange(new[] { (w.Text("WIKI_COL_CAPITAL", "Capital"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false),
					(w.Text("WIKI_COL_BATTLES_THERE", "Battles there"), true), (w.Text("WIKI_COL_VICTORY_POINTS", "Victory points"), true) });
				for (int i = 0; i < capitals.Count; i++)
				{
					(string tag, int p, long battles) = capitals[i];
					int points = r.State.Province(p).Points;
					table.Rows.Add((new List<List<CWikiRun>> { Plain(CWikiWords.Figure(i + 1)), Province(r, p), Country(r, tag), Plain(battles > 0 ? CWikiWords.Figure(battles) : "–"),
						Plain(CWikiWords.Figure(points)) }, false));
					table.Keys.Add(new IComparable[] { i + 1, r.Province(p), r.Country(tag), battles, points });
				}
				break;
			}
			default:
			{
				var sieges = Longest(r);
				count = sieges.Count;
				var all = CWikiSiegePage.Sieges(r);
				table.Columns.AddRange(new[] { (w.Text("WIKI_COL_SIEGE", "Siege"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_HELD_BY", "Held by"), false),
					(w.Text("WIKI_COL_DAYS", "Days"), true) });
				for (int i = 0; i < sieges.Count; i++)
				{
					var s = sieges[i];
					string dates = s.End >= 0 ? w.ShortSpan(s.Formed, s.End) : w.OpenSpan(s.Formed, cell: true);
					string title = CWikiSiegePage.Title(r, s, all);
					table.Rows.Add((new List<List<CWikiRun>> { Plain(CWikiWords.Figure(i + 1)), new List<CWikiRun> { new(title, CWikiSiegePage.Address(s)) }, Plain(dates),
						Flag(s.Holder), Plain(CWikiWords.Figure(s.Days)) }, false));
					table.Keys.Add(new IComparable[] { i + 1, title, s.Formed, r.Country(s.Holder), s.Days });
				}
				break;
			}
		}
		return table;
	}
}
