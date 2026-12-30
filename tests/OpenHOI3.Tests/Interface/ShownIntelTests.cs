using System;
using System.Linq;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Settings;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A game watched hides nothing, and what each country knows stays as it was (<c>docs/mechanics/observer.md</c>, section 4).
/// </summary>
public class ShownIntelTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	/// <summary>A province of Poland's of which Germany knows nothing.</summary>
	private static CProvince Unknown(CGameState state)
	{
		CProvince province = state.Provinces.First(p => p.Id > 0);
		Array.Clear(province.Intel);
		return province;
	}

	[Fact]
	public void A_province_is_shown_as_known_in_full_and_the_country_knows_no_more_of_it()
	{
		CGameState state = ScriptWorld.State();
		CProvince province = Unknown(state);
		Assert.Equal(0, CShownIntel.Level(state, province, Ger));

		state.Observed = true;

		Assert.Equal(9, CShownIntel.Level(state, province, Ger));
		Assert.Equal(0, CProvinceIntel.Level(state, province, Ger));
		Assert.All(province.Intel, level => Assert.Equal(0, level));
		// The figure that says what the country knows says it still.
		Assert.Equal("0", CProvinceViewText.Espionage(state, province, Ger));
		Assert.NotEqual("?", CProvinceViewText.Manpower(state, province, Ger));
	}

	[Fact]
	public void Another_country_s_figures_are_the_true_ones()
	{
		CGameState state = ScriptWorld.State();
		CCountry germany = state.Country(Ger)!, poland = state.Country(Pol)!;
		poland.NationalUnity = CFixedPoint.FromInt(70);
		string Unity() => CEspionageEstimates.Make(key => key, state, germany, poland).Boxes["national_unity_number"];
		Assert.Equal("?", Unity());

		state.Observed = true;

		Assert.Equal("70.0", Unity());
		Assert.Equal(100, CEspionageScreenText.ProductionChance(state, germany, poland));
	}

	[Fact]
	public void The_Wiki_s_pages_are_of_today_whatever_the_lobby_s_rule()
	{
		CGameState state = ScriptWorld.State();
		state.GamePlay.WikiIntel = EWikiIntelRule.FogOfWar;
		Assert.Equal(EWikiIntelRule.FogOfWar, CWikiAccess.KeyOf(state, "GER", endGame: false).Rule);

		state.Observed = true;

		Assert.Equal(EWikiIntelRule.Open, CWikiAccess.KeyOf(state, "GER", endGame: false).Rule);
	}
}
