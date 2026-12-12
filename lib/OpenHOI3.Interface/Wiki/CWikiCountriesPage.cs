using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Revolts;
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
	/// or in a camp of any battle, land, sea or air, though it never held land (an exile's forces fighting on) - but for a
	/// country with no government (<see cref="Listed"/>), which the list leaves out and names.
	/// </summary>
	public static List<CCountry> Of(CWikiRecord r) => Playing(r).Where(c => Listed(r, c)).ToList();

	/// <summary>
	/// Whether <paramref name="country"/> is listed: it has a government (<see cref="CWikiRanking.Ranked"/>), or it is the
	/// rebels - whose files declare no minister either, but who are no mod's helper and are listed for their battles.
	/// </summary>
	private static bool Listed(CWikiRecord r, CCountry country) =>
		CWikiRanking.Ranked(r, country.Tag.Value) || CRebelFactions.IsRebels(country.Tag);

	/// <summary>The countries of the playthrough, as <see cref="Of"/>, those with no government among them.</summary>
	private static List<CCountry> Playing(CWikiRecord r)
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
		// The wars' sides as the record read holds them: as of a past day, those in a war begun by then.
		for (int war = 1; war <= r.State.Wars.Count; war++)
		{
			seen.UnionWith(r.WarMembers(war).Keys);
		}
		seen.UnionWith(r.Book.Countries());
		return r.State.Countries.Where(c => CWikiAsOf.HoldsLand(r, c.Tag.Value) || seen.Contains(c.Tag.Value)).ToList();
	}

	public static CWikiPage Build(CWikiRecord r, string player)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable annexed = r.T("annexed");
		var playing = Playing(r);
		var countries = playing.Where(c => Listed(r, c)).ToList();
		// A country with no government is left out, and named behind the criteria's "[?]".
		string notListed = CWikiRanking.NotListed(r, playing.Where(c => !Listed(r, c)).Select(c => c.Tag.Value));
		// A list page: its lead says the counts, so no infobox repeats them and the tables have the page's width.
		var page = new CWikiPage(Address, Title(w))
		{
			Kind = w.Text("WIKI_KIND_LIST", "List"),		};
		// Every figure as the record read holds it: the game's now, or as of a past day - the Wiki's fog of war shows the list
		// so (wiki.md, section 10) - its land, alliance and overlord then, its industry its count of the last month by then,
		// its capital where the record kept capitals by then; never the game's of today under a dated page.
		bool Exists(CCountry c) => CWikiAsOf.HoldsLand(r, c.Tag.Value);
		long? counted = CWikiAsOf.IcCounted(r);
		bool icKnown = !r.Past || counted is not null;
		bool capitals = !r.Past || CWikiCapitals.KeptSince(r) is >= 0 and var since && since <= r.Now;
		var standing = countries.Where(Exists).ToList();
		var fallen = countries.Where(c => !Exists(c)).ToList();
		page.Lead.AddRange(Plain(w.Text("WIKI_COUNTRIES_LEAD", "The following are lists of countries based on their status as of $DATE$.", ("DATE", w.Date(r.Today)))));
		page.Lead.Add(CWikiRun.HintMark(w.Text("WIKI_NOTE_COUNTRIES_SINCE",
			"Criteria for inclusion: a country has to have held land or fought in a battle since $START$.", ("START", w.Date(r.Began))) + notListed));

		static List<CWikiRun> Dash() => new() { new CWikiRun("–", Muted: true) };
		static List<CWikiRun> Figure(long value) => value == 0 ? Dash() : Plain(CWikiWords.Figure(value));
		// A country's battles as the record book and its own records count them: those still being fought too.
		int Battles(string tag) => r.Book.CountryBouts(tag).Count;

		var held = new CWikiTable { Sortable = true, Cap = 25 };
		held.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
		if (capitals)
		{
			held.Columns.Add((w.Text("WIKI_COL_CAPITAL", "Capital"), false));
		}
		held.Columns.Add((w.Text("WIKI_COL_ALLIANCE", "Alliance"), false));
		if (icKnown)
		{
			// As of a past day, the month's count it is, dated: "IC (1 December 1940)".
			held.Columns.Add((counted is { } month ? w.Text("WIKI_COL_IC_COUNTED", "IC ($DATE$)", ("DATE", w.Date(month))) : w.Text("WIKI_COL_IC", "IC"), true));
		}
		held.Columns.AddRange(new[] { (w.Text("WIKI_COL_WARS", "Wars"), true), (w.Text("WIKI_COL_BATTLES", "Battles"), true), (w.Text("WIKI_COL_STATUS", "Status"), false) });
		foreach ((CCountry country, long ic) in standing.Select(c => (Country: c, Ic: CWikiAsOf.Ic(r, c))).OrderByDescending(x => x.Ic).ThenBy(x => r.Country(x.Country.Tag.Value)))
		{
			string tag = country.Tag.Value;
			int wars = r.CountryWars(tag).Count, battles = Battles(tag);
			string master = CWikiAsOf.Overlord(r, country)?.Value ?? "";
			string faction = CWikiAsOf.Faction(r, country);
			string alliance = faction.Length > 0 ? w.Game(faction) : "";
			int capital = CWikiCapitals.Of(r, country) ?? 0;
			var cells = new List<List<CWikiRun>> { Country(r, tag) };
			var keys = new List<IComparable> { r.Country(tag) };
			if (capitals)
			{
				cells.Add(Province(r, capital));
				keys.Add(r.Province(capital));
			}
			cells.Add(alliance.Length > 0 ? Plain(alliance) : Dash());
			keys.Add(alliance);
			if (icKnown)
			{
				cells.Add(Figure(ic));
				keys.Add(ic);
			}
			cells.AddRange(new[] { Figure(wars), Figure(battles), master.Length > 0 ? w.Runs("WIKI_PUPPET_OF", "Puppet of $C$", ("C", Country(r, master))) : new() });
			keys.AddRange(new IComparable[] { wars, battles, master.Length > 0 ? r.Country(master) : "" });
			held.Rows.Add((cells, false));
			held.Keys.Add(keys.ToArray());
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
		CWikiIndustryRiver.Add(r, page);
		CWikiArmyRiver.Add(r, page);
		return page;
	}
}
