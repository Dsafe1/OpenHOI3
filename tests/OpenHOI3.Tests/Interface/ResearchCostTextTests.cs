using System.Linq;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Interface.Tooltips.Tables;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// How a research queue line's cost and days were come to, which an enhanced game adds to its tooltip, against
/// <c>docs/mechanics/technologyscreen.md</c>, section 9, and <c>research.md</c>, sections 2 and 3.
/// </summary>
public class ResearchCostTextTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static string Localise(string key) => key switch
	{
		"OPENHOI_RESEARCH_COST_HEAD" => "How it is priced",
		"OPENHOI_RESEARCH_COST_BASE" => "Base (difficulty $DIFFICULTY$)",
		"OPENHOI_RESEARCH_COST_ABILITY" => "$NAME$ ($VALUE$, $WEIGHT$)",
		"OPENHOI_RESEARCH_COST_NUCLEAR" => "Nuclear",
		"OPENHOI_RESEARCH_COST_CAP" => "Cap",
		"OPENHOI_RESEARCH_COST_SUM" => "Together",
		"OPENHOI_RESEARCH_COST_COST" => "Cost",
		"OPENHOI_RESEARCH_COST_EFFICIENCY" => "Efficiency",
		"OPENHOI_RESEARCH_COST_LEAST" => "Least",
		"OPENHOI_RESEARCH_COST_EARLY" => "Early ($YEARS$ before $YEAR$)",
		"OPENHOI_RESEARCH_COST_LEADERSHIP" => "Leadership",
		"OPENHOI_RESEARCH_COST_LEFT" => "Left ($PERCENT$)",
		"OPENHOI_RESEARCH_COST_DAYS" => "Days",
		"OPENHOI_RESEARCH_COST_NEWYEAR" => "Fewer after New Year.",
		"TECH_TREE_INFO" => "$NAME$, level $LEVEL$",
		"infantry_theory" => "Infantry Theory",
		"infantry_practical" => "Infantry Practical",
		"smallarms_technology" => "Small Arms",
		_ => key,
	};

	/// <summary>A localisation without the block's keys: a mod that gives none.</summary>
	private static string Bare(string key) => key.StartsWith("OPENHOI_", System.StringComparison.Ordinal) ? key : Localise(key);

	/// <summary>Small Arms as the tests of research's cost have it: difficulty 3, weighed 30 to 70 between infantry's two.</summary>
	private static CTechnology SmallArms(bool nuclear = false) =>
		new("smallarms_technology", 12, new CModifier("smallarms_technology"))
		{
			Difficulty = 3,
			StartYear = 1918,
			FirstOffset = 1938,
			AdditionalOffset = 2,
			IsNuclear = nuclear,
			ResearchBonusFrom = new[]
			{
				("infantry_theory", CFixedPoint.Parse("0.3")), ("infantry_practical", CFixedPoint.Parse("0.7")),
			},
		};

	private static (CGameState State, CCountry Germany) Game(CTechnology technology, bool enhanced = true)
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 };
		germany.Abilities["infantry_theory"] = CFixedPoint.FromInt(10);
		germany.Abilities["infantry_practical"] = CFixedPoint.FromInt(10);
		var defines = new CDefines();
		defines.Set(CResearch.CountrySection, CResearch.YearImpact, CFixedPoint.Parse("1.5"));
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { germany }, technologies: new[] { technology }, defines: defines);
		if (enhanced)
		{
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		}
		return (state, germany);
	}

	/// <summary>The block with its table a row a line, as <see cref="CTooltipTable.Describe()"/> writes it.</summary>
	private static string Block(CGameState state, CCountry country, CTechnology technology, string leadership = "1")
	{
		return CTooltipTableText.Describe(CResearchCostText.Block(Localise, state, country, technology, CFixedPoint.Parse(leadership)));
	}

	[Fact]
	public void Small_Arms_shows_each_term_of_its_126_1_leadership_days_and_the_days_the_queue_gives_it()
	{
		// Level 2 is due in 1938, two years early in 1936: four times as long. Half of it is done.
		CTechnology smallArms = SmallArms();
		(CGameState state, CCountry germany) = Game(smallArms);
		germany.TechnologyLevels[smallArms.Name] = 1;
		germany.ResearchProgress[smallArms.Name] = new CFixed15(CFixed15.Scale / 2);
		germany.Modifier.Set(CResearch.Efficiency, CFixedPoint.Parse("0.1"));
		int days = CResearch.DaysToFinish(state, germany, smallArms, CFixedPoint.One);
		Assert.Equal(231, days);

		Assert.Equal("\n\nHow it is priced\n"
			+ "R0|§WBase (difficulty 3)|§W162.5\n"
			+ "R0|§WInfantry Theory (10.00, 30%)|§W-6.7%\n"
			+ "R0|§WInfantry Practical (10.00, 70%)|§W-15.7%\n"
			+ "R0|§WTogether|§Wx0.776\n"
			+ "T0|§WCost|§Y126.1§W\n"
			+ "R0|§WEfficiency|§W/1.1\n"
			+ "R0|§WEarly (2 before 1938)|§Wx4\n"
			+ "R0|§WLeadership|§W/1\n"
			+ "R0|§WLeft (50%)|§Wx0.5\n"
			+ "T0|§WDays|§Y231§W\n"
			+ "Fewer after New Year.",
			Block(state, germany, smallArms));
	}

	[Fact]
	public void A_country_that_knows_little_pays_more_and_a_level_due_already_has_no_penalty()
	{
		CTechnology smallArms = SmallArms();
		(CGameState state, CCountry germany) = Game(smallArms);
		germany.Abilities["infantry_theory"] = CFixedPoint.Zero;
		germany.Abilities["infantry_practical"] = CFixedPoint.Zero;

		string text = Block(state, germany, smallArms, "0.796");
		Assert.Contains("\nR0|§WInfantry Theory (0.00, 30%)|§W+15.0%\nR0|§WInfantry Practical (0.00, 70%)|§W+35.0%\n"
			+ "R0|§WTogether|§Wx1.5\nT0|§WCost|§Y243.75§W\n", text);
		Assert.Contains("\nR0|§WEfficiency|§W/1\nR0|§WLeadership|§W/0.796\nT0|§WDays|", text);
		Assert.DoesNotContain("Early", text);
		Assert.DoesNotContain("Left", text);
		Assert.DoesNotContain("New Year", text);
	}

	[Fact]
	public void The_bonus_is_given_back_above_nine_tenths_and_efficiency_never_runs_under_a_tenth()
	{
		CTechnology bomb = SmallArms(nuclear: true);
		(CGameState state, CCountry germany) = Game(bomb);
		germany.Modifier.Set(CResearch.NuclearResearch, CFixedPoint.Parse("0.8"));
		germany.Modifier.Set(CResearch.Efficiency, CFixedPoint.Parse("-5"));

		string text = Block(state, germany, bomb);
		Assert.Contains("\nR0|§WNuclear|§W-80.0%\nR0|§WCap|§W+12.4%\nR0|§WTogether|§Wx0.1\nT0|§WCost|§Y16.25§W\n", text);
		Assert.Contains("\nR0|§WEfficiency|§W/-4\nR0|§WLeast|§W/0.1\n", text);
		Assert.Equal(CFixedPoint.Parse("16.25"), CResearch.Cost(germany, bomb));
	}

	[Fact]
	public void A_project_the_leadership_does_not_reach_has_no_day_as_its_line_has_none()
	{
		CTechnology smallArms = SmallArms();
		(CGameState state, CCountry germany) = Game(smallArms);

		Assert.Contains("\nR0|§WLeadership|§W/0\nT0|§WDays|§Y?§W", Block(state, germany, smallArms, "0"));
	}

	[Fact]
	public void A_game_that_is_not_enhanced_or_a_mod_without_the_keys_sees_the_original_s_tooltip()
	{
		CTechnology smallArms = SmallArms();
		(CGameState plain, CCountry germany) = Game(smallArms, enhanced: false);
		Assert.Equal("", CResearchCostText.Block(Localise, plain, germany, smallArms, CFixedPoint.One));

		(CGameState state, CCountry other) = Game(smallArms);
		Assert.Equal("", CResearchCostText.Block(Bare, state, other, smallArms, CFixedPoint.One));
	}

	[Fact]
	public void The_line_itself_shows_the_block_under_the_original_s_text_and_its_buttons_do_not()
	{
		CTechnology smallArms = SmallArms();
		(CGameState state, CCountry germany) = Game(smallArms);

		string line = CTechnologyTooltips.QueueLine(Localise, germany, smallArms, "name", state, CFixedPoint.One);
		Assert.StartsWith("Small Arms, level 1\n\nHow it is priced\n", line);
		Assert.Equal("PEN_PRIO", CTechnologyTooltips.QueueLine(Localise, germany, smallArms, "tech_prio_up", state, CFixedPoint.One));
		Assert.Equal("Small Arms, level 1", CTechnologyTooltips.QueueLine(Localise, germany, smallArms, "name"));

		// A technology of one level has no words of the original's over it: the block starts the tooltip.
		var radio = new CTechnology("radio", 1, new CModifier("radio")) { Difficulty = 7, StartYear = 1936 };
		string one = CTechnologyTooltips.QueueLine(Localise, germany, radio, "name", state, CFixedPoint.One);
		Assert.StartsWith("How it is priced\n", one);
		Assert.Equal(1, one.Count(character => character == CTooltipTable.Start));
	}
}
