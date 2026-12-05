using System.Collections.Generic;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The Wiki's look, <c>wiki_theme</c> in <c>openhoi_settings.txt</c> (<c>docs/mechanics/wiki.md</c>, section 5,
/// <i>Themes</i>): Dark with no file, each of the four looks read and written back, the dark look's first name read as
/// it unreported, and a look the file cannot hold - the mod windows' <c>army_green</c>, whose Wiki look is <c>army</c>,
/// among them - reported and left at the default.
/// </summary>
public class WikiThemeSettingTests
{
	[Fact]
	public void With_no_file_the_wiki_is_drawn_in_the_dark_look()
	{
		Assert.Equal("dark", CEnhancedSettings.Default.WikiTheme);
		Assert.Contains("wiki_theme = dark\n", CEnhancedSettingsFile.Write(CEnhancedSettings.Default));
	}

	[Theory]
	[InlineData("classic")]
	[InlineData("light")]
	[InlineData("dark")]
	[InlineData("army")]
	public void Each_look_is_read_and_written_back_as_it_was(string look)
	{
		var warned = new List<string>();
		CEnhancedSettings read = CEnhancedSettingsFile.Parse($"game_cursors = no\nwiki_theme = {look}\n", "test", warned.Add);
		Assert.Empty(warned);
		Assert.Equal(look, read.WikiTheme);
		// What else the file held is kept beside it.
		Assert.False(read.GameCursors);
		string written = CEnhancedSettingsFile.Write(read);
		Assert.Contains($"wiki_theme = {look}\n", written);
		Assert.Equal(read, CEnhancedSettingsFile.Parse(written, "test", warned.Add));
		Assert.Empty(warned);
	}

	[Fact]
	public void The_dark_looks_first_name_is_read_as_dark_and_written_so()
	{
		var warned = new List<string>();
		CEnhancedSettings read = CEnhancedSettingsFile.Parse("wiki_theme = material\n", "test", warned.Add);
		Assert.Empty(warned);
		Assert.Equal("dark", read.WikiTheme);
		Assert.Contains("wiki_theme = dark\n", CEnhancedSettingsFile.Write(read));
		Assert.DoesNotContain("material", CEnhancedSettingsFile.Write(read));
	}

	[Fact]
	public void A_look_the_wiki_does_not_have_is_reported_and_the_default_kept()
	{
		var warned = new List<string>();
		CEnhancedSettings read = CEnhancedSettingsFile.Parse("wiki_theme = army_green\n", "test", warned.Add);
		Assert.Equal(CEnhancedSettings.DefaultWikiTheme, read.WikiTheme);
		Assert.Single(warned);
		// And one set in code to something else is held to the default before it is written.
		Assert.Contains("wiki_theme = dark\n", CEnhancedSettingsFile.Write(CEnhancedSettings.Default with { WikiTheme = "Classic" }));
	}
}
