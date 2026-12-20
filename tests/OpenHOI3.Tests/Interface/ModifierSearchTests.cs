using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Modifiers;

namespace OpenHOI3.Tests.Interface;

/// <summary>The Strategic Effects window's search, against <c>docs/mechanics/strategiceffects.md</c>, section 9.</summary>
public class ModifierSearchTests
{
	private static string Localise(string key) => key switch
	{
		"winter_war" => "The Winter War",
		"MODIFIER_RESEARCH_EFFICIENCY" => "Research Efficiency",
		"MODIFIER_LAND_ORGANISATION" => "Land Unit Organisation",
		_ => key,
	};

	private static (string Name, string Effect) Row()
	{
		var modifier = new CModifier("winter_war");
		modifier.Set("research_efficiency", CFixedPoint.Parse("0.05"));
		modifier.Set("land_organisation", CFixedPoint.Parse("-0.1"));
		var entry = new CTimedModifier(modifier, 0);
		return (CEventEffectsText.Name(Localise, entry), CEventEffectsText.Effect(Localise, entry));
	}

	[Fact]
	public void Nothing_typed_or_spaces_alone_keeps_every_row()
	{
		(string name, string effect) = Row();

		Assert.False(CModifierSearch.Narrows(""));
		Assert.False(CModifierSearch.Narrows("   "));
		Assert.True(CModifierSearch.Passes("", name, effect));
		Assert.True(CModifierSearch.Passes("  ", name, effect));
	}

	[Fact]
	public void A_row_is_kept_where_its_name_holds_the_text_capitals_and_end_spaces_aside()
	{
		(string name, string effect) = Row();

		Assert.True(CModifierSearch.Passes("winter", name, effect));
		Assert.True(CModifierSearch.Passes("  WINTER WAR ", name, effect));
		Assert.False(CModifierSearch.Passes("summer", name, effect));
		// The name as the row writes it, not the key.
		Assert.False(CModifierSearch.Passes("winter_war", name, effect));
	}

	[Fact]
	public void A_row_is_kept_where_a_value_holds_the_text_as_the_row_writes_it()
	{
		(string name, string effect) = Row();

		Assert.True(CModifierSearch.Passes("research", name, effect));
		Assert.True(CModifierSearch.Passes("unit org", name, effect));
		Assert.False(CModifierSearch.Passes("research_efficiency", name, effect));
		Assert.False(CModifierSearch.Passes("supply", name, effect));
	}

	[Fact]
	public void A_values_colours_stand_in_no_ones_way_and_are_not_found_themselves()
	{
		// A value's line is its name, a colon, a coloured sign and figure, and the colour closed.
		const string effect = "Research Efficiency: §G+5.0%§W\nLand Unit Organisation: §R-10.0%§W";

		Assert.True(CModifierSearch.Passes("efficiency: +5", "The Winter War", effect));
		Assert.True(CModifierSearch.Passes("-10.0%", "The Winter War", effect));
		Assert.False(CModifierSearch.Passes("§G", "The Winter War", effect));
		Assert.False(CModifierSearch.Passes("W", "", "§W+1§W"));
	}

	[Fact]
	public void Accents_are_disregarded_either_way()
	{
		Assert.True(CModifierSearch.Passes("gotterdammerung", "Götterdämmerung", ""));
		Assert.True(CModifierSearch.Passes("Götter", "Gotterdammerung", ""));
	}
}
