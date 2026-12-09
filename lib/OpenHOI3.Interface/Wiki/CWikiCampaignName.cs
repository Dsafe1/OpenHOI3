using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A war's campaigns named (<c>docs/mechanics/wiki.md</c>, section 2, <i>A war's campaigns</i>), after the fact, as an
/// encyclopedia names them: "Invasion of Poland" where the country whose land it was fought on surrendered while it was
/// fought or within a month of its end; else after whose land it was - the country with most cores among its battles'
/// provinces, a battle a vote - "Polish campaign", where that is the country's own continent; on another, after the
/// smallest region of the map holding three in five of its battles, "Federated Malaya campaign", else "British campaign in
/// Asia". Two of one name are told apart by their years, "French campaign (1944–1945)"; two of the same years by the
/// region of the province fought over most, then by that province, then by the day each opened.
/// </summary>
public static class CWikiCampaignName
{
	/// <summary>A campaign is an invasion where its land's country surrendered up to this long after its last battle ended.</summary>
	public const long InvasionAfterHours = 30 * CGameState.HoursPerDay;

	/// <summary>The smallest region a campaign on another continent is named after holds this share of its battles, in fifths.</summary>
	public const int RegionFifths = 3;

	/// <summary>The fewest provinces of a region a campaign is named after.</summary>
	public const int RegionProvinces = 5;

	/// <summary>
	/// Each campaign's name and the name it is shown by, in the order given; and the country whose land it invaded and the
	/// hour it surrendered, "" and -1 for none.
	/// </summary>
	public static List<(string Name, string Display, string Invaded, long Surrendered)> Of(CWikiRecord r, int war, IReadOnlyList<CWikiCampaignGrouping.CGroup> campaigns)
	{
		CWikiWords w = r.Words;
		CGameState state = r.State;
		var surrenders = CWikiSettlement.Surrenders(r, war);
		var named = new List<(string Name, string Display, string Invaded, long Surrendered)>();
		var spans = new List<(int From, int To)>();
		foreach (CWikiCampaignGrouping.CGroup c in campaigns)
		{
			long from = c.Opened, to = c.Engagements.Max(e => e.End);
			spans.Add((CWikiRecord.DateOf(from).Year, CWikiRecord.DateOf(to).Year));
			string whose = Whose(r, c);
			bool home = c.Continent.Length == 0 || (state.Country(new CCountryTag(whose)) is { Capital: > 0 } owner && owner.Capital < state.Provinces.Count
				&& state.Province(owner.Capital).Continent == c.Continent);
			// Invaded: its land a country's own, on that country's continent, and the country surrendered while it was fought
			// or within a month of its end.
			long fell = !home || c.Land.Length == 0 || c.Land.Contains('+') ? -1
				: surrenders.Where(s => s.Country == c.Land && s.Hour >= from && s.Hour <= to + InvasionAfterHours).Select(s => s.Hour).DefaultIfEmpty(-1).Min();
			string name;
			if (fell >= 0)
			{
				string country = r.TakesThe(c.Land) ? w.Text("WIKI_THE_COUNTRY", "the $C$", ("C", r.Country(c.Land))) : r.Country(c.Land);
				name = w.Text("WIKI_CAMPAIGN_INVASION", "Invasion of $COUNTRY$", ("COUNTRY", country));
			}
			else if (home)
			{
				name = w.Text("WIKI_CAMPAIGN", "$ADJ$ campaign", ("ADJ", r.Adjective(whose)));
			}
			else if (Region(r, c) is { Length: > 0 } region)
			{
				name = w.Text("WIKI_CAMPAIGN_REGION", "$REGION$ campaign", ("REGION", region));
			}
			else
			{
				name = w.Text("WIKI_CAMPAIGN_IN", "$ADJ$ campaign in $CONTINENT$", ("ADJ", r.Adjective(whose)),
					("CONTINENT", CWikiProvinceRegions.ContinentName(r, c.Continent)));
			}
			named.Add((name, name, fell >= 0 ? c.Land : "", fell));
		}

		// Two of one name told apart by their years; two of the same years by the region of the province fought over most,
		// then by that province.
		string Apart(string name, string what) => w.Text("WIKI_CAMPAIGN_APART", "$NAME$ ($WHAT$)", ("NAME", name), ("WHAT", what));
		var told = named.Select(n => n.Display).ToList();
		var years = new List<string>();
		for (int i = 0; i < named.Count; i++)
		{
			years.Add(spans[i].From == spans[i].To ? spans[i].From.ToString(CultureInfo.InvariantCulture)
				: spans[i].From.ToString(CultureInfo.InvariantCulture) + "–" + spans[i].To.ToString(CultureInfo.InvariantCulture));
		}
		bool[] Shared() => told.Select(t => told.Count(x => x == t) > 1).ToArray();
		bool[] shared = Shared();
		for (int i = 0; i < told.Count; i++)
		{
			told[i] = shared[i] ? Apart(named[i].Name, years[i]) : told[i];
		}
		shared = Shared();
		var places = new int[told.Count];
		for (int i = 0; i < told.Count; i++)
		{
			if (!shared[i])
			{
				continue;
			}
			places[i] = MostFought(r, campaigns[i]);
			(string stateName, string region, _) = CWikiProvinceRegions.Of(r, places[i]);
			string where = region.Length > 0 ? region : stateName.Length > 0 ? stateName : r.Province(places[i]);
			told[i] = Apart(named[i].Name, years[i] + ", " + where);
		}
		shared = Shared();
		var province = new string[told.Count];
		for (int i = 0; i < told.Count; i++)
		{
			if (shared[i])
			{
				(string stateName, string region, _) = CWikiProvinceRegions.Of(r, places[i]);
				string where = region.Length > 0 ? region : stateName.Length > 0 ? stateName : r.Province(places[i]);
				province[i] = years[i] + ", " + where + ", " + r.Province(places[i]);
				told[i] = Apart(named[i].Name, province[i]);
			}
		}
		// Two still alike - the same land fought over in the same years, the same province most - by the day each opened, as
		// two campaigns at sea are: "Polish campaign (1941, Western Poland, Plock, 26 Jun 1941)".
		shared = Shared();
		for (int i = 0; i < told.Count; i++)
		{
			if (shared[i])
			{
				told[i] = Apart(named[i].Name, province[i] + ", " + w.ShortDate(campaigns[i].Opened));
			}
		}
		return named.Select((n, i) => (n.Name, told[i], n.Invaded, n.Surrendered)).ToList();
	}

	/// <summary>
	/// Whose land a campaign was fought on, for its name: the country with most cores among its battles' provinces, a battle
	/// a vote, the first by tag of two as many; else the country whose land it was as the war began; else the country that
	/// defended most of its battles.
	/// </summary>
	public static string Whose(CWikiRecord r, CWikiCampaignGrouping.CGroup c)
	{
		var votes = new Dictionary<string, int>();
		foreach (int battle in c.Battles)
		{
			int province = r.Eng(battle).Province;
			if (province <= 0 || province >= r.State.Provinces.Count)
			{
				continue;
			}
			foreach (string core in r.State.Province(province).Cores.Select(t => t.Value).Distinct())
			{
				votes[core] = votes.GetValueOrDefault(core) + 1;
			}
		}
		if (votes.Count > 0)
		{
			return votes.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal).First().Key;
		}
		if (c.Land.Length > 0)
		{
			return c.Land.Split('+')[0];
		}
		return c.Battles.Select(b => r.CampCountries(b, 2).FirstOrDefault() ?? "").GroupBy(t => t).OrderByDescending(g => g.Count())
			.ThenBy(g => g.Key, StringComparer.Ordinal).First().Key;
	}

	/// <summary>
	/// The smallest region of the map that holds three in five of a campaign's battles and five provinces or more - the
	/// first in the file's order of two as small - named as the region map mode names it; "" for none, and none named as
	/// the campaign's continent.
	/// </summary>
	public static string Region(CWikiRecord r, CWikiCampaignGrouping.CGroup c)
	{
		CGameState state = r.State;
		var counts = new Dictionary<int, int>();
		foreach (int battle in c.Battles)
		{
			int province = r.Eng(battle).Province;
			if (province <= 0 || province >= state.Provinces.Count)
			{
				continue;
			}
			foreach (int region in state.Province(province).Regions.Where(i => i >= 0 && i < state.Regions.Count).Distinct())
			{
				counts[region] = counts.GetValueOrDefault(region) + 1;
			}
		}
		string continent = CWikiProvinceRegions.ContinentName(r, c.Continent);
		foreach ((int region, _) in counts.Where(p => p.Value * 5 >= c.Battles.Count * RegionFifths && state.Regions[p.Key].Provinces.Count >= RegionProvinces)
			.OrderBy(p => state.Regions[p.Key].Provinces.Count).ThenBy(p => p.Key))
		{
			string name = CMapModeText.RegionName(r.Words.Game, state, state.Regions[region]);
			if (name.Length > 0 && !string.Equals(name, continent, StringComparison.OrdinalIgnoreCase))
			{
				return name;
			}
		}
		return "";
	}

	/// <summary>The province of a campaign fought over in most of its battles, the first fought of two as many.</summary>
	public static int MostFought(CWikiRecord r, CWikiCampaignGrouping.CGroup c)
	{
		var counts = new Dictionary<int, (int Count, int First)>();
		for (int i = 0; i < c.Battles.Count; i++)
		{
			int province = r.Eng(c.Battles[i]).Province;
			counts[province] = counts.TryGetValue(province, out var was) ? (was.Count + 1, was.First) : (1, i);
		}
		return counts.OrderByDescending(p => p.Value.Count).ThenBy(p => p.Value.First).First().Key;
	}
}
