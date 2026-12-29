using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Interface.Tooltips.Tables;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// How a build queue line's cost and days were come to, which an enhanced game adds to its tooltip, against
/// <c>docs/mechanics/productionscreen.md</c>, section 8, and <c>buildqueue.md</c>, section 2.
/// </summary>
public class ProductionCostTextTests
{
	private static readonly CCountryTag Ger = new("GER");
	private const string Cruisers = "cruiser_practical";

	private static string Localise(string key) => key switch
	{
		"OPENHOI_PRODUCTION_COST_HEAD" => "How it is priced",
		"OPENHOI_PRODUCTION_COST_IC" => "IC",
		"OPENHOI_PRODUCTION_COST_DAYS" => "Days",
		"OPENHOI_PRODUCTION_COST_BASE" => "Base",
		"OPENHOI_PRODUCTION_COST_LEVELS" => "Equipment ($LEVELS$ levels)",
		"OPENHOI_PRODUCTION_COST_TYPE" => "Technology",
		"OPENHOI_PRODUCTION_COST_PRACTICAL" => "$NAME$ ($VALUE$)",
		"OPENHOI_PRODUCTION_COST_EFFICIENCY" => "Efficiency",
		"OPENHOI_PRODUCTION_COST_EFFICIENCY_TECH" => "Efficiency technology",
		"OPENHOI_PRODUCTION_COST_CAP" => "Cap",
		"OPENHOI_PRODUCTION_COST_TRAINING" => "Training",
		"OPENHOI_PRODUCTION_COST_SUM" => "Together",
		"OPENHOI_PRODUCTION_COST_SPEED" => "Speed",
		"OPENHOI_PRODUCTION_COST_LEAST" => "Least",
		"OPENHOI_PRODUCTION_COST_RESERVES" => "Reserves",
		"OPENHOI_PRODUCTION_COST_BRIGADE" => "Comes to",
		"OPENHOI_PRODUCTION_COST_UNIT" => "Unit",
		"OPENHOI_PRODUCTION_COST_SEVERAL" => "Slowest brigade's days.",
		"OPENHOI_PRODUCTION_COST_TOTAL" => "$IC$ IC in all",
		"OPENHOI_PRODUCTION_COST_STALE" => "Line holds $IC$ IC, $DAYS$ days",
		"OPENHOI_PRODUCTION_COST_FIXED" => "Fixed at $IC$ IC, $DAYS$ days",
		"OPENHOI_PRODUCTION_COST_ONCE" => "Ordered at $IC$ IC, $DAYS$ days",
		"OPENHOI_PRODUCTION_COST_CREDIT" => "Less the old ($COST$, $TIME$)",
		"OPENHOI_PRODUCTION_COST_CHANGE" => "The change",
		"construction_practical" => "Construction Practical",
		"PEN_FULL_SPEED" => "This production is going ahead at full speed.",
		"cruiser_practical" => "Cruiser Practical",
		"infantry_brigade" => "Infantry",
		"artillery_brigade" => "Artillery",
		_ => key,
	};

	/// <summary>A localisation without the block's keys: a mod that gives none.</summary>
	private static string Bare(string key) => key.StartsWith("OPENHOI_", System.StringComparison.Ordinal) ? key : Localise(key);

	private static CSubUnitType Type(string key, EUnitBranch branch, string cost, string days, string practical = "")
	{
		var type = new CSubUnitType(key, branch) { OnCompletion = practical };
		type.Stats.Values.Set(CSubUnitStats.BuildCostIc, CFixedPoint.Parse(cost));
		type.Stats.Values.Set(CSubUnitStats.BuildTime, CFixedPoint.Parse(days));
		return type;
	}

	private static CSubUnitType HeavyCruiser()
	{
		CSubUnitType type = Type("heavy_cruiser", EUnitBranch.Naval, "6", "280", Cruisers);
		for (int index = 0; index < 7; index++)
		{
			type.Technologies.Add(new CTechnology($"cruiser_technology_{index}", 12, new CModifier("")));
		}
		return type;
	}

	private static (CGameState State, CCountry Germany) Game(bool enhanced = true)
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 };
		germany.Abilities[Cruisers] = CFixedPoint.FromInt(5);
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { germany });
		if (enhanced)
		{
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		}
		return (state, germany);
	}

	/// <summary>The Graf Spee's line as the original's start save has it: twelve levels between seven technologies.</summary>
	private static CConstruction GrafSpee(CCountry country)
	{
		var construction = new CConstruction(country.Tag);
		var order = new CBrigadeOrder(HeavyCruiser()) { Name = "Graf Spee" };
		order.Model.AddRange(new[] { 0, 0, 3, 2, 3, 3, 1 });
		construction.Brigades.Add(order);
		CBuildQueue.Recalculate(country, construction);
		return construction;
	}

	private static CConstruction Line(CCountry country, bool reserve = false, params CSubUnitType[] types)
	{
		var construction = new CConstruction(country.Tag) { IsReserve = reserve };
		foreach (CSubUnitType type in types)
		{
			construction.Brigades.Add(new CBrigadeOrder(type));
		}
		CBuildQueue.Recalculate(country, construction);
		return construction;
	}

	/// <summary>The block with its table a row a line, as <see cref="CTooltipTable.Describe()"/> writes it.</summary>
	private static string Block(CGameState state, CCountry country, CConstruction construction)
	{
		return CTooltipTableText.Describe(CProductionCostText.Block(Localise, state, country, construction));
	}

	[Fact]
	public void The_Graf_Spee_s_line_shows_each_term_its_7_020_IC_and_383_days_come_of()
	{
		// The original's start save: a policy that takes 15% off industrial efficiency, four levels of the technology
		// that gives 2.5% back each, a training law that adds a fifth to the time, and five points of the practical.
		(CGameState state, CCountry germany) = Game();
		germany.Modifier.Set(CBuildCosts.IndustrialEfficiency, CFixedPoint.Parse("-0.15"));
		germany.Technology.Set(CBuildCosts.TechnologyEfficiency, CFixedPoint.Parse("0.1"));
		germany.Modifier.Set(CBuildCosts.RecruitmentTime, CFixedPoint.Parse("0.2"));
		CConstruction line = GrafSpee(germany);
		Assert.Equal(CFixedPoint.Parse("7.020"), line.Cost);
		Assert.Equal(CFixedPoint.FromInt(383), line.Duration);

		Assert.Equal("\n\nHow it is priced\n"
			+ "H0||§WIC|§WDays\n"
			+ "R0|§WBase|§W6|§W280\n"
			+ "R0|§WEquipment (12 levels)|§W+12.0%|§W+12.0%\n"
			+ "R0|§WCruiser Practical (5.00)|§W+0.0%|§W+0.0%\n"
			+ "R0|§WEfficiency|§W+15.0%|§W+15.0%\n"
			+ "R0|§WEfficiency technology|§W-10.0%|§W-10.0%\n"
			+ "R0|§WTraining||§W+20.0%\n"
			+ "R0|§WTogether|§Wx1.17|§Wx1.37\n"
			+ "T0|§WComes to|§Y7.02§W|§Y383§W\n"
			+ "§Y2688.66§W IC in all",
			Block(state, germany, line));
	}

	[Fact]
	public void A_unit_of_several_shows_each_brigade_and_what_the_unit_comes_to()
	{
		(CGameState state, CCountry germany) = Game();
		CConstruction line = Line(germany, false, Type("infantry_brigade", EUnitBranch.Land, "2", "100"),
			Type("artillery_brigade", EUnitBranch.Land, "3", "60"));

		Assert.Equal("\n\nHow it is priced\n"
			+ "H0||§WIC|§WDays\n"
			+ "G0|§WInfantry\n"
			+ "R1|§WBase|§W2|§W100\n"
			+ "R1|§WTogether|§Wx1|§Wx1\n"
			+ "T1|§WComes to|§Y2§W|§Y100§W\n"
			+ "G0|§WArtillery\n"
			+ "R1|§WBase|§W3|§W60\n"
			+ "R1|§WTogether|§Wx1|§Wx1\n"
			+ "T1|§WComes to|§Y3§W|§Y60§W\n"
			+ "T0|§WUnit|§Y3.8§W|§Y100§W\n"
			+ "Slowest brigade's days.\n"
			+ "§Y380§W IC in all",
			Block(state, germany, line));
	}

	[Fact]
	public void The_most_discount_gives_back_what_is_over_it_and_the_days_never_come_under_a_twentieth()
	{
		(CGameState state, CCountry germany) = Game();
		germany.Modifier.Set(CBuildCosts.IndustrialEfficiency, CFixedPoint.One);
		CConstruction line = Line(germany, false, Type("infantry_brigade", EUnitBranch.Land, "2", "100"));

		string text = Block(state, germany, line);
		Assert.Contains("\nR0|§WEfficiency|§W-100.0%|§W-100.0%\nR0|§WCap|§W+1.0%|§W+1.0%\nR0|§WTogether|§Wx0.01|§Wx0.01\n"
			+ "R0|§WLeast||§Wx0.05\nT0|§WComes to|§Y0.02§W|§Y5§W\n", text);
		Assert.Equal(CFixedPoint.Parse("0.02"), line.Cost);
		Assert.Equal(CFixedPoint.FromInt(5), line.Duration);
	}

	[Fact]
	public void Reserves_and_the_build_speed_each_multiply_their_own_column()
	{
		(CGameState state, CCountry germany) = Game();
		germany.Modifier.Set(CUnits.ReservesPenaltySize, CFixedPoint.Parse("-0.75"));
		germany.Modifier.Set("land_build_speed", CFixedPoint.Parse("-0.1"));
		CConstruction line = Line(germany, true, Type("infantry_brigade", EUnitBranch.Land, "2", "100"));

		Assert.Contains("\nR0|§WTogether|§Wx1|§Wx1\nR0|§WSpeed||§Wx0.9\nR0|§WReserves|§Wx0.25|\nT0|§WComes to|§Y0.5§W|§Y90§W\n",
			Block(state, germany, line));
	}

	[Fact]
	public void A_line_priced_on_figures_that_have_changed_since_says_what_it_still_holds()
	{
		(CGameState state, CCountry germany) = Game();
		CConstruction line = Line(germany, false, Type("infantry_brigade", EUnitBranch.Land, "2", "100"));
		Assert.DoesNotContain("Line holds", Block(state, germany, line));

		// A law brought in since the line was last priced: the line keeps its figures until something prices it again.
		germany.Modifier.Set(CBuildCosts.RecruitmentTime, CFixedPoint.Parse("0.2"));
		Assert.EndsWith("§Y240§W IC in all\nLine holds §Y2§W IC, §Y100§W days", Block(state, germany, line));
	}

	[Fact]
	public void Nothing_is_added_outside_an_enhanced_game_or_without_the_keys()
	{
		(CGameState state, CCountry germany) = Game();
		CConstruction line = Line(germany, false, Type("infantry_brigade", EUnitBranch.Land, "2", "100"));
		Assert.NotEqual("", CProductionCostText.Block(Localise, state, germany, line));
		Assert.Equal("", CProductionCostText.Block(Bare, state, germany, line));
		Assert.Equal("", CProductionCostText.Block(Localise, state, germany, new CConstruction(Ger)));

		(CGameState normal, CCountry german) = Game(enhanced: false);
		Assert.Equal("", CProductionCostText.Block(Localise, normal, german, line));
	}

	[Fact]
	public void Without_Alt_the_working_is_one_line_saying_to_hold_it()
	{
		(CGameState state, CCountry germany) = Game();
		CConstruction line = Line(germany, false, Type("infantry_brigade", EUnitBranch.Land, "2", "100"));
		string Hold(string key) => key == CProductionCostText.HoldAltKey ? "§GHold Alt for the breakdown§W" : Localise(key);

		Assert.Equal("\n\n§GHold Alt for the breakdown§W", CProductionCostText.Block(Hold, state, germany, line, detailed: false));
		Assert.Equal(CProductionCostText.Block(Localise, state, germany, line),
			CProductionCostText.Block(Hold, state, germany, line, detailed: true));
		// A localisation without the line keeps the working whole, Alt or not.
		Assert.Equal(CProductionCostText.Block(Localise, state, germany, line),
			CProductionCostText.Block(Localise, state, germany, line, detailed: false));
		// And the line follows the block: nothing outside an enhanced game.
		(CGameState normal, CCountry german) = Game(enhanced: false);
		Assert.Equal("", CProductionCostText.Block(Hold, normal, german, line, detailed: false));

		// The queue's tooltip asks as it is drawn.
		bool alt = false;
		string Tip() => CProductionTooltips.QueueLine(Hold, line, "ic_cost", state: state, queue: germany, detailed: () => alt).Text;
		Assert.EndsWith("\n\n§GHold Alt for the breakdown§W", Tip());
		alt = true;
		Assert.Contains("How it is priced", Tip());
	}

	[Fact]
	public void A_building_s_line_shows_its_own_figures_and_the_discount_in_its_category()
	{
		(CGameState state, CCountry germany) = Game();
		germany.Abilities["construction_practical"] = CFixedPoint.Parse("5.5");
		germany.Modifier.Set(CBuildCosts.IndustrialEfficiency, CFixedPoint.Parse("-0.15"));
		var industry = new CBuilding(0, "industry", 10, "", CFixedPoint.One)
		{
			Cost = CFixedPoint.Parse("2.5"), Time = CFixedPoint.FromInt(360), OnCompletion = "construction_practical",
		};
		var line = new CConstruction(Ger) { Building = industry };
		CBuildQueue.Recalculate(germany, line);
		Assert.Equal(CFixedPoint.Parse("2.812"), line.Cost);           // 2.5 x 1.125, cut to thousandths
		Assert.Equal(CFixedPoint.FromInt(405), line.Duration);

		Assert.Equal("\n\nHow it is priced\n"
			+ "H0||§WIC|§WDays\n"
			+ "R0|§WBase|§W2.5|§W360\n"
			+ "R0|§WConstruction Practical (5.50)|§W-2.5%|§W-2.5%\n"
			+ "R0|§WEfficiency|§W+15.0%|§W+15.0%\n"
			+ "R0|§WTogether|§Wx1.125|§Wx1.125\n"
			+ "T0|§WComes to|§Y2.812§W|§Y405§W\n"
			+ "§Y1138.86§W IC in all",
			Block(state, germany, line));
	}

	[Fact]
	public void A_convoy_s_line_shows_its_defines_and_technology_and_that_it_was_priced_once()
	{
		(CGameState state, CCountry germany) = Game();
		state.Defines.Set(CConvoyLines.Section, CConvoyLines.ConvoyCostDefine, CFixedPoint.FromInt(2));
		state.Defines.Set(CConvoyLines.Section, CConvoyLines.ConvoyTimeDefine, CFixedPoint.FromInt(100));
		germany.Technology.Set(CConvoyLines.ConvoyTimeEffect, CFixedPoint.Parse("-0.255"));
		CConstruction line = CConvoyLines.NewLine(state, germany, escorts: false, 2);

		Assert.Equal("\n\nHow it is priced\n"
			+ "H0||§WIC|§WDays\n"
			+ "R0|§WBase|§W2|§W100\n"
			+ "R0|§WTechnology|§W+0.0%|§W-25.5%\n"
			+ "R0|§WTogether|§Wx1|§Wx0.745\n"
			+ "T0|§WComes to|§Y2§W|§Y74§W\n"
			+ "§Y148§W IC in all",
			Block(state, germany, line));

		// A technology since: the line keeps the price it was ordered at, and says so.
		germany.Technology.Set(CConvoyLines.ConvoyTimeEffect, CFixedPoint.Parse("-0.5"));
		Assert.EndsWith("\nOrdered at §Y2§W IC, §Y74§W days", Block(state, germany, line));

		// Nothing is ever less than a hundredth.
		germany.Technology.Set(CConvoyLines.ConvoyCostEffect, CFixedPoint.FromInt(-1));
		Assert.Contains("\nR0|§WLeast|§W0.01|\nT0|§WComes to|§Y0.01§W|§Y50§W\n", Block(state, germany, line));
	}

	[Fact]
	public void A_change_of_type_shows_both_brigades_at_the_new_one_s_levels_and_what_is_taken_off_for_the_old()
	{
		(CGameState state, CCountry germany) = Game();
		var line = new CConstruction(Ger);
		line.Brigades.Add(new CBrigadeOrder(Type("artillery_brigade", EUnitBranch.Land, "3", "120"))
		{
			// Half its strength, and Their Finest Hour's defines: 0.4 of the IC, 0.9 of the days, 0.7 of the practical.
			Upgrade = new CBrigadeUpgradeOrder(Type("infantry_brigade", EUnitBranch.Land, "2", "100"), 500,
				CFixedPoint.Parse("0.4"), CFixedPoint.Parse("0.9"), CFixedPoint.Parse("0.7")),
		});
		CBuildQueue.Recalculate(germany, line);
		Assert.Equal(CFixedPoint.Parse("2.6"), line.Cost);              // 3 - 0.4 x 0.5 x 2
		Assert.Equal(CFixedPoint.FromInt(30), line.Duration);           // 120 - 0.9 x 100

		Assert.Equal("\n\nHow it is priced\n"
			+ "H0||§WIC|§WDays\n"
			+ "G0|§WArtillery\n"
			+ "R1|§WBase|§W3|§W120\n"
			+ "R1|§WTogether|§Wx1|§Wx1\n"
			+ "T1|§WComes to|§Y3§W|§Y120§W\n"
			+ "G0|§WInfantry\n"
			+ "R1|§WBase|§W2|§W100\n"
			+ "R1|§WTogether|§Wx1|§Wx1\n"
			+ "T1|§WComes to|§Y2§W|§Y100§W\n"
			+ "R0|§WLess the old (20%, 90%)|§W-0.4|§W-90\n"
			+ "T0|§WThe change|§Y2.6§W|§Y30§W\n"
			+ "§Y78§W IC in all",
			Block(state, germany, line));
	}

	[Fact]
	public void The_queue_line_s_tooltip_has_the_block_under_its_speed_where_it_is_given_the_game()
	{
		(CGameState state, CCountry germany) = Game();
		CConstruction line = Line(germany, false, Type("infantry_brigade", EUnitBranch.Land, "2", "100"));

		Assert.Equal("This production is going ahead at full speed.", CProductionTooltips.QueueLine(Localise, line, "ic_cost").Text);
		string text = CProductionTooltips.QueueLine(Localise, line, "ic_cost", state: state, queue: germany).Text;
		Assert.StartsWith("This production is going ahead at full speed.\n\nHow it is priced\n", text);
		// The buttons say what they did.
		Assert.Equal("PEN_PRIO", CProductionTooltips.QueueLine(Localise, line, "prio", state: state, queue: germany).Text);
	}

	[Fact]
	public void A_price_the_file_fixed_is_said_under_the_table_and_the_total_is_of_it()
	{
		(CGameState state, CCountry germany) = Game();
		CConstruction line = Line(germany, false, Type("infantry_brigade", EUnitBranch.Land, "2", "100"));
		line.FixedCost = CFixedPoint.Parse("0.5");
		line.FixedDuration = CFixedPoint.FromInt(300);
		CBuildQueue.Recalculate(germany, line);

		string block = Block(state, germany, line);

		Assert.EndsWith("Fixed at §Y0.5§W IC, §Y300§W days\n§Y150§W IC in all", block);
		Assert.DoesNotContain("Line holds", block);
	}
}
