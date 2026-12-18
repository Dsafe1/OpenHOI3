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
/// A country's commanders, <c>wiki://leaders/GER</c> (<c>docs/mechanics/wiki.md</c>, section 4): a sortable table a
/// service, those in service first and the most skilled first; why one commands nothing; the country page's link; and a
/// province's cores a country a line.
/// </summary>
public class WikiLeadersTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static (CGameState State, CWiki Wiki) World()
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Danzig", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Province(1).Cores.Add(Pol);
		state.Province(1).Cores.Add(Ger);
		CCountry germany = state.Country(Ger)!;
		void Leader(int id, string name, ELeaderType type, int skill, int max, bool active)
		{
			var leader = new CLeader(id) { Name = name, Country = Ger, Type = type, Rank = 1, Skill = skill, MaxSkill = max };
			state.Leaders[id] = leader;
			if (active)
			{
				germany.ActiveLeaders.Add(leader);
			}
		}
		Leader(1, "Reserve", ELeaderType.Land, 6, 6, active: false);
		Leader(2, "Rommel", ELeaderType.Land, 4, 9, active: true);
		Leader(3, "Guderian", ELeaderType.Land, 5, 9, active: true);
		Leader(4, "Raeder", ELeaderType.Sea, 5, 7, active: true);
		state.Playthrough.Start(state);
		return (state, new CWiki(key => key switch { "GER" => "Germany", "POL" => "Poland", _ => key }));
	}

	[Fact]
	public void A_countrys_commanders_are_a_sortable_table_a_service_those_in_service_and_most_skilled_first()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Leaders, "GER"))!;
		Assert.Equal("Commanders of Germany", page.Title);
		Assert.Equal(new[] { "Army (3)", "Navy (1)" }, page.Sections.Select(s => s.Heading));
		CWikiTable army = page.Sections[0].Blocks.Single().Table!;
		Assert.True(army.Sortable);
		Assert.Equal(army.Rows.Count, army.Keys.Count);
		Assert.Equal(new[] { "Guderian", "Rommel", "Reserve" }, army.Rows.Select(r => Says(r.Cells[0])));
		// One who commands nothing says why, muted: in service with no command, or not in service.
		Assert.Equal("No command", Says(army.Rows[0].Cells[6]));
		Assert.True(army.Rows[0].Cells[6].Single().Muted);
		Assert.Equal("Not in service", Says(army.Rows[2].Cells[6]));
		// At his max skill he learns on - it is no cap - so how far he is to the next still stands.
		Assert.Equal("0%", Says(army.Rows[2].Cells[4]));
		Assert.Contains("has four commanders", Says(page.Lead));
	}

	[Fact]
	public void Only_the_skill_nothing_raises_a_leader_past_has_nothing_to_the_next()
	{
		(CGameState state, CWiki wiki) = World();
		// Past his max skill and half of the way from skill 7 to skill 8.
		state.Leaders[1].Skill = 7;
		state.Leaders[1].Experience = CFixed15.FromInt(29000);
		state.Leaders[2].Skill = CLeaders.MostSkill;
		CWikiTable army = wiki.Page(state, new CWikiAddress(EWikiKind.Leaders, "GER"))!.Sections[0].Blocks.Single().Table!;
		Assert.Equal(new[] { "Rommel", "Guderian", "Reserve" }, army.Rows.Select(r => Says(r.Cells[0])));
		Assert.Equal("–", Says(army.Rows[0].Cells[4]));
		Assert.Equal("50%", Says(army.Rows[2].Cells[4]));
	}

	[Fact]
	public void The_country_page_links_its_commanders_and_a_province_names_its_cores_a_line_each()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage country = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		CWikiInfoRow row = country.Infobox.Single(r => r.Label == "Commanders");
		Assert.Equal(new CWikiAddress(EWikiKind.Leaders, "GER"), row.Value!.Single().Link);
		Assert.Equal("4", Says(row.Value!));

		CWikiPage danzig = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "1"))!;
		Assert.Equal("Poland\nGermany", Says(danzig.Infobox.Single(r => r.Label == "Core of").Value!));
	}
}
