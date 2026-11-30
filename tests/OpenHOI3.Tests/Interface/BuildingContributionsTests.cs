using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Rules;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The enhanced fix <c>building_contributions</c>: a province view tooltip lists the province's buildings beside its
/// other contributors, and the resource figure's says what its modifiers come to (<c>docs/mechanics/provinceview.md</c>,
/// section 7). On the figures of a German province of BlackICE's on 30 April 1936, whose crude oil showed 2.5 from a base
/// of 2 under lines that came to -36.8%: its two oil wells' +60% were the line not shown.
/// </summary>
public sealed class BuildingContributionsTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CBuilding OilWell = new(0, "oil_well", 10, "local_crude_oil", CFixedPoint.Parse("0.3"));
	private static readonly CBuilding PoliceStation = new(1, "police_station", 10, CRevoltRisk.LocalRevoltRisk, CFixedPoint.Parse("-1.2"));

	private static readonly Dictionary<string, string> Texts = new()
	{
		["BASE"] = "Base:",
		["oil_well"] = "Oil Well",
		["police_station"] = "Police Station",
		["revolt_risk"] = "Revolt Risk",
		["childhood"] = "Childhood",
		["focus"] = "Natural resources focus",
		["mining"] = "Mining",
		["grofaz"] = "GROFAZ_PLAYER",
		["MINIMUM_REVOLT_RISK"] = "Minimum",
		[CBuildingContributions.TotalKey] = "Total",
	};

	private static string Localise(string key) => Texts.TryGetValue(key, out string? text) ? text : key;

	private static CModifier Source(CModifier into, List<CModifierSource> sources, string name, string kind, string value)
	{
		var modifier = new CModifier(name);
		modifier.Set(kind, CFixedPoint.Parse(value));
		into.Add(modifier);
		sources.Add(new CModifierSource(modifier));
		return modifier;
	}

	/// <param name="enhanced">An enhanced game with every fix, or the faithful game.</param>
	private static (CGameState State, CProvince Province) Heide(bool enhanced)
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 };
		var heide = new CProvince(1, "Heide", isSea: false) { Owner = Ger, Controller = Ger };
		heide.Cores.Add(Ger);
		heide.SetBuildingLevel(OilWell, CFixedPoint.FromInt(2));
		heide.SetBuildingLevel(PoliceStation, CFixedPoint.Parse("1.5"));
		heide.CurrentProducing[EGoods.CrudeOil] = CFixedPoint.FromInt(2);
		var state = new CGameState(new CDate(1936, 4, 30), new[] { new CProvince(0, "", isSea: false), heide }, new[] { germany },
			buildings: new[] { OilWell, PoliceStation });
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		// The province's modifier as its rebuild makes it: the buildings unnamed, then its sources.
		heide.Modifier.Add("local_crude_oil", CFixedPoint.Parse("0.6"));
		heide.Modifier.Add(CRevoltRisk.LocalRevoltRisk, CFixedPoint.Parse("-1.8"));
		Source(heide.Modifier, heide.ModifierSources, "revolt_risk", "local_resources", "-0.498");
		Source(germany.Modifier, germany.ModifierSources, "childhood", "global_crude_oil", "-0.02");
		Source(germany.Modifier, germany.ModifierSources, "focus", "global_crude_oil", "0.25");
		Source(germany.Modifier, germany.ModifierSources, "mining", "global_crude_oil", "0.1");
		Source(germany.Modifier, germany.ModifierSources, "grofaz", "global_resources", "-0.45");
		Source(germany.Modifier, germany.ModifierSources, "focus", "global_resources", "0.25");
		// A later source of none of these, as the real one has: a source list then ends with a break of its own.
		Source(germany.Modifier, germany.ModifierSources, "backstory", "global_ic", "0.1");
		CProvinceIntel.Rebuild(state);
		return (state, heide);
	}

	[Fact]
	public void The_resource_figures_tooltip_names_the_buildings_and_says_what_the_modifiers_come_to()
	{
		(CGameState state, CProvince heide) = Heide(enhanced: true);
		Assert.Equal("Base: §Y2.00§W\n"
			+ "Oil Well (2): §G+60.0%§W\n"
			+ "Revolt Risk: §R-49.8%§W\n"
			+ "\n"
			+ "Childhood: §R-2.0%§W\n"
			+ "Natural resources focus: §G+25.0%§W\n"
			+ "Mining: §G+10.0%§W\n"
			+ "\n"
			+ "GROFAZ_PLAYER: §R-45.0%§W\n"
			+ "Natural resources focus: §G+25.0%§W\n"
			+ "\n"
			+ "Total: §G+23.2%§W\n", CProvinceViewTooltips.Resource(Localise, state, heide, EGoods.CrudeOil));
		// Which is what the figure is: 2 x 1.232.
		Assert.Equal(CFixedPoint.Parse("2.464"), CResources.Yield(state.Country(Ger)!, heide, EGoods.CrudeOil));
	}

	[Fact]
	public void The_faithful_game_leaves_the_buildings_out_as_the_original_does()
	{
		(CGameState state, CProvince heide) = Heide(enhanced: false);
		string text = CProvinceViewTooltips.Resource(Localise, state, heide, EGoods.CrudeOil);
		Assert.DoesNotContain("Oil Well", text);
		Assert.DoesNotContain("Total", text);
		Assert.StartsWith("Base: §Y2.00§W\nRevolt Risk: §R-49.8%§W\n\n", text);
	}

	[Fact]
	public void Without_the_mods_word_for_it_the_total_is_left_out_and_the_buildings_stay()
	{
		(CGameState state, CProvince heide) = Heide(enhanced: true);
		string text = CProvinceViewTooltips.Resource(key => key == CBuildingContributions.TotalKey ? key : Localise(key), state, heide, EGoods.CrudeOil);
		Assert.Contains("Oil Well (2): §G+60.0%§W", text);
		Assert.DoesNotContain(CBuildingContributions.TotalKey, text);
	}

	[Fact]
	public void The_revolt_risk_tooltip_names_a_police_station_at_what_works_of_it()
	{
		(CGameState state, CProvince heide) = Heide(enhanced: true);
		Assert.Contains("Police Station (1.50): ", CRevoltRiskTooltip.Text(Localise, state, heide, Ger));
		(state, heide) = Heide(enhanced: false);
		Assert.DoesNotContain("Police Station", CRevoltRiskTooltip.Text(Localise, state, heide, Ger));
	}
}
