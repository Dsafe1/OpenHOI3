using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// Every country of the playthrough (<c>ohp://countries</c>, <c>docs/mechanics/pedia.md</c>, section 4), a table its
/// reader sorts by any heading: each that holds land now, and each the record saw annexed or at war - its capital,
/// alliance, industry, the wars it fought, the battles it was in, and whether it still stands.
/// </summary>
public static class CPediaCountriesPage
{
	/// <summary>The countries of the playthrough: holding land now, or annexed or at war in the record.</summary>
	public static List<CCountry> Of(CPediaRecord r)
	{
		CPlaythroughTable annexed = r.T("annexed"), sides = r.T("war_side");
		var seen = new HashSet<string>(StringComparer.Ordinal);
		for (int row = 0; row < annexed.Count; row++)
		{
			seen.Add(r.Text(annexed[row, CPediaRecord.C(annexed, "country")]));
		}
		for (int row = 0; row < sides.Count; row++)
		{
			seen.Add(r.Text(sides[row, CPediaRecord.C(sides, "country")]));
		}
		foreach (var war in r.State.Wars)
		{
			seen.UnionWith(war.Attackers.Concat(war.Defenders).Select(t => t.Value));
		}
		return r.State.Countries.Where(c => CCountryLists.OwnedCount(r.State, c.Tag) > 0 || seen.Contains(c.Tag.Value)).ToList();
	}

	public static CPediaPage Build(CPediaRecord r, string player)
	{
		CPediaWords w = r.Words;
		CPlaythroughTable annexed = r.T("annexed"), fought = r.T("battle_country");
		var countries = Of(r);
		var page = new CPediaPage(new CPediaAddress(EPediaKind.Countries, ""), w.Text("OHP_COUNTRIES_TITLE", "Countries of the playthrough"))
		{
			Kind = w.Text("OHP_KIND_LIST", "List"),
			From = Plain(w.Text("OHP_FROM", "From OpenHOI3Pedia, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
			InfoboxTitle = w.Text("OHP_COUNTRIES_TITLE", "Countries of the playthrough"),
		};
		int standing = countries.Count(c => CCountryLists.OwnedCount(r.State, c.Tag) > 0);
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_COUNTRIES", "Countries"), Value = Plain(countries.Count.ToString()) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_STANDING", "Standing"), Value = Plain(standing.ToString()) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_GONE", "Annexed"), Value = Plain((countries.Count - standing).ToString()) });
		if (player.Length > 0)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_MAIN_YOUR_COUNTRY", "Your country"), Value = Country(r, player) });
		}
		page.Lead.AddRange(Plain(w.Text("OHP_COUNTRIES_LEAD", "Every country that held land in this playthrough or fought in it, $N$ in all, $S$ of them still standing. A heading sorts the table.",
			("N", w.Count(countries.Count)), ("S", w.Count(standing)))));

		var table = new CPediaTable { Sortable = true };
		table.Columns.AddRange(new[] { (w.Text("OHP_COL_COUNTRY", "Country"), false), (w.Text("OHP_COL_CAPITAL", "Capital"), false),
			(w.Text("OHP_COL_ALLIANCE", "Alliance"), false), (w.Text("OHP_COL_IC", "IC"), true), (w.Text("OHP_COL_WARS", "Wars"), true),
			(w.Text("OHP_COL_BATTLES", "Battles"), true), (w.Text("OHP_COL_STATUS", "Status"), false) });
		foreach (CCountry country in countries.OrderByDescending(c => c.TotalIc).ThenBy(c => r.Country(c.Tag.Value)))
		{
			string tag = country.Tag.Value;
			bool exists = CCountryLists.OwnedCount(r.State, country.Tag) > 0;
			int code = r.Record.Texts.Find(tag);
			int wars = r.CountryWars(tag).Count;
			int battles = code == 0 ? 0 : fought.Where(CPediaRecord.C(fought, "country"), code).Select(row => fought[row, CPediaRecord.C(fought, "battle")])
				.Where(r.IsEngagement).Select(r.BattleOf).Distinct().Count();
			int gone = code == 0 ? -1 : annexed.Where(CPediaRecord.C(annexed, "country"), code).LastOrDefault(-1);
			string status = exists && country.Overlord is { } master ? w.Text("OHP_PUPPET_OF", "Puppet of $C$", ("C", r.Country(master.Value)))
				: exists ? w.Text("OHP_STANDING", "Standing")
				: gone >= 0 ? w.Text("OHP_ANNEXED_ON", "Annexed $DATE$", ("DATE", w.Date(annexed.Hours[gone]))) : w.Text("OHP_NO_LAND", "Holds no land");
			string alliance = exists && country.Faction.Length > 0 ? w.Game(country.Faction) : "–";
			table.Rows.Add((new List<List<CPediaRun>>
			{
				Country(r, tag), exists ? Province(r, country.Capital) : Plain("–"), Plain(alliance), Plain(exists ? country.TotalIc.ToString() : "–"),
				Plain(wars.ToString()), Plain(battles.ToString()), Plain(status),
			}, false));
			table.Keys.Add(new IComparable[] { r.Country(tag), exists ? r.Province(country.Capital) : "", alliance, exists ? country.TotalIc : -1, wars, battles,
				exists ? "" : status });
		}
		var section = new CPediaSection(w.Text("OHP_SECTION_COUNTRIES", "Countries"));
		section.Blocks.Add(new CPediaBlock { Table = table });
		page.Sections.Add(section);
		return page;
	}
}
