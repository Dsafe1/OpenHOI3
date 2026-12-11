using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The list of countries (<c>wiki://countries</c>, <c>docs/mechanics/wiki.md</c>, section 4), in tables their reader
/// sorts by any heading: those that hold land now - capital, alliance, industry, the wars they fought, the battles they
/// were in, an overlord - and those that hold none, annexed, at war or in a battle in the record - when, by whom.
/// </summary>
public static class CWikiCountriesPage
{
	public static readonly CWikiAddress Address = new(EWikiKind.Countries, "");

	public static string Title(CWikiWords w) => w.Text("WIKI_COUNTRIES_TITLE", "List of countries");

	/// <summary>
	/// The countries of the playthrough: holding land now, annexed or at war in the record - each of which held land in it -
	/// or in a camp of any battle, land, sea or air, though it never held land (an exile's forces fighting on).
	/// </summary>
	public static List<CCountry> Of(CWikiRecord r)
	{
		CPlaythroughTable annexed = r.T("annexed"), sides = r.T("war_side");
		var seen = new HashSet<string>(StringComparer.Ordinal);
		for (int row = 0; row < annexed.Count; row++)
		{
			seen.Add(r.Text(annexed[row, CWikiRecord.C(annexed, "country")]));
		}
		for (int row = 0; row < sides.Count; row++)
		{
			seen.Add(r.Text(sides[row, CWikiRecord.C(sides, "country")]));
		}
		foreach (var war in r.State.Wars)
		{
			seen.UnionWith(war.Attackers.Concat(war.Defenders).Select(t => t.Value));
		}
		seen.UnionWith(r.Book.Countries());
		return r.State.Countries.Where(c => CCountryLists.OwnedCount(r.State, c.Tag) > 0 || seen.Contains(c.Tag.Value)).ToList();
	}

	public static CWikiPage Build(CWikiRecord r, string player) => Build(r, player, null);

	public static CWikiPage Build(CWikiRecord r, string player, CWikiAccess? access)
	{
		CWikiWords w = r.Words;
		bool restricted = access is { FullAccess: false };
		CPlaythroughTable annexed = r.T("annexed");
		var countries = Of(r);
		// A list page: its lead says the counts, so no infobox repeats them and the tables have the page's width.
		var page = new CWikiPage(Address, Title(w))
		{
			Kind = w.Text("WIKI_KIND_LIST", "List"),
		};
		if (restricted)
		{
			page.Hatnotes.Add(Plain(w.Text("WIKI_COUNTRIES_INTEL_HATNOTE",
				"Foreign industrial capacity and battle counts reflect espionage estimates and confirmed intelligence.")));
		}
		bool Exists(CCountry c) => CCountryLists.OwnedCount(r.State, c.Tag) > 0;
		var standing = countries.Where(Exists).ToList();
		var fallen = countries.Where(c => !Exists(c)).ToList();
		page.Lead.AddRange(Plain(w.Text("WIKI_COUNTRIES_LEAD", "The following are lists of countries based on their status as of $DATE$.", ("DATE", w.Date(r.Today)))));
		page.Lead.Add(CWikiRun.HintMark(w.Text("WIKI_NOTE_COUNTRIES_SINCE",
			"Criteria for inclusion: a country has to have held land or fought in a battle since $START$.", ("START", w.Date(r.Began)))));

		static List<CWikiRun> Dash() => new() { new CWikiRun("–", Muted: true) };
		static List<CWikiRun> Figure(long value) => value == 0 ? Dash() : Plain(CWikiWords.Figure(value));
		// A country's battles as the record book and its own records count them: those still being fought too.
		int Battles(string tag) => restricted
			? r.Book.CountryBouts(tag).Count(b => access!.IsBattleVisible(b.Battle))
			: r.Book.CountryBouts(tag).Count;

		CPlaythroughTable countryMonths = r.T("country_month");
		(long Key, List<CWikiRun> Cell) DisplayedIc(CCountry country)
		{
			string tag = country.Tag.Value;
			if (!restricted || access!.HasFullCountryAccess(tag))
			{
				return (country.TotalIc, Figure(country.TotalIc));
			}
			long? est = access.EstimatedFigure(tag, country.TotalIc, 101);
			if (est is long v)
			{
				return (v, Plain("~" + CWikiWords.Figure(v)));
			}
			long horizon = access.KnownUpToHour(tag);
			if (horizon >= 0)
			{
				int code = r.Record.Texts.Find(tag);
				if (code != 0)
				{
					int last = countryMonths.Where(CWikiRecord.C(countryMonths, "country"), code, 0, horizon + 1).LastOrDefault(-1);
					if (last >= 0)
					{
						long ic = countryMonths[last, CWikiRecord.C(countryMonths, "ic")];
						return (ic, Figure(ic));
					}
				}
			}
			return (-1L, Plain("?"));
		}

		var held = new CWikiTable { Sortable = true, Cap = 25 };
		held.Columns.AddRange(new[] { (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_CAPITAL", "Capital"), false),
			(w.Text("WIKI_COL_ALLIANCE", "Alliance"), false), (w.Text("WIKI_COL_IC", "IC"), true), (w.Text("WIKI_COL_WARS", "Wars"), true),
			(w.Text("WIKI_COL_BATTLES", "Battles"), true), (w.Text("WIKI_COL_STATUS", "Status"), false) });
		var standingRows = standing.Select(c =>
		{
			(long icKey, List<CWikiRun> icCell) = DisplayedIc(c);
			return (Country: c, IcKey: icKey, IcCell: icCell);
		}).OrderByDescending(x => x.IcKey).ThenBy(x => r.Country(x.Country.Tag.Value)).ToList();
		foreach ((CCountry country, long icKey, List<CWikiRun> icCell) in standingRows)
		{
			string tag = country.Tag.Value;
			int wars = r.CountryWars(tag).Count, battles = Battles(tag);
			string master = country.Overlord?.Value ?? "";
			string alliance = country.Faction.Length > 0 ? w.Game(country.Faction) : "";
			held.Rows.Add((new List<List<CWikiRun>>
			{
				Country(r, tag), Province(r, country.Capital), alliance.Length > 0 ? Plain(alliance) : Dash(), icCell,
				Figure(wars), Figure(battles), master.Length > 0 ? w.Runs("WIKI_PUPPET_OF", "Puppet of $C$", ("C", Country(r, master))) : new(),
			}, false));
			held.Keys.Add(new IComparable[] { r.Country(tag), r.Province(country.Capital), alliance, icKey, wars, battles, master.Length > 0 ? r.Country(master) : "" });
		}
		if (held.Rows.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_COUNTRIES_STANDING", "Standing ($N$)", ("N", CWikiWords.Figure(held.Rows.Count))));
			section.Blocks.Add(new CWikiBlock { Table = held });
			page.Sections.Add(section);
		}

		// The countries that hold no land: annexed, when and by whom, or landless without the record seeing them annexed.
		var gone = new CWikiTable { Sortable = true, Cap = 25 };
		gone.Columns.AddRange(new[] { (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_ANNEXED", "Annexed"), false),
			(w.Text("WIKI_COL_BY", "By"), false), (w.Text("WIKI_COL_WARS", "Wars"), true), (w.Text("WIKI_COL_BATTLES", "Battles"), true) });
		var rows = fallen.Select(c =>
		{
			int code = r.Record.Texts.Find(c.Tag.Value);
			int row = code == 0 ? -1 : CWikiLifetime.EndRow(r, c.Tag.Value) is >= 0 and var ended ? ended : annexed.Where(CWikiRecord.C(annexed, "country"), code).LastOrDefault(-1);
			return (Country: c, Row: row, Code: code);
		}).OrderBy(x => x.Row < 0 ? long.MaxValue : annexed.Hours[x.Row]).ThenBy(x => r.Country(x.Country.Tag.Value));
		foreach ((CCountry country, int row, int code) in rows)
		{
			string tag = country.Tag.Value;
			int wars = r.CountryWars(tag).Count, battles = Battles(tag);
			string by = row >= 0 ? r.Text(annexed[row, CWikiRecord.C(annexed, "by")]) : "";
			gone.Rows.Add((new List<List<CWikiRun>>
			{
				Country(r, tag), row >= 0 ? Plain(w.ShortDate(annexed.Hours[row])) : Dash(), by.Length > 0 ? Country(r, by) : Dash(), Figure(wars), Figure(battles),
			}, false));
			gone.Keys.Add(new IComparable[] { r.Country(tag), row >= 0 ? (long)annexed.Hours[row] : long.MaxValue, by.Length > 0 ? r.Country(by) : "", wars, battles });
		}
		if (gone.Rows.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_COUNTRIES_GONE", "Annexed or landless ($N$)", ("N", CWikiWords.Figure(gone.Rows.Count))));
			section.Blocks.Add(new CWikiBlock { Table = gone });
			page.Sections.Add(section);
		}
		if (!restricted)
		{
			CWikiIndustryRiver.Add(r, page);
			CWikiArmyRiver.Add(r, page);
		}
		return page;
	}
}
