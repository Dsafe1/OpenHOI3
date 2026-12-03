using System;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The search's index finds what the record told since the last page was built (<c>docs/mechanics/wiki.md</c>, section 5;
/// the maintainer's): a division raised since is offered without a page asked for first, once the box is clicked into -
/// not at each letter typed, which made the index again after every hour in BlackICE.
/// </summary>
public class WikiSearchGrownTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static void Division(CGameState state, int id, string name)
	{
		var unit = new CUnit(EUnitKind.Division, Ger) { Id = id, Location = 1, Name = name };
		unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land))
		{
			Id = id * 10, Unit = unit, Name = "Infantry", Strength = CFixedPoint.Parse("3"),
		});
		state.Country(Ger)!.Units.Add(unit);
	}

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	[Fact]
	public void A_division_raised_since_the_last_page_is_found()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		Division(state, 11, "11. Division");
		Hour(state);
		var wiki = new CWiki(key => key);
		wiki.Page(state, CWiki.Home);
		Assert.Contains(wiki.Search(state, "division"), f => f.Name == "11. Division");
		// A division raised a month later, told by the record, and no page built since.
		Division(state, 13, "13. Sturm");
		for (int hour = 0; hour < 30 * CGameState.HoursPerDay; hour++)
		{
			Hour(state);
		}
		// As the window does: the box clicked into, then the name typed.
		wiki.WarmSearch(state);
		Assert.Contains(wiki.Search(state, "sturm"), f => f.Name == "13. Sturm" && f.Address == new CWikiAddress(EWikiKind.Unit, "13"));
		// Typed without the box clicked into again, a unit raised since is not looked for at each letter.
		Division(state, 14, "14. Sturm");
		Hour(state);
		Assert.DoesNotContain(wiki.Search(state, "sturm"), f => f.Name == "14. Sturm");
		wiki.WarmSearch(state);
		Assert.Contains(wiki.Search(state, "sturm"), f => f.Name == "14. Sturm");
	}

	[Fact]
	public void A_letter_typed_after_a_commander_changed_does_not_hide_a_division_from_the_next_click()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		Division(state, 11, "11. Division");
		Hour(state);
		var wiki = new CWiki(key => key);
		wiki.Page(state, CWiki.Home);
		wiki.WarmSearch(state);
		Assert.Contains(wiki.Search(state, "division"), f => f.Name == "11. Division");
		// A division raised and told; then a commander the game gains, which makes a typed letter build the index again.
		Division(state, 13, "13. Sturm");
		Hour(state);
		state.Leaders[900] = new OpenHOI3.Sim.Leaders.CLeader(900) { Name = "Sturmführer", Country = Ger };
		wiki.Search(state, "s");
		// That rebuild read the record afresh, so the division is there - and the next click into the box keeps it.
		wiki.WarmSearch(state);
		Assert.Contains(wiki.Search(state, "sturm"), f => f.Name == "13. Sturm");
	}
}
