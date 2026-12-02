using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A country's page in the Wiki (<c>docs/mechanics/wiki.md</c>, section 4) for a country with no capital - the rebels:
/// no capital row, and a lead that names none, whether it holds land or not.
/// </summary>
public class WikiCountryNoCapitalTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Reb = new("REB");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"REB" => "Partisans",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static (CGameState State, CWiki Wiki) Game(bool rebelsHoldLand)
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Potsdam", isSea: false) { Owner = rebelsHoldLand ? Reb : Ger, Controller = rebelsHoldLand ? Reb : Ger },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Reb, Name = "Partisans", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		return (state, new CWiki(Localise));
	}

	[Fact]
	public void A_country_with_no_capital_and_no_land_has_no_capital_row_and_a_whole_sentence()
	{
		(CGameState state, CWiki wiki) = Game(rebelsHoldLand: false);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "REB"))!;
		Assert.DoesNotContain("Capital", page.Infobox.Select(row => row.Label));
		Assert.Equal("Partisans are the rebels of this playthrough's risings; they hold no land of their own.", Says(page.Lead));

		// One with a capital still names it.
		CWikiPage germany = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		Assert.Equal("Berlin", Says(germany.Infobox.Single(row => row.Label == "Capital").Value!));
	}

	[Fact]
	public void A_country_with_no_capital_holding_land_is_told_without_one()
	{
		(CGameState state, CWiki wiki) = Game(rebelsHoldLand: true);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "REB"))!;
		Assert.DoesNotContain("Capital", page.Infobox.Select(row => row.Label));
		Assert.StartsWith("Partisans is a country of this playthrough. ", Says(page.Lead));
	}
}
