using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// the Wiki (<c>docs/mechanics/wiki.md</c>): the page at an address, the pages to start from, and search by name.
/// Reads the game, so it is asked only while the game runs no hours; what it reads is kept while the record does not grow.
/// </summary>
public sealed class CWiki
{
	private readonly CWikiWords _words;
	private CWikiRecord? _record;

	public CWiki(Func<string, string> localise)
	{
		_words = new CWikiWords(localise);
	}

	public CWikiWords Words => _words;

	/// <summary>A mod window's pages, which the Wiki shows as pages of its own (section 6); none where it gives none.</summary>
	public Func<OpenHOI3.Content.Windows.IModPages?>? ModPages { get; set; }

	/// <summary>The articles the mods write for the Wiki, pages of their own and sections added to its pages (section 6).</summary>
	public Func<OpenHOI3.Content.Windows.IModWiki?>? ModWiki { get; set; }

	/// <summary>Whether the game has a record to read: an enhanced game's only.</summary>
	public static bool Available(CGameState state) => CPlaythrough.IsRecording(state);

	/// <summary>
	/// The record as the pages read it: read again when a page is asked for and the record has grown since; a search
	/// takes what was read last, so typing does not read it again.
	/// </summary>
	private CWikiRecord Record(CGameState state, bool fresh = true)
	{
		if (_record is null || !ReferenceEquals(_record.State, state) || (fresh && _record.Rows != state.Playthrough.Rows))
		{
			_record = new CWikiRecord(state, _words);
		}
		return _record;
	}

	/// <summary>
	/// The page at an address, or null where the address names nothing the record holds. <paramref name="player"/> is the
	/// country played, which the main page names.
	/// </summary>
	public CWikiPage? Page(CGameState state, CWikiAddress address, string player = "")
	{
		CWikiRecord r = Record(state);
		bool number = int.TryParse(address.Id, out int id);
		var pages = ModPages?.Invoke();
		var wiki = ModWiki?.Invoke();
		CWikiPage? page = address.Kind switch
		{
			EWikiKind.War when number => CWikiWarPage.Build(r, id),
			EWikiKind.Battle when number => CWikiBattlePage.Build(r, id),
			EWikiKind.Leader when number => CWikiLeaderPage.Build(r, id),
			EWikiKind.Unit when number => CWikiUnitPage.Build(r, id),
			EWikiKind.Country => CWikiCountryPage.Build(r, address.Id.ToUpperInvariant()),
			EWikiKind.Main => CWikiMainPage.Build(r, player),
			EWikiKind.Campaign when number => CWikiCampaignPage.Build(r, id),
			EWikiKind.Battles => CWikiBattlesPage.Build(r, address.Id),
			EWikiKind.Province when number => CWikiProvincePage.Build(r, id),
			EWikiKind.Ship when number => CWikiShipPage.Build(r, id),
			EWikiKind.Pocket when number => CWikiPocketPage.Build(r, id),
			EWikiKind.Minister => CWikiMinisterPage.Build(r, address.Id),
			EWikiKind.Countries => CWikiCountriesPage.Build(r, player),
			EWikiKind.Pages => CWikiModPages.Index(r, pages, wiki, address.Id),
			EWikiKind.Page => CWikiModPages.Page(r, pages, address.Id),
			EWikiKind.Article => CWikiModPages.Article(r, wiki, address.Id, player),
			EWikiKind.Search => SearchPage(state, r, address.Id),
			EWikiKind.Oob => CWikiOobPage.Build(r, address.Id.ToUpperInvariant()),
			_ => null,
		};
		// What the mods' articles add to the Wiki's own pages, after the page's own sections.
		if (page is not null && address.Kind is not (EWikiKind.Pages or EWikiKind.Page or EWikiKind.Article or EWikiKind.Search))
		{
			CWikiModPages.Extend(r, wiki, page, player);
		}
		if (page is not null && address.Kind == EWikiKind.Main)
		{
			CWikiMainPage.AddModBox(r, page, pages, wiki);
		}
		return page;
	}

	/// <summary>The page the window opens on: the main page.</summary>
	public static CWikiAddress Home => CWikiAddress.Main;

	/// <summary>
	/// Pages whose names hold every word typed, best first - accents and case aside, so "lodz" finds Łódź: wars,
	/// campaigns, countries, battles, leaders, provinces, units and ships the record holds; at most <paramref name="most"/>.
	/// A name that is the text typed comes first, and one that begins with the first word before one that only holds it.
	/// </summary>
	public List<(CWikiAddress Address, string Name, string Kind)> Search(CGameState state, string text, int most = 20) =>
		Find(state, text).Take(most).Select(f => (f.Address, f.Name, f.Detail.Length > 0 ? f.Kind + ", " + f.Detail : f.Kind)).ToList();

	/// <summary>A text folded for search: lower case, without accents, and Ł, Ø, ß and the like as their plain letters.</summary>
	public static string Fold(string text)
	{
		var plain = new System.Text.StringBuilder(text.Length);
		foreach (char c in text.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD))
		{
			if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark)
			{
				continue;
			}
			plain.Append(c switch { 'ł' => "l", 'ø' => "o", 'ß' => "ss", 'æ' => "ae", 'œ' => "oe", 'đ' => "d", 'ı' => "i", _ => c.ToString() });
		}
		return plain.ToString();
	}

	/// <summary>
	/// Every page found for a text, best first (<see cref="Search"/>): its address and name; its kind, singular for a
	/// line of the address box's list and plural for a section of the results page; what tells it from its namesakes
	/// (a battle's year, a commander's country) and that column's heading; its kind's weight, and its score.
	/// </summary>
	private List<(CWikiAddress Address, string Name, string Kind, string Detail, string Heading, string DetailHeading, int Weight, int Score)> Find(CGameState state, string text)
	{
		string[] words = Fold(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
		var found = new List<(CWikiAddress Address, string Name, string Kind, string Detail, string Heading, string DetailHeading, int Weight, int Score)>();
		if (words.Length == 0 || text.Trim().Length < 2)
		{
			return found;
		}
		string whole = string.Join(' ', words);
		CWikiRecord r = Record(state, fresh: false);
		CWikiWords w = _words;
		string countryHeading = w.Text("WIKI_COL_COUNTRY", "Country");
		void Consider(CWikiAddress address, string name, string kind, string heading, int weight, string detail = "", string detailHeading = "")
		{
			string folded = Fold(name);
			if (words.All(folded.Contains))
			{
				// The name typed whole comes before any that only holds it: "Berlin" the province before the battles of Berlin.
				bool exact = string.Join(' ', folded.Split(' ', StringSplitOptions.RemoveEmptyEntries)) == whole;
				found.Add((address, name, kind, detail, heading, detailHeading, weight,
					weight * 10 + (folded.StartsWith(words[0], StringComparison.Ordinal) ? 5 : 0) + (exact ? 100 : 0)));
			}
		}
		for (int war = 1; war <= state.Wars.Count; war++)
		{
			Consider(new CWikiAddress(EWikiKind.War, war.ToString()), r.WarName(war), w.Text("WIKI_SEARCH_WAR", "War"), w.Text("WIKI_SEARCH_WARS", "Wars"), 7);
			foreach (var c in r.Campaigns(war, out _))
			{
				Consider(new CWikiAddress(EWikiKind.Campaign, c.Id.ToString()), c.Display, w.Text("WIKI_SEARCH_CAMPAIGN", "Campaign"), w.Text("WIKI_SEARCH_CAMPAIGNS", "Campaigns"), 6);
			}
		}
		foreach (var country in state.Countries)
		{
			Consider(new CWikiAddress(EWikiKind.Country, country.Tag.Value), r.Country(country.Tag.Value), w.Text("WIKI_SEARCH_COUNTRY", "Country"),
				w.Text("WIKI_SEARCH_COUNTRIES", "Countries"), 5);
		}
		// A country's order of battle, while it has units: "order of battle of germany".
		foreach (var country in state.Countries.Where(c => c.Units.Count > 0))
		{
			Consider(CWikiOobPage.Address(country.Tag.Value), CWikiOobPage.Title(r, country.Tag.Value), w.Text("WIKI_SEARCH_OOB", "Order of battle"),
				w.Text("WIKI_SEARCH_OOBS", "Orders of battle"), 5);
		}
		foreach (int battle in r.AllBattles())
		{
			Consider(new CWikiAddress(EWikiKind.Battle, battle.ToString()), r.BattleName(battle), w.Text("WIKI_SEARCH_BATTLE", "Battle"), w.Text("WIKI_SEARCH_BATTLES", "Battles"), 4,
				CWikiRecord.DateOf(r.Eng(battle).Start).Year.ToString(), w.Text("WIKI_COL_YEAR", "Year"));
		}
		foreach (var leader in state.Leaders.Values)
		{
			Consider(new CWikiAddress(EWikiKind.Leader, leader.Id.ToString()), leader.Name, w.Text("WIKI_SEARCH_LEADER", "Commander"), w.Text("WIKI_SEARCH_LEADERS", "Commanders"), 3,
				leader.Country is { } t ? r.Country(t.Value) : "", countryHeading);
		}
		// The members of governments the record names or that sit now: not every name a country's file declares.
		CPlaythroughTable taken = r.T("minister");
		var named = new HashSet<(string, int)>();
		for (int row = 0; row < taken.Count; row++)
		{
			named.Add((r.Text(taken[row, CWikiRecord.C(taken, "country")]), taken[row, CWikiRecord.C(taken, "minister")]));
		}
		foreach (var country in state.Countries)
		{
			foreach (var minister in country.Government.Values)
			{
				named.Add((country.Tag.Value, minister.Id));
			}
		}
		foreach ((string tag, int id) in named)
		{
			if (state.Country(new OpenHOI3.Sim.Countries.CCountryTag(tag))?.Ministers.TryGetValue(id, out var minister) == true)
			{
				Consider(CWikiMinisterPage.Address(tag, id), minister!.Name, w.Text("WIKI_SEARCH_MINISTER", "Politician"), w.Text("WIKI_SEARCH_MINISTERS", "Politicians"), 3,
					r.Country(tag), countryHeading);
			}
		}
		foreach (var group in CWikiModPages.Groups(w, ModPages?.Invoke(), ModWiki?.Invoke()))
		{
			foreach ((string title, CWikiAddress address) in group.Items)
			{
				Consider(address, title, w.Text("WIKI_SEARCH_MOD_PAGE", "Mod page"), w.Text("WIKI_MOD_PAGES", "Mods' pages"), 6);
			}
		}
		for (int province = 1; province < state.Provinces.Count; province++)
		{
			if (state.Province(province).Name.Length > 0)
			{
				Consider(new CWikiAddress(EWikiKind.Province, province.ToString()), state.Province(province).Name, w.Text("WIKI_SEARCH_PROVINCE", "Province"),
					w.Text("WIKI_SEARCH_PROVINCES", "Provinces"), 2);
			}
		}
		CPlaythroughTable created = r.T("unit_created"), brigades = r.T("brigade_created");
		for (int row = 0; row < created.Count && found.Count < 2000; row++)
		{
			int unit = created[row, CWikiRecord.C(created, "unit")];
			Consider(new CWikiAddress(EWikiKind.Unit, unit.ToString()), r.UnitName(unit), w.Text("WIKI_SEARCH_UNIT", "Unit"), w.Text("WIKI_SEARCH_UNITS", "Units"), 1,
				r.Country(r.Text(created[row, CWikiRecord.C(created, "owner")])), countryHeading);
		}
		var fleets = new HashSet<int>(Enumerable.Range(0, created.Count)
			.Where(row => created[row, CWikiRecord.C(created, "kind")] == (int)OpenHOI3.Sim.Units.EUnitKind.Navy).Select(row => created[row, CWikiRecord.C(created, "unit")]));
		for (int row = 0; row < brigades.Count && found.Count < 2000; row++)
		{
			if (fleets.Contains(brigades[row, CWikiRecord.C(brigades, "unit")]))
			{
				int ship = brigades[row, CWikiRecord.C(brigades, "brigade")];
				Consider(new CWikiAddress(EWikiKind.Ship, ship.ToString()), r.ShipName(ship), w.Text("WIKI_SEARCH_SHIP", "Ship"), w.Text("WIKI_SEARCH_SHIPS", "Ships"), 1,
					r.Country(r.Text(brigades[row, CWikiRecord.C(brigades, "owner")])), countryHeading);
			}
		}
		return found.OrderByDescending(f => f.Score).ThenBy(f => f.Name.Length).ToList();
	}

	/// <summary>The most pages the results page lists.</summary>
	public const int SearchPageMost = 200;

	/// <summary>
	/// The results of a search, <c>wiki://search/</c> and the text (<c>docs/mechanics/wiki.md</c>, section 3): the pages
	/// found, at most <see cref="SearchPageMost"/>, a section of each kind - the weightiest kind first - each a table of
	/// their names and what tells them apart. A text that names nothing has a page that says so.
	/// </summary>
	private CWikiPage SearchPage(CGameState state, CWikiRecord r, string text)
	{
		CWikiWords w = _words;
		var found = Find(state, text);
		string typed = text.Trim();
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Search, typed), w.Text("WIKI_SEARCH_TITLE", "Search results"))
		{
			Kind = w.Text("WIKI_KIND_SEARCH", "Search"),
			From = CWikiLinks.Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
		};
		page.Lead.AddRange(CWikiLinks.Plain(CWikiWords.Capital(found.Count switch
		{
			0 => w.Text("WIKI_SEARCH_NONE", "No page is named “$TEXT$”.", ("TEXT", typed)),
			1 => w.Text("WIKI_SEARCH_LEAD_ONE", "One page matches “$TEXT$”.", ("TEXT", typed)),
			<= SearchPageMost => w.Text("WIKI_SEARCH_LEAD", "$N$ pages match “$TEXT$”.", ("N", w.Count(found.Count)), ("TEXT", typed)),
			_ => w.Text("WIKI_SEARCH_LEAD_MORE", "$N$ pages match “$TEXT$”; the first $MOST$ are listed.", ("N", CWikiWords.Figure(found.Count)), ("TEXT", typed),
				("MOST", CWikiWords.Figure(SearchPageMost))),
		})));
		var shown = found.Take(SearchPageMost).ToList();
		var kinds = shown.Select(f => (f.Heading, f.Weight)).Distinct().OrderByDescending(k => k.Weight).ToList();
		foreach ((string heading, int weight) in kinds)
		{
			var mine = shown.Where(f => f.Heading == heading && f.Weight == weight).ToList();
			bool detail = mine.Any(f => f.Detail.Length > 0);
			var table = new CWikiTable { Fit = true, Cap = 15 };
			table.Columns.Add((w.Text("WIKI_COL_NAME", "Name"), false));
			if (detail)
			{
				table.Columns.Add((mine.First(f => f.Detail.Length > 0).DetailHeading, false));
			}
			foreach (var f in mine)
			{
				var cells = new List<List<CWikiRun>> { new() { new CWikiRun(f.Name, f.Address) } };
				if (detail)
				{
					cells.Add(CWikiLinks.Plain(f.Detail));
				}
				table.Rows.Add((cells, false));
			}
			var section = new CWikiSection(w.Text("WIKI_SEARCH_SECTION", "$KIND$ ($N$)", ("KIND", heading), ("N", CWikiWords.Figure(mine.Count))));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		return page;
	}
}
