using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Interface.Tooltips.Tables;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// How the consumer goods slider's need was come to and what its setting does to dissent, which an enhanced game adds to
/// its tooltip, against <c>docs/mechanics/sliders.md</c>, section 6, and <c>production.md</c>, section 3.
/// </summary>
public class ConsumerGoodsCostTextTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"OPENHOI_GOODS_COST_HEAD" => "How the need is worked out",
		"OPENHOI_GOODS_COST_SHARE" => "Of IC",
		"OPENHOI_GOODS_COST_IC" => "IC",
		"OPENHOI_GOODS_COST_PEACE" => "Peace",
		"OPENHOI_GOODS_COST_WAR" => "War",
		"OPENHOI_GOODS_COST_ARMY" => "Army ($BRIGADES$ over $IC$, $NEUTRALITY$)",
		"OPENHOI_GOODS_COST_LEAST" => "Least",
		"OPENHOI_GOODS_COST_MOST" => "Most",
		"OPENHOI_GOODS_COST_DISSENT" => "Dissent modifier",
		"OPENHOI_GOODS_COST_NEED" => "Need",
		"OPENHOI_GOODS_COST_SET" => "Set",
		"OPENHOI_GOODS_COST_CHANGE" => "Dissent a day",
		"OPENHOI_GOODS_COST_NOTE" => "A point under adds a hundredth.",
		_ => key,
	};

	/// <summary>A localisation without the block's keys: a mod that gives none.</summary>
	private static string Bare(string key) => key.StartsWith("OPENHOI_", System.StringComparison.Ordinal) ? key : Localise(key);

	private static (CGameState State, CCountry Germany) Game(bool enhanced = true, bool atWar = false)
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1, TotalIc = 100 };
		var poland = new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 };
		var wars = new System.Collections.Generic.List<CWar>();
		if (atWar)
		{
			var war = new CWar("war");
			war.Attackers.Add(Ger);
			war.Defenders.Add(Pol);
			wars.Add(war);
		}
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[] { germany, poland }, wars: wars);
		if (enhanced)
		{
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		}
		return (state, germany);
	}

	private static CFixed15 Share(string fraction) => CFixed15.FromThousandths(CFixedPoint.Parse(fraction));

	/// <summary>The block with its table a row a line, as <see cref="CTooltipTable.Describe()"/> writes it.</summary>
	private static string Block(CGameState state, CCountry country, string share)
	{
		return CTooltipTableText.Describe(CConsumerGoodsCostText.Block(Localise, state, country, Share(share)));
	}

	[Fact]
	public void At_peace_the_demand_the_army_and_the_dissent_modifier_come_to_the_slider_s_need()
	{
		// A quarter at peace; 40 brigades over 100 IC, a quarter of that, by half the neutrality, is 0.050; and a
		// dissent modifier of 0.02. Set at a fifth, a day adds 0.12 to dissent.
		(CGameState state, CCountry germany) = Game();
		germany.Modifier.Set(CProduction.PeaceDemand, CFixedPoint.Parse("0.25"));
		germany.Modifier.Set(CProduction.DissentModifier, CFixedPoint.Parse("0.02"));
		germany.LandBrigadesInService = 40;
		germany.EffectiveNeutrality = CFixedPoint.FromInt(50);
		Assert.Equal(CFixedPoint.FromInt(32), CProduction.Needed(state, germany, EProductionCategory.ConsumerGoods));

		Assert.Equal("\n\nHow the need is worked out\n"
			+ "H0||§WOf IC|§WIC\n"
			+ "R0|§WPeace|§W25%|§W25\n"
			+ "R0|§WArmy (40 over 100, 50)|§W+5.0%|§W+5\n"
			+ "R0|§WDissent modifier|§W+2.0%|§W+2\n"
			+ "T0|§WNeed|§Y32%§W|§Y32§W\n"
			+ "R0|§WSet|§W20%|§W20\n"
			+ "T0|§WDissent a day|§R+0.12§W|\n"
			+ "A point under adds a hundredth.",
			Block(state, germany, "0.2"));
	}

	[Fact]
	public void At_war_the_war_figure_alone_counts_and_a_setting_over_the_need_takes_dissent_off()
	{
		(CGameState state, CCountry germany) = Game(atWar: true);
		germany.Modifier.Set(CProduction.PeaceDemand, CFixedPoint.Parse("0.25"));
		germany.Modifier.Set(CProduction.WarDemand, CFixedPoint.Parse("0.15"));
		germany.LandBrigadesInService = 40;
		germany.EffectiveNeutrality = CFixedPoint.FromInt(50);

		string text = Block(state, germany, "0.2");
		Assert.Contains("\nR0|§WWar|§W15%|§W15\nT0|§WNeed|§Y15%§W|§Y15§W\n", text);
		Assert.DoesNotContain("Army", text);
		Assert.Contains("\nT0|§WDissent a day|§G-0.05§W|\n", text);
	}

	[Fact]
	public void A_demand_under_a_hundredth_is_held_there()
	{
		(CGameState state, CCountry germany) = Game();
		germany.Modifier.Set(CProduction.PeaceDemand, CFixedPoint.Parse("-0.05"));

		Assert.Contains("\nR0|§WPeace|§W-5%|§W-5\nR0|§WArmy (0 over 100, 0)|§W+0.0%|§W+0\nR0|§WLeast|§W1%|§W1\n"
			+ "T0|§WNeed|§Y1%§W|§Y1§W\nR0|§WSet|§W1%|§W1\nT0|§WDissent a day|§Y0§W|\n", Block(state, germany, "0.01"));
	}

	[Fact]
	public void A_game_that_is_not_enhanced_or_a_mod_without_the_keys_sees_the_original_s_tooltip()
	{
		(CGameState plain, CCountry germany) = Game(enhanced: false);
		Assert.Equal("", CConsumerGoodsCostText.Block(Localise, plain, germany, Share("0.2")));

		(CGameState state, CCountry other) = Game();
		Assert.Equal("", CConsumerGoodsCostText.Block(Bare, state, other, Share("0.2")));
		Assert.DoesNotContain(CTooltipTable.Start,
			CShareTooltips.Production(Bare, state, other, EProductionCategory.ConsumerGoods, Share("0.2")));
		Assert.Contains(CTooltipTable.Start,
			CShareTooltips.Production(Localise, state, other, EProductionCategory.ConsumerGoods, Share("0.2")));
	}
}
