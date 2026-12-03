using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A trait's category typed in another letter case is the trait's own, its members with it (<c>docs/mechanics/wiki.md</c>,
/// section 4; the maintainer's): <c>wiki://category/traits-Desert_Fox</c> lists those with <c>desert_fox</c>.
/// </summary>
public class WikiTraitCategoryCaseTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"desert_fox" => "Desert Fox",
		_ => key,
	};

	private static IEnumerable<string> Texts(CWikiPage page) =>
		page.Lead.Select(r => r.Text).Concat(page.Sections.SelectMany(s => s.Blocks).SelectMany(b =>
			(b.Paragraph ?? new()).Select(r => r.Text)
			.Concat(b.Table is { } t ? t.Rows.SelectMany(row => row.Cells).SelectMany(c => c).Select(r => r.Text) : Enumerable.Empty<string>())));

	[Fact]
	public void A_traits_category_in_another_case_lists_its_members()
	{
		var fox = new CTrait("desert_fox") { AllowedLand = true };
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Tobruk", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } })
		{
			Traits = new[] { fox },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var rommel = new CLeader(1) { Name = "Rommel", Country = Ger, Type = ELeaderType.Land, Rank = 1, Skill = 4, MaxSkill = 9 };
		rommel.Traits.Add(fox);
		state.Leaders[1] = rommel;
		state.Country(Ger)!.ActiveLeaders.Add(rommel);
		state.Playthrough.Start(state);
		var wiki = new CWiki(Localise);

		CWikiPage exact = wiki.Page(state, new CWikiAddress(EWikiKind.Category, "traits-desert_fox"))!;
		CWikiPage other = wiki.Page(state, new CWikiAddress(EWikiKind.Category, "traits-Desert_Fox"))!;
		Assert.Equal("Commanders with Desert Fox", other.Title);
		Assert.Contains("Rommel", Texts(exact));
		Assert.Contains("Rommel", Texts(other));
		Assert.DoesNotContain(Texts(other), t => t.Contains("No page is in it yet"));
	}
}
