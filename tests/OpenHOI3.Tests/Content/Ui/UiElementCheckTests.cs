using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Ui;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>
/// A declared window against its <c>.gui</c> declaration (<c>docs/mechanics/uilanguage.md</c>, section 11.1): every
/// element placed is the type's, of its kind, or the window fails; every name neither placed nor omitted is reported.
/// </summary>
public class UiElementCheckTests
{
	private static readonly CGuiTypes Gui = CGuiTypes.Parse("""
		guiTypes = {
			windowType = {
				name = "row_window"
				guiButtonType = { name = "country_button" }
				iconType = { name = "country_icon" }
				instantTextBoxType = { name = "name" }
				iconType = { name = "bg" }
				windowType = { name = "inner" }
			}
			positionType = { name = "flag_offset" position = { x = 4 y = 2 } }
			windowType = { name = "row_mark" iconType = { name = "mark" } }
			windowType = {
				name = "country_espionage"
				windowType = { name = "country_info" iconType = { name = "flag" } }
			}
		}
		""", _ => { });

	[Fact]
	public void A_place_may_be_called_as_a_window_of_the_files_the_screen_puts_there_and_as_nothing_else_unknown()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(Gui, null, """
			window = {
				name = row_window
				omit = { country_button country_icon name bg inner }
				row = {
					place = { name = "flag_offset" as = row }
					place = { name = "row_mark" as = row item = { width = 33 height = 22 } }
				}
			}
			window = {
				name = "country_espionage/country_info"
				omit = { flag }
				row = { place = { name = "no_such" as = row } }
			}
			""");
		Assert.NotNull(set.FindWindow("row_window"));
		Assert.Contains("no positionType or top windowType", fixture.Single("no_such"));
	}

	[Fact]
	public void A_window_placing_or_omitting_every_element_of_its_type_by_its_kind_is_clean()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(Gui, null, """
			template = { name = flagged params = { icon } row = { icon = { name = "$icon$" } } }
			window = {
				name = row_window
				omit = { bg }
				row = {
					button = { name = "country_button" hit = parent }
					use = { template = flagged icon = "country_icon" }
					text = { name = "name" }
					place = { name = "flag_offset" as = row }
					window = { name = "inner" }
				}
			}
			window = { name = "country_espionage/country_info" icon = { name = "flag" } }
			""");
		fixture.NoProblems();
		Assert.NotNull(set.FindWindow("row_window"));
		Assert.NotNull(set.FindWindow("country_info", "country_espionage"));
	}

	[Fact]
	public void A_checkbox_may_show_the_mods_words_in_place_of_its_own_as_a_button_may()
	{
		var fixture = new UiFixture();
		CGuiTypes gui = CGuiTypes.Parse("""
			guiTypes = { windowType = { name = "kinds" checkboxType = { name = "kind_all" } } }
			""", _ => { });
		CUiSet set = fixture.Load(gui, null, """
			window = { name = kinds checkbox = { name = "kind_all" text = "KIND_ALL" } }
			""");
		fixture.NoProblems();
		Assert.NotNull(set.FindWindow("kinds"));
	}

	[Fact]
	public void A_window_of_the_top_level_a_screen_puts_in_another_is_placed_and_keeps_its_own_tree()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(Gui, null, """
			window = {
				name = row_window
				omit = { country_button country_icon name bg inner }
				row = { window = { name = "country_espionage" width = 40 } }
			}
			window = { name = "country_espionage" omit = { country_info } spacer = { } }
			""");
		fixture.NoProblems();
		Assert.Equal("row_window/country_espionage", Assert.Single(set.PutIn));
		var tree = OpenHOI3.Interface.Ui.Tree.CUiTreeBuilder.Build(set, set.Windows["row_window"],
			new OpenHOI3.Interface.Ui.Conditions.CUiConditionSet());
		Assert.Empty(tree.Find("country_espionage")!.Children);         // not made into the window that holds it
	}

	[Fact]
	public void An_element_the_type_lacks_or_of_another_kind_fails_the_window_and_a_loose_name_is_reported()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(Gui, null, """
			window = {
				name = row_window
				omit = { gone }
				row = {
					icon = { name = "country_button" }
					text = { name = "flag" }
				}
			}
			window = { name = nowhere row = { } }
			""");
		Assert.Null(set.FindWindow("row_window"));
		fixture.Single("layer0.ui:1: window row_window fails, and is built from its .gui declaration: line 5: country_button is a " +
			"guiButtonType in the .gui files, not an icon; write `button = { name = \"country_button\" }`; line 6: a text called flag, " +
			"which window row_window's .gui declaration does not have");
		fixture.Single("layer0.ui:1: window row_window omits gone, which its .gui declaration does not have");
		fixture.Single("layer0.ui:1: window row_window neither places nor omits country_icon, name, bg, inner: they are not built");
		fixture.Single("layer0.ui:9: window nowhere fails, and is built from its .gui declaration: no window of the .gui files is called nowhere");
	}

	[Fact]
	public void A_window_inside_a_window_inside_another_is_found_and_so_is_a_row_made_for_one()
	{
		CGuiTypes gui = CGuiTypes.Parse("""
			guiTypes = {
				windowType = { name = "plans"
					windowType = { name = "tools"
						windowType = { name = "options" iconType = { name = "marker" spriteType = "GFX_x" } } } }
				windowType = { name = "save_row" checkboxType = { name = "game" quadTextureSprite = "GFX_x" } }
			}
			""", _ => { });
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(gui, null, """
			window = { name = "plans" row = { window = { name = "tools" } } }
			window = { name = "tools/options" omit = { marker } spacer = { } }
			window = { name = "plans/save_row" row = { checkbox = { name = "game" } } }
			""");
		fixture.NoProblems();
		Assert.NotNull(set.FindWindow("save_row", "plans"));
		Assert.Null(set.FindWindow("save_row", "menu"));              // the other list's keeps its own
	}

	[Fact]
	public void What_a_patch_places_is_placed_as_a_variant_of_the_window()
	{
		var fixture = new UiFixture();
		fixture.Load(Gui, null, """
			window = { name = row_window omit = { bg inner }
				row = { block = main button = { name = "country_button" } icon = { name = "country_icon" } }
			}
			patch = { window = row_window add = { block = main text = { name = "name" } } }
			""");
		fixture.NoProblems();
	}
}
