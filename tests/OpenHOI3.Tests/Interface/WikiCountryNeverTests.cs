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
/// A country the game knows that has held no land in the whole playthrough - Iceland waiting to be released - is not told
/// as one that was and is gone (<c>docs/mechanics/wiki.md</c>, section 4, the country page).
/// </summary>
public class WikiCountryNeverTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Icl = new("ICL");

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	[Fact]
	public void A_country_that_never_held_land_is_not_formed_and_names_no_capital()
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Reykjavik", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Icl, Name = "Iceland", DefinitionFile = "", Capital = 2 } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		var wiki = new CWiki(key => key switch { "GER" => "Germany", "ICL" => "Iceland", _ => key });

		CWikiPage iceland = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "ICL"))!;
		Assert.Equal("Not formed in this playthrough", Says(iceland.Infobox.Single(r => r.Label == "Status").Value!));
		Assert.DoesNotContain(iceland.Infobox, r => r.Label is "Capital" or "Fate");
		Assert.StartsWith("Iceland has not existed in this playthrough", Says(iceland.Lead));

		CWikiPage germany = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		Assert.Contains(germany.Infobox, r => r.Label == "Capital");
		Assert.DoesNotContain(germany.Infobox, r => r.Label == "Status");
	}
}
