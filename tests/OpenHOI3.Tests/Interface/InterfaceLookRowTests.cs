using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Tests.Interface.Ui;

namespace OpenHOI3.Tests.Interface;

/// <summary>The options' rows for a declared interface's theme and density, and their keys in the file (<c>docs/mechanics/uilanguage.md</c>, section 18).</summary>
public class InterfaceLookRowTests
{
	private static readonly UiFiles Files = new("""
		theme = { name = "amber" title = "THEME_AMBER" parent = "ice" }
		theme = { name = "ice" default = yes }
		density = { name = "compact" title = "DENSITY_COMPACT" below = 1600 }
		""");

	[Fact]
	public void The_choices_are_the_default_theme_first_and_the_density_no_file_declares()
	{
		Assert.Equal(new[] { "ice", "amber" }, CInterfaceLookRow.Themes(Files.Set));
		Assert.Equal(new[] { "default", "compact" }, CInterfaceLookRow.Densities(Files.Set));
		Assert.Empty(CInterfaceLookRow.Densities(new UiFiles("theme = { name = \"ice\" }").Set));
	}

	[Theory]
	[InlineData("", 1, "compact")]
	[InlineData("compact", 1, "default")]
	[InlineData("auto", -1, "compact")]
	[InlineData("another mod's", 1, "compact")]
	public void An_arrow_steps_round_them_from_the_first_where_none_of_them_is_chosen(string chosen, int by, string next)
	{
		Assert.Equal(next, CInterfaceLookRow.Step(CInterfaceLookRow.Densities(Files.Set), chosen, by));
	}

	[Fact]
	public void A_choice_is_shown_by_its_title_or_by_its_name()
	{
		static string Localise(string key) => "<" + key + ">";
		Assert.Equal("<DENSITY_COMPACT>", CInterfaceLookRow.Title(Files.Set, "compact", true, Localise));
		Assert.Equal("<OPENHOI_DENSITY_DEFAULT>", CInterfaceLookRow.Title(Files.Set, "default", true, Localise));
		Assert.Equal("default", CInterfaceLookRow.Held(CInterfaceLookRow.Densities(Files.Set), "auto"));
		Assert.Equal("ice", CInterfaceLookRow.Title(Files.Set, "ice", false, Localise));
	}

	[Fact]
	public void The_file_has_the_two_keys_only_once_chosen_and_reads_them_back()
	{
		Assert.DoesNotContain("ui_theme", CEnhancedSettingsFile.Write(CEnhancedSettings.Default));
		string text = CEnhancedSettingsFile.Write(CEnhancedSettings.Default with { UiTheme = "amber", UiDensity = "compact" });
		CEnhancedSettings read = CEnhancedSettingsFile.Parse(text, "file", warning => Assert.Fail(warning));
		Assert.Equal(("amber", "compact"), (read.UiTheme, read.UiDensity));
	}
}
