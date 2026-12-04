using System.Collections.Generic;
using OpenHOI3.Content.Mods;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What the search finds of the offices, the cabinets, the topics and the mods (<c>docs/mechanics/wiki.md</c>, section 3):
/// each post of a country that has held land ("Armament Minister of Germany"), each cabinet by its name, each topic, and each
/// mod laid over the install.
/// </summary>
public static class CWikiPoliticsSearch
{
	public static IEnumerable<(CWikiAddress Address, string Name, string Kind, string Heading, int Weight, string Detail, string DetailHeading)> Entries(CWikiRecord r,
		IReadOnlyList<CMod> mods)
	{
		CWikiWords w = r.Words;
		foreach (string key in CWikiTopics.Keys)
		{
			yield return (CWikiTopics.Address(key), CWikiTopics.Title(w, key)!, w.Text("WIKI_SEARCH_TOPIC", "Article"), w.Text("WIKI_SEARCH_TOPICS", "Articles"), 6, "", "");
		}
		foreach (CMod mod in mods)
		{
			yield return (CWikiModPage.Address(mod), mod.Name, w.Text("WIKI_SEARCH_MOD", "Modification"), w.Text("WIKI_SEARCH_MODS", "Modifications"), 6, "", "");
		}
		string countryHeading = w.Text("WIKI_COL_COUNTRY", "Country");
		foreach (var country in r.State.Countries)
		{
			if (!CWikiLaws.HeldLand(r, country))
			{
				continue;
			}
			string tag = country.Tag.Value;
			foreach (string post in CWikiOffices.Posts(r, country))
			{
				yield return (CWikiOffices.Address(tag, post), CWikiOffices.Title(r, tag, post), w.Text("WIKI_SEARCH_OFFICE", "Office"), w.Text("WIKI_SEARCH_OFFICES", "Offices"), 4,
					r.Country(tag), countryHeading);
			}
			int count = CWikiCabinetPage.Count(r, country);
			for (int n = 1; n <= count; n++)
			{
				yield return (CWikiCabinetPage.Address(tag, n), CWikiCabinetPage.Name(r, country, n), w.Text("WIKI_SEARCH_CABINET", "Cabinet"), w.Text("WIKI_SEARCH_CABINETS", "Cabinets"), 3,
					r.Country(tag), countryHeading);
			}
		}
	}
}
