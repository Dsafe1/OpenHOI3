using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A word too wide for its box broken into pieces, and a row's values as lines, against
/// <c>docs/mechanics/strategiceffects.md</c>, section 8 - in a font of ten units a character.
/// </summary>
public class LongWordBreakTests
{
	private static float Measure(string text) => text.Length * 10f;

	[Fact]
	public void A_word_too_wide_is_broken_after_its_last_underscore_that_fits()
	{
		// Thirteen characters to a line of 130.
		Assert.Equal("game_balance_\ntech_stage_2_\ncooldown", CLongWordBreak.Break("game_balance_tech_stage_2_cooldown", 130f, Measure));
		Assert.Equal("supply_\nthroughput_\nbonus", CLongWordBreak.Break("supply_throughput_bonus", 120f, Measure));
	}

	[Fact]
	public void A_word_with_no_underscore_is_broken_after_the_last_character_that_fits_and_words_that_fit_are_left()
	{
		Assert.Equal("abcdefghij\nklm", CLongWordBreak.Break("abcdefghijklm", 100f, Measure));
		Assert.Equal("KG Schule HG Activated", CLongWordBreak.Break("KG Schule HG Activated", 100f, Measure));
		// Only the wide word is broken; the spaces stay as they are, for the font to break at.
		Assert.Equal("Early abcdefghij\nklm War", CLongWordBreak.Break("Early abcdefghijklm War", 100f, Measure));
	}

	[Fact]
	public void A_colour_escape_takes_no_room_and_goes_with_the_letter_after_it()
	{
		Assert.Equal("§Rabc_\ndef", CLongWordBreak.Break("§Rabc_def", 50f, Measure));
	}

	[Fact]
	public void The_values_are_a_line_each_with_no_empty_line_at_the_end()
	{
		Assert.Equal(new[] { "IC: §G+5.0%§W", "Supplies: §R-15.0%§W" }, CModifierCardText.Lines("IC: §G+5.0%§W\nSupplies: §R-15.0%§W\n"));
		Assert.Empty(CModifierCardText.Lines(""));
	}
}
