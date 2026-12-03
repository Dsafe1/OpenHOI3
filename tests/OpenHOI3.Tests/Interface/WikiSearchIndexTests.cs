using System;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The search's index (<c>CWiki.SearchIndex</c>, <c>docs/mechanics/wiki.md</c>, section 5) finds what the search found
/// before it was kept: what the last page read of the record, and what the game holds now with no row of it.
/// </summary>
public class WikiSearchIndexTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static CGameState Game()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Poznan", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		Division(state, Ger, 11, "11. Division");
		Division(state, Pol, 12, "12. Division");
		return state;
	}

	private static CUnit Division(CGameState state, CCountryTag owner, int id, string name)
	{
		var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = name };
		unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land))
		{
			Id = id * 10, Unit = unit, Name = "Infantry", Strength = CFixedPoint.Parse("3"),
		});
		state.Country(owner)!.Units.Add(unit);
		return unit;
	}

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	private static string Names(CWiki wiki, CGameState state, string text) =>
		string.Join(" | ", wiki.Search(state, text).Select(f => f.Address + " " + f.Name));

	[Fact]
	public void A_search_after_a_page_read_the_grown_record()
	{
		CGameState state = Game();
		var wiki = new CWiki(key => key);
		Hour(state);
		wiki.Page(state, CWiki.Home);
		Names(wiki, state, "division");
		// The record grows in the same day: a new division, told at the next hour.
		Division(state, Ger, 13, "13. Sturm");
		Hour(state);
		Names(wiki, state, "sturm");
		// A page is asked for, which reads the record again.
		wiki.Page(state, CWiki.Home);
		string after = Names(wiki, state, "sturm");
		Assert.Contains("13. Sturm", after);
	}

	[Fact]
	public void A_search_after_the_game_changed_with_no_new_row()
	{
		CGameState state = Game();
		var wiki = new CWiki(key => key);
		Hour(state);
		wiki.Page(state, CWiki.Home);
		Names(wiki, state, "poznan");
		long rows = state.Playthrough.Rows;
		// A commander the game gains with no row told of him.
		state.Leaders[900] = new OpenHOI3.Sim.Leaders.CLeader(900) { Name = "Poznanski", Country = Pol };
		Assert.Equal(rows, state.Playthrough.Rows);
		string after = Names(wiki, state, "poznan");
		Assert.Contains("Poznanski", after);
	}

	[Fact]
	public void The_results_page_after_the_record_grew()
	{
		CGameState state = Game();
		var wiki = new CWiki(key => key);
		Hour(state);
		wiki.Page(state, CWiki.Home);
		Names(wiki, state, "division");
		Division(state, Ger, 13, "13. Sturm");
		Hour(state);
		// As the window does: the box clicked into, the name typed, Enter - the results page.
		Names(wiki, state, "sturm");
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Search, "sturm"))!;
		string lead = string.Concat(page.Lead.Select(r => r.Text));
		Assert.Equal("One page matches “sturm”.", lead);
		Assert.Equal(1, page.Sections.Count);
	}
}
