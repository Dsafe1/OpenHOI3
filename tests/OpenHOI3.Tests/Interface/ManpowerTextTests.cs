using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Modifiers;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Script;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Units;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>Manpower on every screen as the top bar has it, where asked for, and the original's otherwise (topbar.md, section 15).</summary>
[Collection(ManpowerTextCollection.Name)]
public sealed class ManpowerTextTests : IDisposable
{
	public void Dispose() => CManpowerText.Short = false;

	/// <summary>A text as the original writes it, and the same text with manpower short.</summary>
	private static void Both(string original, string shortly, Func<string> text)
	{
		CManpowerText.Short = false;
		Assert.Equal(original, text());
		CManpowerText.Short = true;
		Assert.Equal(shortly, text());
		CManpowerText.Short = false;
	}

	private static string Key(string key) => key;

	[Theory]
	[InlineData("2580.123", 0, "2580", "2.58M")]
	[InlineData("47.94", 2, "47.94", "47.9K")]
	[InlineData("7.99", 2, "7.99", "7.99K")]
	[InlineData("0.35", 1, "0.3", "350")]
	[InlineData("0.004", 2, "0.00", "4")]      // four men, which the original writes as none
	[InlineData("0", 2, "0.00", "0")]
	[InlineData("-1.5", 2, "-1.50", "-1.50K")]
	public void A_figure_is_the_originals_or_the_top_bars(string figure, int places, string original, string shortly)
	{
		CFixedPoint manpower = CFixedPoint.Parse(figure);
		Both(original, shortly, () => CManpowerText.Format(manpower, places));
		Assert.Equal(shortly, CTopBarText.ShortManpower(manpower));
	}

	[Fact]
	public void The_top_bars_tooltip_writes_each_figure_of_manpower_and_leaves_the_percentages()
	{
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) }, Array.Empty<CCountry>());
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		var germany = new CCountry { Tag = new CCountryTag("GER"), Name = "Germany", DefinitionFile = "" };
		germany.ReinforcementManpowerNeeded = CFixedPoint.Parse("12.345");
		germany.ReinforcementManpowerUsed = CFixedPoint.Parse("0.5");
		germany.MonthlyManpower = CFixedPoint.FromInt(20);
		germany.MaxManpower = CFixedPoint.FromInt(100);
		germany.Modifier.Set("global_manpower_modifier", CFixedPoint.Parse("0.1"));
		germany.Modifier.Set("peacetime_manpower_rotation", CFixedPoint.Parse("0.025"));
		germany.ManpowerRecord.NeedLand = 12000;
		germany.ManpowerRecord.NeedAir = 300;
		germany.ManpowerRecord.NeedNavy = 45;
		var law = new CModifier("law");
		law.Set("global_manpower", CFixedPoint.FromInt(4));
		law.Set("global_manpower_modifier", CFixedPoint.Parse("0.1"));
		germany.ModifierSources.Add(new CModifierSource(law));
		string Text(string key) => key switch
		{
			"MANPOWER_DETAILS_IRO" => "$NEED$ $USED$: $LAND$/$AIR$/$NAVY$ rot $ROTATION$%",
			"MANPOWER_DETAILS_DRO" => "§Y$MONTHLY$§W §Y$BASE$§W\n",
			_ => key,
		};
		Both("12.3 0.5: 12.0/0.3/0.0 rot 2.5%", "12.3K 500: 12.0K/300/45 rot 2.5%", () => CTopBarTooltips.Manpower(Text, germany, state).Text);
		Both("§Y20.0§W §Y45.455§W\nlaw: §G+4.00§Wlaw: §G+10.0%§W", "§Y20.0K§W §Y45.4K§W\nlaw: §G+4.00K§Wlaw: §G+10.0%§W",
			() => CTopBarTooltips.Manpower(Text, germany, state).Delayed!);
	}

	[Fact]
	public void A_modifier_of_manpower_is_written_short_and_any_other_is_not()
	{
		Both("§G+4.00§W", "§G+4.00K§W", () => CModifierText.Value(CModifierKinds.Of("global_manpower"), CFixedPoint.FromInt(4)));
		Both("§R-0.50§W", "§R-500§W", () => CModifierText.Value(CModifierKinds.Of("local_manpower"), CFixedPoint.Parse("-0.5")));
		Both("§G+25.0%§W", "§G+25.0%§W", () => CModifierText.Value(CModifierKinds.Of("global_manpower_modifier"), CFixedPoint.Parse("0.25")));
		Both("§G+5.00§W", "§G+5.00§W", () => CModifierText.Value(CModifierKinds.Of("ic"), CFixedPoint.FromInt(5)));
	}

	[Fact]
	public void The_builders_write_a_brigades_and_an_orders_manpower()
	{
		var country = new CCountry { Tag = new CCountryTag("GER"), Name = "Germany", DefinitionFile = "" };
		var type = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		type.Stats.Values.Add(CSubUnitStats.BuildCostManpower, CFixedPoint.Parse("3.33"));
		type.Stats.Values.Add(CSubUnitStats.BuildCostIc, CFixedPoint.Parse("1.97"));
		var brigade = new CSubUnit(type);
		string Of(string element) => CBuilderLists.Text(CBuilderLists.Land.Single(column => column.Element == element), country, brigade, 0);
		Both("3.33", "3.33K", () => Of("mp"));
		Both("1.97", "1.97", () => Of("ic"));
		Both("47.94", "47.9K", () => CBuilderText.ManpowerCost(CFixedPoint.Parse("7.99"), 2, 3));
	}

	[Fact]
	public void A_unit_types_figures_write_its_manpower_cost_alone_short()
	{
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) }, Array.Empty<CCountry>());
		var stats = new CSubUnitStats();
		stats.Values.Add(CSubUnitStats.BuildCostManpower, CFixedPoint.Parse("0.5"));
		stats.Values.Add("soft_attack", CFixedPoint.Parse("1.5"));
		Both("BUILD_COST_MP §R+0.50§W  \nSOFT_ATTACK §G+1.50§W  \n", "BUILD_COST_MP §R+500§W  \nSOFT_ATTACK §G+1.50§W  \n",
			() => CTechnologyEffectsText.UnitFigures(Key, state, stats, 1));
	}

	[Theory]
	[InlineData("manpower = 2", "Gain §G§G2.0§W§W", "Gain §G§G2.00K§W§W")]
	[InlineData("manpower = 450", "Gain §G§G450.0§W§W", "Gain §G§G450K§W§W")]
	[InlineData("manpower = -0.3", "Lose §R§R0.3§W§W", "Lose §R§R300§W§W")]
	[InlineData("money = 5", "ADD_MONEY_EFFECT", "ADD_MONEY_EFFECT")]
	public void An_effect_writes_the_manpower_it_gives(string effect, string original, string shortly)
	{
		CGameState state = ScriptWorld.State();
		string Words(string key) => key == "ADD_MANPOWER_EFFECT" ? "Gain §G$VALUE$§W" : key == "REMOVE_MANPOWER_EFFECT" ? "Lose §R$VALUE$§W" : key;
		var words = new CScriptWords(Words, state, ScriptWorld.Ger);
		Both(original, shortly, () => CEffectText.For(words, ScriptWorld.Effects(effect), CEventScope.Start(ScriptWorld.Ger)).TrimEnd('\n'));
	}

	[Fact]
	public void A_condition_writes_the_manpower_it_asks_for()
	{
		var words = new CScriptWords(key => key == "HAVE_MORE_MANPOWER_THAN" ? "at least " : key, ScriptWorld.State(), ScriptWorld.Ger);
		string Says() => CConditionText.For(words, ScriptWorld.Condition("manpower = 100"), CEventScope.Start(ScriptWorld.Ger));
		CManpowerText.Short = false;
		Assert.Contains("100.0", Says(), StringComparison.Ordinal);
		CManpowerText.Short = true;
		Assert.Contains("100K", Says(), StringComparison.Ordinal);
	}

	[Fact]
	public void The_map_modes_legend_writes_manpower_under_its_shades()
	{
		static CCustomMapSource Of(ECustomMapUnit unit) => new()
		{
			Kind = ECustomMapKind.Resources,
			Key = "manpower",
			Label = "",
			Scale = ECustomMapScale.Bands,
			Bands = new long[] { 100, 250, 500, 1000, 1250, 2000, 4000, 8000, 16000, 32000 },
			Unit = unit,
			Value = (_, _) => null,
		};
		CGameState state = ScriptWorld.State();
		string Under(ECustomMapUnit unit, int shade) => CCustomMapLegend.Under(Key, Of(unit), CCustomMapScale.Of(state, Of(unit)), shade);
		Both("0.25", "250", () => Under(ECustomMapUnit.Manpower, 2));
		Both("1.25", "1.25K", () => Under(ECustomMapUnit.Manpower, 5));
		Both("1.25", "1.25", () => Under(ECustomMapUnit.Amount, 5));
	}
}
