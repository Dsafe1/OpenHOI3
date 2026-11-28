using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Messages;
using OpenHOI3.Interface.Messages;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// What <c>TECH_ONCE</c> and <c>TECH_REPEAT</c> say of a level finished, against <c>docs/mechanics/research.md</c>,
/// section 11, with Their Finest Hour's strings.
/// </summary>
public class ResearchMessageTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static string Localise(string key) => key switch
	{
		"ENABLE_TECH" => "Allow research of ",
		"infantry_theory" => "Infantry Theory",
		"agriculture" => "Agriculture",
		"industry_folder" => "Industry",
		"small_arms" => "Small Arms",
		_ => key,
	};

	private static CGameState State(params CTechnology[] technologies)
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 };
		var provinces = new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } };
		return new CGameState(new CDate(1936, 1, 1), provinces, new[] { germany }, technologies: technologies, defines: new CDefines());
	}

	private static CPactMessage Message(string level, string unlocked) =>
		new(CResearchMessages.Once, "", "", Ger, new CCountryTag("---"))
		{
			Told = Ger,
			Values = new[] { ("LEVEL", level), ("TYPE", "small_arms"), ("EFFECT", "small_arms"), (CResearchMessages.Unlocked, unlocked) },
		};

	[Fact]
	public void The_effect_names_what_the_level_allowed_and_its_category_and_turns_the_first_W_to_b()
	{
		var smallArms = new CTechnology("small_arms", 1, new CModifier("small_arms")) { OnCompletion = "infantry_theory" };
		var agriculture = new CTechnology("agriculture", 1, new CModifier("agriculture")) { Folder = "industry_folder" };
		CGameState state = State(smallArms, agriculture);
		CPactMessage message = Message("1", "agriculture");

		Assert.Equal("Small Arms", CMessages.ResearchValue(Localise, state, message, "TYPE", "small_arms"));
		// The colon after "Allow research of " is the original's, and so is the §b: the first §W of the whole text.
		Assert.Equal("\nAllow research of : §YAgriculture§b (Industry)\nInfantry Theory: §Y+1§W",
			CMessages.ResearchValue(Localise, state, message, "EFFECT", "small_arms"));
	}

	[Fact]
	public void A_technology_teaching_no_category_still_has_the_null_categorys_line()
	{
		CGameState state = State(new CTechnology("small_arms", 1, new CModifier("small_arms")));
		Assert.Equal("\nnocategory: §Y+1§b", CMessages.ResearchValue(Localise, state, Message("1", ""), "EFFECT", "small_arms"));
	}

	[Fact]
	public void The_list_of_what_was_allowed_is_no_variable_of_the_message()
	{
		var smallArms = new CTechnology("small_arms", 1, new CModifier("small_arms")) { OnCompletion = "infantry_theory" };
		CGameState state = State(smallArms);
		CMessageTypes types = CMessageTypes.Read(ClausewitzParser.Parse(
			"TECH_ONCE = { log = yes onmap = no popup = yes option = yes categories = \"cat_other\" }\n"), _ => { });
		CMessage shown = CMessages.Pact(Localise, types, state, Ger, Message("1", ""))!;

		Assert.DoesNotContain(shown.Variables, variable => variable.Key == CResearchMessages.Unlocked);
		Assert.Contains(("LEVEL", "1"), shown.Variables);
		Assert.Null(CMessages.Pact(Localise, types, state, new CCountryTag("POL"), Message("1", "")));
	}
}
