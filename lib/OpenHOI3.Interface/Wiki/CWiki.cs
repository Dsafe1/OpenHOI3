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
			_ => null,
		};
		// What the mods' articles add to the Wiki's own pages, after the page's own sections.
		if (page is not null && address.Kind is not (EWikiKind.Pages or EWikiKind.Page or EWikiKind.Article))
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
	/// A name that begins with the first word comes before one that only holds it.
	/// </summary>
	public List<(CWikiAddress Address, string Name, string Kind)> Search(CGameState state, string text, int most = 20)
	{
		string[] words = Fold(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
		var found = new List<(CWikiAddress, string, string, int)>();
		if (words.Length == 0 || text.Trim().Length < 2)
		{
			return new();
		}
		CWikiRecord r = Record(state, fresh: false);
		CWikiWords w = _words;
		void Consider(CWikiAddress address, string name, string kind, int weight)
		{
			string folded = Fold(name);
			if (words.All(folded.Contains))
			{
				found.Add((address, name, kind, weight * 10 + (folded.StartsWith(words[0], StringComparison.Ordinal) ? 5 : 0)));
			}
		}
		for (int war = 1; war <= state.Wars.Count; war++)
		{
			Consider(new CWikiAddress(EWikiKind.War, war.ToString()), r.WarName(war), w.Text("WIKI_SEARCH_WAR", "War"), 7);
			foreach (var c in r.Campaigns(war, out _))
			{
				Consider(new CWikiAddress(EWikiKind.Campaign, c.Id.ToString()), c.Display, w.Text("WIKI_SEARCH_CAMPAIGN", "Campaign"), 6);
			}
		}
		foreach (var country in state.Countries)
		{
			Consider(new CWikiAddress(EWikiKind.Country, country.Tag.Value), r.Country(country.Tag.Value), w.Text("WIKI_SEARCH_COUNTRY", "Country"), 5);
		}
		foreach (int battle in r.AllBattles())
		{
			Consider(new CWikiAddress(EWikiKind.Battle, battle.ToString()), r.BattleName(battle),
				w.Text("WIKI_SEARCH_BATTLE", "Battle") + ", " + CWikiRecord.DateOf(r.Eng(battle).Start).Year, 4);
		}
		foreach (var leader in state.Leaders.Values)
		{
			Consider(new CWikiAddress(EWikiKind.Leader, leader.Id.ToString()), leader.Name,
				w.Text("WIKI_SEARCH_LEADER", "Commander") + (leader.Country is { } t ? ", " + r.Country(t.Value) : ""), 3);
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
				Consider(CWikiMinisterPage.Address(tag, id), minister!.Name, w.Text("WIKI_SEARCH_MINISTER", "Politician") + ", " + r.Country(tag), 3);
			}
		}
		foreach (var group in CWikiModPages.Groups(w, ModPages?.Invoke(), ModWiki?.Invoke()))
		{
			foreach ((string title, CWikiAddress address) in group.Items)
			{
				Consider(address, title, w.Text("WIKI_SEARCH_MOD_PAGE", "Mod page"), 6);
			}
		}
		for (int province = 1; province < state.Provinces.Count; province++)
		{
			if (state.Province(province).Name.Length > 0)
			{
				Consider(new CWikiAddress(EWikiKind.Province, province.ToString()), state.Province(province).Name, w.Text("WIKI_SEARCH_PROVINCE", "Province"), 2);
			}
		}
		CPlaythroughTable created = r.T("unit_created"), brigades = r.T("brigade_created");
		for (int row = 0; row < created.Count && found.Count < 2000; row++)
		{
			int unit = created[row, CWikiRecord.C(created, "unit")];
			Consider(new CWikiAddress(EWikiKind.Unit, unit.ToString()), r.UnitName(unit),
				w.Text("WIKI_SEARCH_UNIT", "Unit") + ", " + r.Country(r.Text(created[row, CWikiRecord.C(created, "owner")])), 1);
		}
		var fleets = new HashSet<int>(Enumerable.Range(0, created.Count)
			.Where(row => created[row, CWikiRecord.C(created, "kind")] == (int)OpenHOI3.Sim.Units.EUnitKind.Navy).Select(row => created[row, CWikiRecord.C(created, "unit")]));
		for (int row = 0; row < brigades.Count && found.Count < 2000; row++)
		{
			if (fleets.Contains(brigades[row, CWikiRecord.C(brigades, "unit")]))
			{
				int ship = brigades[row, CWikiRecord.C(brigades, "brigade")];
				Consider(new CWikiAddress(EWikiKind.Ship, ship.ToString()), r.ShipName(ship),
					w.Text("WIKI_SEARCH_SHIP", "Ship") + ", " + r.Country(r.Text(brigades[row, CWikiRecord.C(brigades, "owner")])), 1);
			}
		}
		return found.OrderByDescending(f => f.Item4).ThenBy(f => f.Item2.Length).Take(most).Select(f => (f.Item1, f.Item2, f.Item3)).ToList();
	}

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
}
