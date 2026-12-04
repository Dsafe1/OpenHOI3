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
/// A unit that never held anything (<see cref="CWikiRecord.HeldAny"/>) - the AI's fleets made and removed empty within the
/// hour - is neither found by the search nor drawn by "Random article" (<c>docs/mechanics/wiki.md</c>, section 5); its
/// page is still there for a link that names it.
/// </summary>
public class WikiRandomTests
{
	private static readonly CCountryTag Ger = new("GER");

	[Fact]
	public void A_unit_that_never_held_anything_is_neither_found_nor_drawn_but_has_its_page()
	{
		var state = new CGameState(new CDate(1940, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Stavanger", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var division = new CUnit(EUnitKind.Division, Ger) { Id = 1, Location = 1, Name = "1. Gebirgs-Division" };
		division.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = 10, Unit = division, Strength = CFixedPoint.Parse("3") });
		state.Country(Ger)!.Units.Add(division);
		state.Country(Ger)!.Units.Add(new CUnit(EUnitKind.Navy, Ger) { Id = 2, Location = 1, Name = "Gebirgs-Flottille" });
		state.Playthrough.Start(state);
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);

		var wiki = new CWiki(key => key);
		var held = new CWikiAddress(EWikiKind.Unit, "1");
		var empty = new CWikiAddress(EWikiKind.Unit, "2");
		Assert.Equal(new[] { held }, wiki.Search(state, "gebirgs").Select(f => f.Address).Where(a => a.Kind == EWikiKind.Unit));
		var random = new Random(7);
		var drawn = Enumerable.Range(0, 200).Select(_ => wiki.RandomArticle(state, random)).ToList();
		Assert.Contains((CWikiAddress?)held, drawn);
		Assert.DoesNotContain((CWikiAddress?)empty, drawn);
		var r = new CWikiRecord(state, new CWikiWords(key => key));
		Assert.False(CWikiRandom.Takes(r, empty));
		Assert.True(CWikiRandom.Takes(r, held));
		Assert.NotNull(wiki.Page(state, empty));
	}
}
