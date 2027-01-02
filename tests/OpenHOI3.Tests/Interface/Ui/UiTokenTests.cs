using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// Tokens resolved through a theme's chain and a density, aliases, circles and holes, colours mixed premultiplied, and
/// expressions evaluated (<c>docs/mechanics/uilanguage.md</c>, sections 7 and 8).
/// </summary>
public class UiTokenTests
{
	private const string Themes = """
		theme = {
			name = "base"
			default = yes
			tokens = {
				colour = { accent = "#B81712" lit = "#ED291F" key_foot = @colour.lit white = "#F2EDE3" }
				size = { gap = 16 row = 28 twice = "@size.gap * 2" }
				font = { text = { file = "gfx/fonts/bi_text.ttf" } mono = { gui = "Arial12" } }
				text = { body = { font = text size = 17 colour = @colour.white } }
				motion = { quick = { time = 0.12 ease = out_cubic } state = { approach = 12 } }
				number = { dim = 0.4 }
			}
			density = { name = "compact" tokens = { size = { row = 20 } } }
		}
		theme = {
			name = "amber"
			parent = "base"
			tokens = { colour = { accent = "#C07A14" lit = "#F2A93B" } }
		}
		density = {
			name = "compact"
			below = 1600
			tokens = { size = { gap = 8 row = 22 } text = { body = { size = 15 } } }
		}
		density = { name = "tiny" below = 1200 tokens = { size = { gap = 4 } } }
		""";

	[Fact]
	public void A_child_theme_gives_its_own_and_takes_the_rest_from_its_parent()
	{
		var files = new UiFiles(Themes);
		CUiLook look = files.Look("amber");
		Assert.Equal(new CUiRgba(0xC0 / 255.0, 0x7A / 255.0, 0x14 / 255.0, 1), look.Colour("accent"));
		Assert.Equal(16, look.Size("gap"));
		Assert.True(look.Is("theme", "base"));
		Assert.Equal("theme amber", look.Source("colour", "lit"));
		files.NoProblems();
	}

	[Fact]
	public void A_token_naming_a_token_follows_the_override_of_the_one_it_names()
	{
		var files = new UiFiles(Themes);
		Assert.Equal(files.Look("base").Colour("lit"), files.Look("base").Colour("key_foot"));
		Assert.Equal(files.Look("amber").Colour("lit"), files.Look("amber").Colour("key_foot"));
		Assert.NotEqual(files.Look("base").Colour("key_foot"), files.Look("amber").Colour("key_foot"));
		Assert.Equal(32, files.Look().Size("twice"));
	}

	[Fact]
	public void A_density_lays_over_the_theme_and_a_themes_own_density_over_that()
	{
		var files = new UiFiles(Themes);
		CUiLook compact = files.Look("amber", "compact");
		Assert.Equal(8, compact.Size("gap"));
		// The top-level compact says 22; the base theme's own compact, laid after it, says 20.
		Assert.Equal(20, compact.Size("row"));
		Assert.Equal("density compact", compact.Source("size", "row"));
		Assert.Equal(new[] { "base", "amber", "compact", "compact" }, compact.Layers.ConvertAll(layer => layer.Name));
		files.NoProblems();
	}

	[Fact]
	public void A_text_token_is_merged_key_by_key()
	{
		var files = new UiFiles(Themes);
		var body = files.Look(density: "compact").Text("body");
		Assert.Equal(15, body["size"].Number);
		Assert.Equal("text", body["font"].Text);
		Assert.Equal(EUiValueForm.Token, body["colour"].Form);
	}

	[Fact]
	public void A_canvas_narrower_than_a_densitys_below_has_it_whatever_is_chosen_and_an_unknown_name_is_the_default()
	{
		var files = new UiFiles(Themes);
		Assert.Equal("default", files.Look(density: "auto", canvasWidth: 1920).Density);
		Assert.Equal("compact", files.Look(density: "default", canvasWidth: 1440).Density);
		Assert.Equal("compact", files.Look(density: "compact", canvasWidth: 1920).Density);
		Assert.Equal("tiny", files.Look(density: "compact", canvasWidth: 1100).Density);
		Assert.Equal("tiny", files.Look(canvasWidth: 1100).Density);
		Assert.Equal("default", files.Look(density: "roomy").Density);
		Assert.Equal("base", files.Look("no_such_theme").Theme);
	}

	[Fact]
	public void A_density_not_offered_is_had_on_a_narrow_canvas_alone_and_begins_from_its_parent()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { size = { gap = 10 row = 30 } } }
			density = { name = "compact" below = 1600 tokens = { size = { gap = 8 row = 22 } } }
			density = { name = "small" parent = "compact" offered = no below = 1500 tokens = { size = { gap = 6 } } }
			""");
		CUiLook small = files.Look(density: "default", canvasWidth: 1365);
		Assert.Equal((6.0, 22.0), (small.Size("gap"), small.Size("row")));
		Assert.True(small.Is("density", "compact"));
		Assert.Equal("default", files.Look(density: "small").Density);
		Assert.Equal(new[] { "default", "compact" }, OpenHOI3.Interface.Screens.CInterfaceLookRow.Densities(files.Set));
		files.NoProblems();
	}

	[Fact]
	public void A_circle_of_tokens_is_reported_once_and_cut_to_a_stand_in()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { colour = { a = @colour.b b = @colour.c c = @colour.a } } }
			""");
		CUiLook look = files.Look();
		Assert.Equal(CUiRgba.Magenta, look.Colour("a"));
		Assert.Equal(CUiRgba.Magenta, look.Colour("a"));
		Assert.Contains("@colour.a -> @colour.b -> @colour.c -> @colour.a make a circle", files.Single("circle"));
	}

	[Fact]
	public void A_hole_is_reported_once_where_used_and_drawn_as_a_stand_in_that_is_seen()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { colour = { foot = @colour.nowhere } } }
			""");
		CUiLook look = files.Look();
		Assert.Equal(CUiRgba.Magenta, look.Colour("missing"));
		Assert.Equal(CUiRgba.Magenta, look.Colour("missing"));
		Assert.Equal(16, look.Size("missing"));
		Assert.True(look.Font("missing").IsShipped);
		Assert.Equal(CUiRgba.Magenta, look.Colour("foot"));
		files.Single("@colour.missing");
		// The reader's check at load says it of the file; the look says it where the token is used.
		files.Single("names @colour.nowhere");
	}

	[Fact]
	public void Fonts_motions_and_numbers_are_read_as_written()
	{
		var files = new UiFiles(Themes);
		CUiLook look = files.Look();
		Assert.Equal("gfx/fonts/bi_text.ttf", look.Font("text").File);
		Assert.Equal("Arial12", look.Font("mono").Gui);
		Assert.Equal(0.12, look.Motion("quick").Time);
		Assert.Equal("out_cubic", look.Motion("quick").Ease.Name);
		Assert.Equal(12, look.Motion("state").Approach);
		Assert.Equal(0.4, look.Number("dim"));
		Assert.Equal(11, look.Number("least_text", 11));
	}

	[Fact]
	public void Mix_is_css_color_mix_in_srgb_premultiplied_by_alpha_the_specifications_own_case()
	{
		// CSS Color 5, section 3.5: red at alpha 0.7 mixed 25% with 75% of green at alpha 0.2.
		CUiRgba mixed = CUiRgba.Mix(new CUiRgba(1, 0, 0, 0.7), new CUiRgba(0, 1, 0, 0.2), 0.75);
		Assert.Equal(0.53846, mixed.R, 5);
		Assert.Equal(0.46154, mixed.G, 5);
		Assert.Equal(0, mixed.B, 5);
		Assert.Equal(0.325, mixed.A, 5);
		// Towards a transparent colour it fades and does not darken.
		CUiRgba fading = CUiRgba.Mix(new CUiRgba(1, 0.5, 0, 1), CUiRgba.Clear, 0.5);
		Assert.True(fading.Near(new CUiRgba(1, 0.5, 0, 0.5)));
		Assert.Equal(CUiRgba.Clear, CUiRgba.Mix(CUiRgba.Clear, CUiRgba.Clear, 0.3));
	}

	[Fact]
	public void Lighten_and_darken_go_towards_white_and_black_with_the_alpha_kept()
	{
		var half = new CUiRgba(0.2, 0.4, 0.6, 0.5);
		Assert.True(half.Lighten(0.5).Near(new CUiRgba(0.6, 0.7, 0.8, 0.5)));
		Assert.True(half.Darken(0.5).Near(new CUiRgba(0.1, 0.2, 0.3, 0.5)));
		Assert.True(half.TimesAlpha(0.5).Near(half with { A = 0.25 }));
	}

	[Fact]
	public void Expressions_are_evaluated_as_calc_means_them_and_colours_through_the_look()
	{
		var files = new UiFiles(Themes + """
			style = {
				name = "s"
				pad = { "min(@size.gap * 2, 30)" "clamp(5, 10, 8)" "round(2.5)" "max(1, 2, 3)" }
				layers = {
					a = { kind = fill colour = "mix(@colour.accent, #00000000, 0.5)" }
					b = { kind = fill colour = "lighten(#000000, 0.25)" }
				}
			}
			""");
		CUiLook look = files.Look();
		var pad = files.Set.Styles["s"].Props.Get("pad")!.Items;
		Assert.Equal(30, look.NumberOf(pad[0]));
		Assert.Equal(10, look.NumberOf(pad[1]));            // the low bound wins where the two cross, as CSS's clamp
		Assert.Equal(3, look.NumberOf(pad[2]));             // a half goes up
		Assert.Equal(3, look.NumberOf(pad[3]));
		var layers = files.Set.Styles["s"].Layers;
		CUiRgba faded = look.ColourOf(layers[0].Props.Get("colour")!);
		Assert.True(faded.Near(look.Colour("accent") with { A = 0.5 }));
		Assert.True(look.ColourOf(layers[1].Props.Get("colour")!).Near(new CUiRgba(0.25, 0.25, 0.25, 1)));
		files.NoProblems();
	}

	[Fact]
	public void A_height_of_tokens_alone_is_known_before_the_row_is_laid_out_and_no_other()
	{
		var files = new UiFiles(Themes + """
			style = { name = "s" pad = { @size.row "@size.row + 4" "screen.bottom - @size.row" "40% - @size.gap" } }
			""");
		CUiLook look = files.Look();
		var pad = files.Set.Styles["s"].Props.Get("pad")!.Items;
		Assert.Equal(28, look.SettledNumberOf(pad[0]));
		Assert.Equal(32, look.SettledNumberOf(pad[1]));
		Assert.Null(look.SettledNumberOf(pad[2]));
		Assert.Null(look.SettledNumberOf(pad[3]));
	}

	[Fact]
	public void A_share_in_an_expression_is_worked_out_from_the_parents_inner_size()
	{
		var files = new UiFiles(Themes + """
			style = { name = "s" pad = { "40% - @size.gap" } }
			""");
		CUiLength length = files.Look().LengthOf(files.Set.Styles["s"].Props.Get("pad")!.Items[0]);
		Assert.Equal(EUiLength.Computed, length.Kind);
		Assert.Equal(24, length.Of(100));
	}
}
