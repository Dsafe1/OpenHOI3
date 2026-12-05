using System.Collections.Generic;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The Wiki window's own settings in <c>openhoi_settings.txt</c> beside its look (<c>docs/mechanics/gameoptions.md</c>,
/// section 5; <c>wiki.md</c>, section 5): the text's size, "Show explanations", and where the window was left - each
/// read and written back, the defaults with no file, and what the file cannot hold reported and left at its default.
/// </summary>
public class WikiWindowSettingTests
{
	[Fact]
	public void With_no_file_the_text_is_normal_the_explanations_hidden_and_no_place_kept()
	{
		CEnhancedSettings settings = CEnhancedSettings.Default;
		Assert.Equal("normal", settings.WikiFontSize);
		Assert.False(settings.WikiExplanations);
		Assert.Null(settings.WikiWindow);
		string written = CEnhancedSettingsFile.Write(settings);
		Assert.Contains("wiki_font_size = normal\n", written);
		Assert.Contains("wiki_explanations = no\n", written);
		// The window's place only once the player has left it somewhere.
		Assert.DoesNotContain("wiki_window", written);
	}

	[Theory]
	[InlineData("small", "yes", "{ 320 180 1280 720 }", 320, 180, 1280, 720)]
	[InlineData("large", "no", "{ -40 0 900 506 }", -40, 0, 900, 506)]
	public void Each_setting_is_read_and_written_back_as_it_was(string size, string explanations, string window, int x, int y, int width, int height)
	{
		var warned = new List<string>();
		CEnhancedSettings read = CEnhancedSettingsFile.Parse(
			$"wiki_theme = light\nwiki_font_size = {size}\nwiki_explanations = {explanations}\nwiki_window = {window}\n", "test", warned.Add);
		Assert.Empty(warned);
		Assert.Equal(size, read.WikiFontSize);
		Assert.Equal(explanations == "yes", read.WikiExplanations);
		Assert.Equal(new CWindowPlace(x, y, width, height), read.WikiWindow);
		// What else the file held is kept beside them.
		Assert.Equal("light", read.WikiTheme);
		string written = CEnhancedSettingsFile.Write(read);
		Assert.Contains($"wiki_window = {{ {x} {y} {width} {height} }}\n", written);
		Assert.Equal(read, CEnhancedSettingsFile.Parse(written, "test", warned.Add));
		Assert.Empty(warned);
	}

	[Theory]
	[InlineData("wiki_font_size = huge")]
	[InlineData("wiki_explanations = 1")]
	[InlineData("wiki_window = { 1 2 3 }")]
	[InlineData("wiki_window = { 0 0 wide 600 }")]
	[InlineData("wiki_window = { 0 0 100 50 }")]
	[InlineData("wiki_window = 1280")]
	public void What_the_file_cannot_hold_is_reported_and_the_default_kept(string line)
	{
		var warned = new List<string>();
		CEnhancedSettings read = CEnhancedSettingsFile.Parse(line + "\n", "test", warned.Add);
		Assert.Single(warned);
		Assert.Equal(CEnhancedSettings.Default, read);
	}

	[Fact]
	public void A_place_set_in_code_too_small_or_a_size_unknown_is_held_before_it_is_written()
	{
		string written = CEnhancedSettingsFile.Write(CEnhancedSettings.Default with
		{
			WikiFontSize = "Large", WikiWindow = new CWindowPlace(0, 0, 50, 50),
		});
		Assert.Contains("wiki_font_size = normal\n", written);
		Assert.DoesNotContain("wiki_window", written);
	}
}
