using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>
/// Layering by name, not by file (<c>docs/mechanics/uilanguage.md</c>, section 6): the frontmost layer's definition of a
/// kind and a name; one layer's second reported; every layer's patches, the rearmost's first; a file that requires what
/// the engine lacks left out.
/// </summary>
public class UiLayeringTests
{
	private const string Submod = """
		style = { name = KEY layers = { body = { kind = fill colour = "#FF0000" } } }
		patch = { window = row_window set = { node = "label" width = 20 } }
		patch = { window = row_window hide = { label } }
		""";

	private const string BaseMod = """
		style = { name = key layers = { body = { kind = fill colour = "#000000" } } }
		style = { name = plate layers = { body = { kind = fill colour = "#111111" } } }
		window = { name = row_window row = { style = key text = { name = "label" } } }
		patch = { window = row_window set = { node = "label" width = 10 } }
		""";

	[Fact]
	public void The_frontmost_layers_definition_of_a_name_is_taken_whatever_its_case_and_nothing_else_is_replaced()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(Submod, BaseMod);
		fixture.NoProblems();
		Assert.Equal(2, set.Styles.Count);
		Assert.Equal("layer0.ui", set.Styles["key"].File);
		Assert.Equal(0xFF, set.Styles["key"].Layers[0].Props.Get("colour")!.Colour.R);
		Assert.Equal("layer1.ui", set.Styles["plate"].File);
		Assert.Equal(1, set.Windows["row_window"].Layer);
	}

	[Fact]
	public void Every_layers_patches_apply_the_rearmost_first_and_one_layers_in_the_order_read()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(Submod, BaseMod);
		Assert.Equal(new[] { 1, 0, 0 }, set.Patches.Select(patch => patch.Layer));
		Assert.Equal(new[] { EUiPatchOp.Set, EUiPatchOp.Set, EUiPatchOp.Hide }, set.Patches.Select(patch => patch.Ops[0].Op));
		Assert.Equal(10, set.Patches[0].Ops[0].Keys.Get("width")!.Number);
		Assert.Equal(20, set.Patches[1].Ops[0].Keys.Get("width")!.Number);
	}

	[Fact]
	public void Two_of_one_kind_and_name_in_one_layer_keep_the_first_and_report_the_second_across_its_files()
	{
		var fixture = new UiFixture();
		CUiSet set = CUiLoader.FromTexts(new[]
		{
			new[]
			{
				("a.ui", "style = { name = key layers = { body = { kind = fill colour = \"#010101\" } } }"),
				("b.ui", "\nstyle = { name = Key layers = { body = { kind = fill colour = \"#020202\" } } }"),
			},
		}, fixture.Problems.Add);
		Assert.Equal(1, set.Styles["key"].Layers[0].Props.Get("colour")!.Colour.R);
		Assert.Equal("b.ui:2: a second style called Key in one layer; the first, at a.ui:1, is taken", fixture.Single("second style"));
	}

	[Fact]
	public void A_name_given_in_two_layers_is_no_duplicate()
	{
		var fixture = new UiFixture();
		fixture.Load("style = { name = key }", "style = { name = key }");
		fixture.NoProblems();
	}

	[Fact]
	public void A_file_requiring_a_capability_the_engine_lacks_leaves_out_its_windows_styles_and_templates_and_a_layer_behind_stands()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("""
			requires = { row hologram }
			style = { name = key layers = { body = { kind = fill colour = "#FF0000" } } }
			window = { name = row_window row = { text = { name = "label" } } }
			theme = { name = dark tokens = { colour = { lit = "#FFFFFF" } } }
			""", BaseMod);
		Assert.Equal("layer0.ui:1: `hologram` is no capability of this engine (1.1.0); a later one may have it - the file's windows, " +
			"styles and templates are left out, and its windows keep their .gui declarations", fixture.Single("hologram"));
		Assert.Equal("layer1.ui", set.Styles["key"].File);
		Assert.Equal("layer1.ui", set.Windows["row_window"].File);
		Assert.True(set.Files[0].LeftOut);
		Assert.Equal(new[] { "hologram" }, set.Files[0].Lacking);
		// Its theme is not a window, style or template, and stands.
		Assert.Equal("layer0.ui", set.Themes["dark"].File);
	}

	[Fact]
	public void A_file_requiring_only_what_the_engine_has_is_read_whole()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("requires = { row meter_blocks fill colour roll brushed }\nstyle = { name = key }");
		fixture.NoProblems();
		Assert.False(set.Files[0].LeftOut);
		Assert.Single(set.Styles);
	}

	[Fact]
	public void A_capability_specified_and_not_yet_built_is_lacking_until_the_engine_that_builds_it()
	{
		// A row whose computing or drawing is not built waits for a later version (section 24): `scroll` and `deck` are read
		// and checked, and a file that cannot do without them keeps the original's windows on this engine.
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("requires = { scroll deck }\nstyle = { name = key }");
		Assert.Equal(new[] { "scroll", "deck" }, set.Files[0].Lacking);
		Assert.Contains("the capability `scroll` came in OpenHOI3 1.2.0; this engine is 1.1.0", fixture.Problems[0]);
		var later = new UiFixture();
		later.Load(null, CUiRegistry.Standard.WithVersion(CUiVersion.Later), "requires = { scroll deck }\nstyle = { name = key }");
		later.NoProblems();
	}

	[Fact]
	public void The_default_theme_is_the_one_that_says_so_else_the_first_of_the_rearmost_layer_that_declares_any()
	{
		var said = new UiFixture();
		CUiSet set = said.Load("theme = { name = front }", "theme = { name = a }\ntheme = { name = b default = yes }");
		Assert.Equal("b", set.DefaultTheme!.Name);

		var unsaid = new UiFixture();
		set = unsaid.Load("theme = { name = front }", "theme = { name = a }\ntheme = { name = b }");
		Assert.Equal("a", set.DefaultTheme!.Name);
	}

	[Fact]
	public void A_window_for_one_parent_stands_before_the_bare_name_and_a_failed_window_is_not_found()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("""
			window = { name = "country_espionage/country_info" column = { } }
			window = { name = "country_info" column = { } }
			window = { name = "broken" colum = { } }
			""");
		Assert.Equal("country_espionage/country_info", set.FindWindow("country_info", "country_espionage")!.Name);
		Assert.Equal("country_info", set.FindWindow("country_info", "country_diplomacy")!.Name);
		Assert.Null(set.FindWindow("broken"));
	}

	[Fact]
	public void A_style_under_a_theme_stands_before_the_top_levels_for_that_theme_and_its_children()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("""
			style = { name = key }
			theme = { name = dark style = { name = key parent = key } }
			theme = { name = darker parent = dark }
			""");
		fixture.NoProblems();
		Assert.Equal("dark", set.FindStyle("key", "darker")!.Theme);
		Assert.Equal("", set.FindStyle("key")!.Theme);
	}
}
