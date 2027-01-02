using System.Collections.Generic;
using OpenHOI3.Content.Script;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// What a technology's tooltip says of its <c>allow</c> block and of what its levels do,
/// against <c>docs/mechanics/technologyscreen.md</c>, section 9, with Their Finest Hour's
/// own strings where the test needs their shape.
/// </summary>
public class TechnologyTextTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static readonly Dictionary<string, string> Texts = new()
	{
		["TECHNOLOGY_HIGHER_THAN"] = " at least ",
		["TECHNOLOGY_LOWER_THAN"] = " lower than ",
		["HAVE_MORE_PORTS_THAN"] = "Number of home ports at least ",
		["HAVE_LESS_PORTS_THAN"] = "Have less home ports than ",
		["AND_TRIGGER_STARTS"] = "All of the below",
		["OR_TRIGGER_STARTS"] = "One of the following must be true",
		["ANY_PROVINCE_STARTS"] = "Any owned province",
		["HAVE_A_X_INY"] = "Have a $X$ in $Y$",
		["DONT_HAVE_A_X_INY"] = "Do NOT have a $X$ in $Y$",
		["infantry_activation"] = "Infantry Activation",
		["smallarms_technology"] = "Small Arms",
		["infantry_folder"] = "Infantry",
		["nuclear_reactor"] = "Nuclear Reactor",
		["ENABLE_UNIT_TECH"] = "Allow construction of",
		["ENABLE_BUILDING_TECH"] = "Allow construction of",
		["infantry_brigade"] = "Infantry",
		["infantry_brigade_short"] = "Inf",
		["SOFT_ATTACK"] = "Soft Attack",
		["HARD_ATTACK"] = "Hard Attack",
		["BUILD_TIME"] = "Build Time",
		["DAYS"] = "days",
		["FORT_ADJUSTER"] = "Fort",
		["UA_ATTACK"] = "Attack",
		["SUPPLY_THROUGHPUT_TECH"] = "Supply Throughput",
		["SUPPLY_TRANSFER_COST_TECH"] = "Supply Transfer Cost",
		["ATTACK_DELAY_FROM_TECH"] = "Attack Delay",
		["AD_HOURS"] = "hours",
		["MAX_ATTRITION_TECH"] = "Maximum Attrition",
		["ALLOW_ESCORTS_TECH"] = "Allows construction of convoy escorts",
		["tactic_assault"] = "Assault",
		["ORDER_CONVOY_RAID"] = "Convoy Raid",
		["ORD_EFF"] = " Efficiency",
		["ORD_RED"] = " Organisation Penalty",
		["naval_engineering"] = "Naval Engineering",
		["DECAY"] = "Decay",
	};

	private static string Localise(string key) => Texts.GetValueOrDefault(key, key);

	private static CTechnology Technology(string name) =>
		new(name, 10, new CModifier(name)) { Folder = "infantry_folder", StartYear = 1936, FirstOffset = 1937, AdditionalOffset = 2 };

	private static (CGameState State, CCountry Germany) State(CTechnology[] technologies, CBuilding[]? buildings = null,
		CSubUnitType[]? types = null)
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 };
		var provinces = new[]
		{
			new CProvince(0, "", isSea: false),
			new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
		};
		var typeTable = new Dictionary<string, CSubUnitType>();
		foreach (CSubUnitType type in types ?? System.Array.Empty<CSubUnitType>())
		{
			typeTable[type.Key] = type;
		}
		var state = new CGameState(new CDate(1936, 1, 1), provinces, new[] { germany }, buildings: buildings,
			technologies: technologies, technologyCategories: new[] { new CTechnologyCategory("naval_engineering", true) })
		{
			SubUnitTypes = typeTable,
			Tactics = new[] { new CCombatTactic("tactic_assault", 1) },
			Terrains = new[] { new CTerrain("forest", false, default) },
		};
		return (state, germany);
	}

	/// <summary>
	/// Why the technology <c>target</c> may not be researched, its <c>allow</c> block read out of a technology file
	/// by the reader the game uses; nothing in it may be a problem.
	/// </summary>
	private static string WhyNot(CGameState state, CCountry country, string allow)
	{
		var names = new CScriptNames { ProvinceCount = state.Provinces.Count };
		names.AddCountry(Ger);
		foreach (string technology in state.Technologies.Keys)
		{
			names.Add(EScriptName.Technology, technology);
		}
		foreach (CBuilding building in state.Buildings)
		{
			names.Add(EScriptName.Building, building.Key);
		}
		var context = new CScriptContext(names);
		CTechnologyAllowReader.ReadText("target = { difficulty = 3 allow = { " + allow + " } }", state, context,
			new HashSet<string>());
		Assert.Empty(context.Problems.All);
		return CTechnologyTooltips.WhyNot(Localise, state, country, state.Technologies["target"]);
	}

	// ---- the allow block

	[Fact]
	public void At_the_top_each_condition_is_a_line_with_its_asterisk_and_no_header()
	{
		(CGameState state, CCountry germany) = State(new[]
			{ Technology("target"), Technology("infantry_activation"), Technology("smallarms_technology") });
		germany.TechnologyLevels["infantry_activation"] = 1;

		Assert.Equal(
			"(§G*§W)§YInfantry Activation (Infantry)§W at least §Y1§W\n"
			+ "(§R*§W)§YSmall Arms (Infantry)§W at least §Y3§W\n",
			WhyNot(state, germany, "infantry_activation = 1 smallarms_technology = 3"));
	}

	[Fact]
	public void A_group_inside_a_group_is_indented_a_level_deeper_than_its_header()
	{
		(CGameState state, CCountry germany) = State(new[]
			{ Technology("target"), Technology("infantry_activation"), Technology("smallarms_technology") });
		germany.TechnologyLevels["infantry_activation"] = 1;

		Assert.Equal(
			"(§G*§W)One of the following must be true:\n"
			+ "   (§G*§W)§YInfantry Activation (Infantry)§W at least §Y1§W\n"
			+ "   (§R*§W)All of the below:\n"
			+ "      (§R*§W)§YSmall Arms (Infantry)§W at least §Y3§W\n"
			+ "      (§R*§W)§YInfantry Activation (Infantry)§W at least §Y2§W\n",
			WhyNot(state, germany,
				"OR = { infantry_activation = 1 AND = { smallarms_technology = 3 infantry_activation = 2 } }"));
	}

	[Fact]
	public void A_none_of_says_the_opposite_green_where_it_does_not_hold_and_sits_on_its_parents_line()
	{
		(CGameState state, CCountry germany) = State(new[]
			{ Technology("target"), Technology("infantry_activation"), Technology("smallarms_technology") });
		germany.TechnologyLevels["smallarms_technology"] = 4;

		Assert.Equal(
			"(§G*§W)§YInfantry Activation (Infantry)§W lower than §Y1§W\n"
			+ "(§R*§W)One of the following must be true:\n"
			+ "   (§R*§W)§YInfantry Activation (Infantry)§W at least §Y2§W\n"
			+ "   (§R*§W)§YSmall Arms (Infantry)§W lower than §Y3§W\n",
			WhyNot(state, germany,
				"NOT = { infantry_activation = 1 } OR = { infantry_activation = 2 NOT = { smallarms_technology = 3 } }"));
	}

	[Fact]
	public void Any_owned_province_names_the_country_and_its_building_has_no_asterisk()
	{
		var reactor = new CBuilding(0, "nuclear_reactor", 10, "", default);
		(CGameState state, CCountry germany) = State(new[] { Technology("target") }, new[] { reactor });

		Assert.Equal(
			"(§R*§W)Any owned province (Germany):\n"
			+ "   Have a §YNuclear Reactor§W in §Y§W\n"
			+ "(§R*§W)Number of home ports at least §Y1§W\n",
			WhyNot(state, germany, "any_owned_province = { has_building = nuclear_reactor } num_of_ports = 1"));
	}

	[Fact]
	public void A_condition_the_base_game_never_puts_in_an_allow_block_says_itself_as_anywhere_else()
	{
		// BlackICE's technologies ask the year, wars and flags; the original reads the whole language.
		(CGameState state, CCountry germany) = State(new[] { Technology("target") });
		germany.Flags.Set("rearmament");

		Assert.Equal(
			"(§G*§W)THE_YEAR_IS_AFTER§Y1936§W\n"
			+ "(§R*§W)ATWAR\n"
			+ "(§G*§W)HAVE_COUNTRY_FLAG'§Yrearmament§W'\n",
			WhyNot(state, germany, "year = 1936 war = yes has_country_flag = rearmament"));
	}

	// ---- what levels do

	[Fact]
	public void The_first_level_says_what_it_allows_and_a_unit_types_figures_go_on_one_line_under_its_name()
	{
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CTechnology technology = new("infantry_activation", 1, new CModifier("infantry_activation"))
		{
			ActivatesUnits = new[] { "infantry_brigade" }, ActivatesBuilding = "nuclear_reactor",
		};
		var effect = new CSubUnitStats();
		effect.Values.Set("soft_attack", CFixedPoint.Parse("0.5"));
		effect.Values.Set("hard_attack", CFixedPoint.Parse("-0.2"));
		effect.Values.Set("build_time", CFixedPoint.FromInt(-5));
		var fort = new CModifier();
		fort.Set("attack", CFixedPoint.Parse("0.1"));
		effect.Adjusters["fort"] = fort;
		var river = new CModifier();
		river.Set("attack", CFixedPoint.Parse("0.05"));
		effect.Adjusters["river"] = river;
		technology.UnitEffects["infantry_brigade"] = effect;
		var reactor = new CBuilding(0, "nuclear_reactor", 10, "", default);
		(CGameState state, CCountry germany) = State(new[] { technology }, new[] { reactor }, new[] { infantry });

		// The figures a level in under the type's name, a second adjuster's line as well.
		Assert.Equal(
			"Allow construction of §YInfantry§W\n"
			+ "Allow construction of §YNuclear Reactor§W\n"
			+ "Inf:\n   Build Time §G-5§W days, Soft Attack §G+0.50§W , Hard Attack §R-0.20§W , Fort: Attack §G+10.0%§W\n"
			+ "   RIVER_ADJUSTER: Attack §G+5.0%§W\n",
			CTechnologyEffectsText.For(Localise, state, germany, technology, 1));
	}

	[Fact]
	public void As_rows_units_with_the_same_figures_share_one_by_their_whole_names_and_the_country_has_its_own()
	{
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		var militia = new CSubUnitType("militia_brigade", EUnitBranch.Land);
		CTechnology technology = new("infantry_activation", 1, new CModifier("infantry_activation"))
		{
			ActivatesUnits = new[] { "infantry_brigade" },
		};
		technology.EffectPerLevel.Set("supply_throughput", CFixedPoint.Parse("0.05"));
		foreach (string unit in new[] { "infantry_brigade", "militia_brigade" })
		{
			var effect = new CSubUnitStats();
			effect.Values.Set("soft_attack", CFixedPoint.Parse("0.5"));
			effect.Values.Set("hard_attack", CFixedPoint.Parse("-0.2"));
			technology.UnitEffects[unit] = effect;
		}
		(CGameState state, CCountry germany) = State(new[] { technology }, null, new[] { infantry, militia });

		Assert.Equal(new[]
			{
				("", "Allow construction of §YInfantry§W"),
				("Infantry, militia_brigade", "Soft Attack §G+0.50§W, Hard Attack §R-0.20§W"),
				("", "Supply Throughput: §G+5.00%§W"),
			},
			CTechnologyEffectsText.Rows(Localise, state, germany, technology, 1));
	}

	[Fact]
	public void The_technologies_asked_for_are_listed_once_at_the_highest_level_without_those_of_a_none_of()
	{
		(CGameState state, CCountry germany) = State(new[]
			{ Technology("target"), Technology("infantry_activation"), Technology("smallarms_technology"), Technology("logistics") });
		germany.TechnologyLevels["infantry_activation"] = 1;
		WhyNot(state, germany, "infantry_activation = 1 AND = { infantry_activation = 2 } year = 1936 "
			+ "OR = { smallarms_technology = 3 year = 1940 } NOT = { logistics = 1 }");

		List<CTechnologyNeed> needs = CTechnologyNeed.Of(state, germany, state.Technologies["target"]);

		Assert.Equal(new[] { ("infantry_activation", "1/2", false, false), ("smallarms_technology", "0/3", false, true) },
			needs.ConvertAll(need => (need.Technology.Name, need.Figure, need.IsMet, need.OneOf)));
	}

	[Fact]
	public void A_skill_says_what_raises_it_and_what_it_helps_and_nothing_where_the_mod_has_no_words()
	{
		CTechnology raises = new("infantry_activation", 1, new CModifier("a")) { Folder = "infantry_folder", OnCompletion = "naval_engineering" };
		CTechnology helped = new("smallarms_technology", 1, new CModifier("b"))
			{ Folder = "infantry_folder", ResearchBonusFrom = new[] { ("naval_engineering", CFixedPoint.One) } };
		(CGameState state, CCountry _) = State(new[] { raises, helped }, null,
			new[] { new CSubUnitType("infantry_brigade", EUnitBranch.Land) { OnCompletion = "naval_engineering" } });
		var words = new Dictionary<string, string>(Texts)
		{
			[CSkillGrowthText.HeadKey] = "Grows", [CSkillGrowthText.ResearchKey] = "by $LIST$", [CSkillGrowthText.BuildKey] = "building $LIST$",
			[CSkillGrowthText.HelpsKey] = "helps $COUNT$", [CSkillGrowthText.FadesKey] = "fades",
		};
		var category = new CTechnologyCategory("naval_engineering", true);

		Assert.Equal("Grows\nby Infantry Activation\nbuilding Infantry\nhelps 1\nfades",
			CSkillGrowthText.For(key => words.GetValueOrDefault(key), state, category));
		Assert.Equal("", CSkillGrowthText.For(key => Texts.GetValueOrDefault(key), state, category));
	}

	[Theory]
	[InlineData("tank", "Tank Optics|Light Tank|Heavy Antitank Gun")]
	[InlineData("light TANK", "Light Tank")]
	[InlineData("armour", "Light Tank")]
	[InlineData("  ", "")]
	[InlineData("ship", "")]
	public void A_search_finds_every_word_in_the_name_or_the_folder_the_names_that_begin_with_it_first(string typed, string found)
	{
		var names = new[] { ("Light Tank", "Armour"), ("Heavy Antitank Gun", "Guns"), ("Tank Optics", "Guns") };

		Assert.Equal(found, string.Join("|", CTechnologySearch.Find(names, typed, 9).ConvertAll(place => names[place].Item1)));
	}

	[Fact]
	public void Later_levels_allow_nothing_and_every_figure_is_times_the_levels()
	{
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		var technology = new CTechnology("smallarms_technology", 10, new CModifier("smallarms_technology"))
		{
			ActivatesUnits = new[] { "infantry_brigade" },
		};
		var effect = new CSubUnitStats();
		effect.Values.Set("soft_attack", CFixedPoint.Parse("0.5"));
		technology.UnitEffects["infantry_brigade"] = effect;
		(CGameState state, CCountry germany) = State(new[] { technology }, null, new[] { infantry });

		Assert.Equal("Inf:\n   Soft Attack §G+1.50§W\n", CTechnologyEffectsText.For(Localise, state, germany, technology, 3));
	}

	[Fact]
	public void The_countrys_figures_have_each_its_own_colour_scale_and_ending()
	{
		CTechnology technology = Technology("logistics");
		CModifier effect = technology.EffectPerLevel;
		effect.Set("supply_throughput", CFixedPoint.Parse("0.05"));
		effect.Set("supply_transfer_cost", CFixedPoint.Parse("-0.015"));
		effect.Set("attack_delay", CFixedPoint.FromInt(2));
		effect.Set("maximum_attrition", CFixedPoint.Parse("0.1"));
		effect.Set(CTechnology.AllowEscorts, CFixedPoint.One);
		effect.Set("tactic_assault", CFixedPoint.FromInt(-100));
		technology.MissionEfficiency["convoy_raid"] = CFixedPoint.Parse("0.1");
		technology.MissionReduction["convoy_raid"] = CFixedPoint.Parse("-0.1");
		(CGameState state, CCountry _) = State(new[] { technology });

		Assert.Equal(
			"Attack Delay: §G4 hours§W\n"
			+ "Supply Transfer Cost: §G-0.03§W\n"
			+ "Supply Throughput: §G+10.00%§W\n"
			+ "Allows construction of convoy escorts§W\n"
			+ "Maximum Attrition: §R+20.00%§W\n"
			+ "Assault: §G+-200%§!\n"
			+ "Convoy Raid Efficiency §G+20.0%§!\n"
			+ "Convoy Raid Organisation Penalty §G-20.0%§!\n",
			CTechnologyEffectsText.CountryFigures(Localise, state, technology, 2));
	}

	[Fact]
	public void Decay_comes_last_after_a_line_break()
	{
		CTechnology technology = new("naval_theory", 1, new CModifier("naval_theory"))
		{
			Decay = new[] { ("naval_engineering", CFixedPoint.Parse("-0.1")) },
		};
		technology.EffectPerLevel.Set("supply_throughput", CFixedPoint.Parse("0.05"));
		(CGameState state, CCountry _) = State(new[] { technology });

		Assert.Equal(
			"Supply Throughput: §G+5.00%§W\n\nNaval Engineering Decay: §G-10.0%§W\n",
			CTechnologyEffectsText.CountryFigures(Localise, state, technology, 1));
	}
}
