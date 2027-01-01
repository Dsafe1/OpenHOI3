using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// What a theme has in place of another's beside its tokens - materials, effects, animations, pictures, sounds, the colour
/// escapes - and the grounds some of its plates begin (<c>docs/mechanics/uilanguage.md</c>, sections 8.2 and 8.6).
/// </summary>
public class UiThemeTests
{
	private const string Files = """
		theme = { name = "dark" default = yes tokens = {
			colour = { rest = "#CCCCCC" white = "#FFFFFF" good = "#00FF00" code_G = @colour.good fire = "#FF0000" }
			text = { row = { font = plain size = 18 colour = @colour.rest } }
			font = { plain = { file = "a.ttf" } }
			sound = { lift = "sound/lift.wav" }
		} ramp = { name = signed at = { 0 @colour.rest } at = { 1 @colour.good } } }
		theme = { name = "bright" parent = "dark" codes = theme tokens = { number = { code_line_R = 1.5 } }
			ground = { name = "paper" tokens = { colour = { rest = "#111111" good = "#006600" } font = { plain = { file = "b.ttf" } } } }
			ground = { name = "khaki" tokens = { colour = { rest = "#222222" } } }
			style = { name = "card" parent = "card" ground = paper }
			style = { name = "key" parent = "key" ground = khaki }
			style = { name = "well" ground = none }
			material = { name = "slab" params = { fire = "#0000FF" } fallback = "#123456" }
			material = { name = "brushed" params = { lip = 1 } }
			effect = { name = "sky" kind = snow }
			animation = { name = "come" kind = fade time = 0.1 }
			picture = { name = "gfx/close.png" file = "gfx/bright/close.png" }
			sound = { name = "sound/lift.wav" file = "sound/other.wav" }
		}
		style = { name = "card" layers = { body = { kind = fill colour = "#000000" } } }
		style = { name = "key" text = { as = @text.row } }
		style = { name = "key_child" parent = "key" }
		style = { name = "well" }
		material = { name = "slab" shader = "slab.shade" params = { fire = @colour.fire line = 2 } }
		effect = { name = "sky" kind = smoke }
		animation = { name = "come" kind = fade time = 0.3 }
		window = { name = "w" column = {
			label = { name = "out" text = "a" as = @text.row }
			stack = { name = "row"
				key = { name = "under" style = key_child width = fill height = fill }
				label = { name = "over" text = "a" as = @text.row }
			}
			stack = {
				key = { name = "small" style = key width = 20 height = 20 }
				label = { name = "beside" text = "a" as = @text.row }
			}
			column = { name = "card" style = card
				label = { name = "in" text = "a" as = @text.row }
				column = { style = well label = { name = "let_in" text = "a" as = @text.row } }
				label = { name = "named" stands_on = khaki text = "a" as = @text.row }
			}
		} }
		""";

	private static CUiTree Tree(UiFiles files, CUiLook look) =>
		CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], new CUiConditionSet(look), files.Problems.Add, look);

	private static Dictionary<string, string> GroundsOf(CUiTree tree) =>
		tree.Nodes.Where(node => node.Name.Length > 0).ToDictionary(node => node.Name, node => node.Ground);

	[Theory]
	[InlineData("bright", 'R', "16730", 1.5)]
	[InlineData("bright", 'R', "85%", 1.5)]
	[InlineData("bright", 'R', "-159", 0)]      // its sign says it
	[InlineData("bright", 'R', "+4.00", 0)]
	[InlineData("bright", 'R', "NO IC", 0)]     // its words say it
	[InlineData("bright", 'G', "7500", 0)]      // no line asked for this letter
	[InlineData("bright", '!', "7500", 0)]
	[InlineData("dark", 'R', "16730", 0)]       // nor under this theme
	public void AThemeMayRuleALineUnderAFigureWhoseColourAloneSaysItIsBad(string theme, char letter, string words, double thick)
	{
		Assert.Equal(thick, OpenHOI3.Interface.Text.CCodeLine.Under(new UiFiles(Files).Look(theme), letter, words));
	}

	[Fact]
	public void A_ground_is_had_by_what_is_in_its_plate_and_by_what_is_laid_over_it_in_a_stack()
	{
		var files = new UiFiles(Files);
		CUiLook look = files.Look("bright");
		Dictionary<string, string> on = GroundsOf(Tree(files, look));
		files.NoProblems();
		Assert.Equal("", on["out"]);
		Assert.Equal("khaki", on["under"]);                  // its style's parent's
		Assert.Equal("khaki", on["over"]);
		Assert.Equal("khaki", on["small"]);
		Assert.Equal("", on["beside"]);                      // a key in a corner of it is not what the rest stands on
		Assert.Equal("paper", on["in"]);
		Assert.Equal("none", on["let_in"]);
		Assert.Equal("khaki", on["named"]);
	}

	[Fact]
	public void On_a_ground_its_tokens_stand_and_every_name_of_one_is_followed_to_them()
	{
		var files = new UiFiles(Files);
		CUiLook look = files.Look("bright");
		CUiTree tree = Tree(files, look);
		var sheet = new CUiStyleSheet(look);
		CUiTextStyle Of(string name) => sheet.Compute("", null, null, tree.Nodes.First(node => node.Name == name)).Text;
		Assert.Equal(look.Colour("rest"), Of("out").Colour);
		Assert.Equal("a.ttf", Of("out").Font.File);
		Assert.Equal(look.On("paper").Colour("rest"), Of("in").Colour);
		Assert.Equal("b.ttf", Of("in").Font.File);
		Assert.Equal(18, Of("in").Size);
		Assert.Equal("paper", Of("in").Ground);
		Assert.Equal(look.Colour("rest"), Of("let_in").Colour);
		Assert.Equal(look.On("khaki").Colour("rest"), Of("over").Colour);
		Assert.NotEqual(look.On("paper").Colour("rest"), look.Colour("rest"));
		// An escape's colour names `good`; a ramp's stop does too.
		Assert.Equal(look.On("paper").Colour("good"), look.On("paper").Colour("code_G"));
		Assert.Same(look, look.On("paper").On("none"));
		Assert.Same(look.On("khaki"), look.On("paper").On("khaki"));
		Assert.Same(look, look.On("nowhere"));
		Assert.Equal("sound/other.wav", look.On("paper").Heard("sound/lift.wav"));
	}

	[Fact]
	public void A_theme_with_no_ground_asks_nothing()
	{
		var files = new UiFiles(Files);
		CUiLook look = files.Look("dark");
		Assert.False(look.HasGrounds);
		Assert.All(Tree(files, look).Nodes, node => Assert.Equal("", node.Ground));
	}

	[Fact]
	public void A_themes_material_with_no_shader_is_the_one_behind_it_with_its_own_parameters()
	{
		var files = new UiFiles(Files);
		CUiLook dark = files.Look("dark"), bright = files.Look("bright");
		files.NoProblems();
		Assert.Same(files.Set.Materials["slab"], dark.Material("slab"));
		Assert.Equal("slab.shade", bright.Material("slab")!.Shader);
		Assert.Equal(new CUiRgba(0, 0, 1, 1), bright.ColourOf(bright.Material("slab")!.Parameters.Get("fire")!));
		Assert.Equal(2, bright.NumberOf(bright.Material("slab")!.Parameters.Get("line")!));
		Assert.NotNull(bright.Material("slab")!.Fallback);
		Assert.Equal("", bright.Material("brushed")!.Shader);       // the engine's, by its name
		Assert.Null(dark.Material("brushed"));
	}

	[Fact]
	public void A_themes_effects_animations_pictures_sounds_and_escapes_stand_before_the_top_levels()
	{
		var files = new UiFiles(Files);
		CUiLook dark = files.Look("dark"), bright = files.Look("bright");
		Assert.Equal(("smoke", "snow"), (dark.Effect("sky")!.Kind, bright.Effect("sky")!.Kind));
		Assert.Equal((0.3, 0.1), (dark.Animation("come")!.Props.Get("time")!.Number, bright.Animation("come")!.Props.Get("time")!.Number));
		Assert.Equal(("gfx/close.png", "gfx/bright/close.png"), (dark.Picture("gfx/close.png"), bright.Picture("GFX/close.png")));
		Assert.Equal(("sound/lift.wav", "sound/other.wav"), (dark.SoundOf(Token(files, "lift")), bright.SoundOf(Token(files, "lift"))));
		Assert.Equal(("keep", "theme"), (new CUiStyleSheet(dark).Compute("key").Text.Codes, new CUiStyleSheet(bright).Compute("key").Text.Codes));
	}

	private static OpenHOI3.Content.Ui.Values.CUiValue Token(UiFiles files, string name) => files.Set.Themes["dark"].Tokens.Get("sound", name)!;

	[Fact]
	public void What_a_theme_leaves_out_of_a_picture_or_a_name_is_said()
	{
		var files = new UiFiles("""
			theme = { name = "t" picture = { name = "a.png" } material = { params = { x = 1 } } ground = { tokens = { } } }
			material = { name = "bare" }
			""");
		files.Single("what it stands for and what stands for it");
		files.Single("a material needs a name");
		files.Single("a ground needs a name");
		files.Single("material bare names no shader");
	}

	[Fact]
	public void A_themes_pace_stretches_every_motion_written_or_by_its_token()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { motion = { come = { time = 0.2 ease = out_cubic } } } }
			theme = { name = "slow" parent = "t" tokens = { number = { motion_pace = 2 } } }
			animation = { name = "both" kind = together fade = { as = @motion.come delay = 0.1 } rise = { from = 10 time = 0.3 } }
			""");
		(double, double, double) Times(string theme)
		{
			var spec = OpenHOI3.Interface.Ui.Motion.CUiAnimationPlay.Read(files.Set.Animations["both"].Props.All.Count > 0
				? new OpenHOI3.Content.Ui.Values.CUiValue { Text = "both", Form = OpenHOI3.Content.Ui.Values.EUiValueForm.Text } : null, files.Look(theme))!;
			return (spec.Parts[0].Motion.Time, spec.Parts[0].Motion.Delay, spec.Parts[1].Motion.Time);
		}
		Assert.Equal((0.2, 0.1, 0.3), Times("t"));
		Assert.Equal((0.4, 0.2, 0.6), Times("slow"));
	}

	[Fact]
	public void Words_that_hardly_stand_out_from_their_plate_are_told()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { colour = { page = "#000000" ink = "#FFFFFF" } } }
			style = { name = "light" layers = { body = { kind = fill colour = "#EEEEEE" } } }
			window = { name = "w" column = { width = 200
				label = { name = "on_page" text = "ab" size = 20 colour = @colour.ink }
				column = { style = light width = fill label = { name = "on_light" text = "ab" size = 20 colour = @colour.ink } }
			} }
			""");
		(CUiTree tree, OpenHOI3.Interface.Ui.Layout.CUiLayoutBuilder builder, OpenHOI3.Interface.Ui.Layout.CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		CUiLook look = files.Look();
		var list = new OpenHOI3.Interface.Ui.Draw.CUiDrawListBuilder(tree, root, builder.Styles, look) { Words = node => node.Props.Text("text") }.Build();
		Assert.Equal(new[] { "on_light" }, OpenHOI3.Interface.Ui.Check.CUiContrast.Read(tree, list, look, 3).Select(finding => finding.Name));
		Assert.Equal(21, OpenHOI3.Interface.Ui.Check.CUiContrast.Ratio(CUiRgba.White, CUiRgba.Black), 6);
	}

	/// <summary>The mouse cursors a theme names, or its nearest parent that names any (<c>docs/mechanics/cursors.md</c>, section 5).</summary>
	[Theory]
	[InlineData("plain", "")]
	[InlineData("field", "gfx/openhoi/cursors/field")]
	[InlineData("field_dark", "gfx/openhoi/cursors/field")]
	[InlineData("old", "original")]
	public void A_theme_has_the_cursors_it_names_or_its_parents(string theme, string cursors)
	{
		var files = new UiFiles("""
			requires = { theme_cursors }
			theme = { name = "plain" default = yes }
			theme = { name = "field" parent = "plain" cursors = "gfx/openhoi/cursors/field" }
			theme = { name = "field_dark" parent = "field" }
			theme = { name = "old" parent = "field" cursors = "original" }
			""");
		Assert.Equal(cursors, CUiLook.Resolve(files.Set, new Dictionary<string, string> { ["theme"] = theme }).Cursors);
	}

	/// <summary>Manpower outside the top bar: as the bar has it, where neither the theme nor a parent keeps the original's.</summary>
	[Theory]
	[InlineData("plain", false)]
	[InlineData("old", true)]
	[InlineData("old_dark", true)]
	[InlineData("new", false)]
	public void A_theme_may_keep_the_originals_figures_of_manpower(string theme, bool asWritten)
	{
		var files = new UiFiles("""
			requires = { theme_manpower }
			theme = { name = "plain" default = yes }
			theme = { name = "old" parent = "plain" manpower = as_written }
			theme = { name = "old_dark" parent = "old" }
			theme = { name = "new" parent = "old" manpower = as_top_bar }
			""");
		Assert.Equal(asWritten, CUiLook.Resolve(files.Set, new Dictionary<string, string> { ["theme"] = theme }).ManpowerAsWritten);
	}

	private static readonly UiFiles Nations = new("""
		theme = { name = "dark" default = yes tokens = { colour = { ink = "#000001" } } }
		theme = { name = "poster" parent = "dark" prepare = { "gfx/a.png" "gfx/b.png" } by_nation = { SOV = brick den = brick FRA = nowhere } tokens = { colour = { ink = "#0000FF" } } }
		theme = { name = "brick" parent = "poster" offered = no tokens = { colour = { ink = "#FF0000" } } }
		""");

	[Theory]
	[InlineData("poster", "", "poster")]           // nobody plays: the front end
	[InlineData("poster", "SOV", "brick")]
	[InlineData("poster", "DEN", "brick")]         // a tag in either case
	[InlineData("poster", "ENG", "poster")]        // a nation it names none for
	[InlineData("poster", "FRA", "poster")]        // one that is declared by nobody
	[InlineData("dark", "SOV", "dark")]            // another theme's nations are not this one's
	[InlineData("", "SOV", "dark")]
	public void A_theme_may_have_another_in_its_place_while_a_nation_is_played(string chosen, string nation, string worn)
	{
		CUiLook look = CUiLook.Resolve(Nations.Set, new Dictionary<string, string> { ["theme"] = chosen }, nation: nation);
		Assert.Equal(worn, look.Theme);
	}

	[Theory]
	[InlineData("old", "compact", 1.0, "compact")]
	[InlineData("old", "compact", 0.75, "default")]     // its small words could not be read there
	[InlineData("older", "compact", 0.75, "default")]   // and its children's
	[InlineData("plain", "compact", 0.75, "compact")]   // another theme's is as it was
	[InlineData("old", "default", 0.75, "default")]
	public void A_theme_may_have_a_density_only_where_a_unit_is_drawn_large_enough(string theme, string density, double scale, string had)
	{
		var files = new UiFiles("""
			density = { name = "compact" tokens = { size = { gap = 8 } } }
			theme = { name = "plain" tokens = { size = { gap = 16 } } }
			theme = { name = "old" parent = "plain" density = { name = "compact" least_scale = 0.9 tokens = { size = { gap = 4 } } } }
			theme = { name = "older" parent = "old" }
			""");
		CUiLook look = CUiLook.Resolve(files.Set, new Dictionary<string, string> { ["theme"] = theme, ["density"] = density }, 1920, files.Problems.Add, scale: scale);
		files.NoProblems();
		Assert.Equal(had, look.Density);
		Assert.True(look.TurnsAt(1, 0.75));
		Assert.False(look.TurnsAt(1, 0.95));
	}

	[Theory]
	[InlineData("plain", 1800, "small")]
	[InlineData("old", 1800, "compact")]     // its pages stand on that canvas as they are
	[InlineData("older", 1800, "compact")]   // and its children's
	[InlineData("old", 1500, "small")]
	public void A_theme_may_have_the_density_of_a_small_canvas_on_a_smaller_one_only(string theme, double canvas, string had)
	{
		var files = new UiFiles("""
			density = { name = "compact" tokens = { size = { gap = 8 } } }
			density = { name = "small" parent = "compact" offered = no below = 1900 tokens = { size = { gap = 2 } } }
			theme = { name = "plain" tokens = { size = { gap = 16 } } }
			theme = { name = "old" parent = "plain" density = { name = "small" below = 1600 tokens = { size = { gap = 1 } } } }
			theme = { name = "older" parent = "old" }
			""");
		CUiLook look = CUiLook.Resolve(files.Set, new Dictionary<string, string> { ["theme"] = theme, ["density"] = "compact" }, canvas, files.Problems.Add);
		files.NoProblems();
		Assert.Equal(had, look.Density);
	}

	[Theory]
	[InlineData("plain", 26)]
	[InlineData("old", 27.6)]     // its own row, in its own figure
	[InlineData("older", 27.6)]
	public void A_rows_height_before_it_is_laid_out_is_that_of_the_looks_own_declaration(string theme, double height)
	{
		var files = new UiFiles("""
			theme = { name = "plain" tokens = { size = { row = 26 } } }
			theme = { name = "old" parent = "plain" tokens = { size = { u = 1.2 } } }
			theme = { name = "older" parent = "old" }
			window = { name = "entry" height = @size.row free = { width = fill } }
			window = { name = "entry" theme = old height = "23 * @size.u" free = { width = fill } }
			window = { name = "placed" place = { left = 0 top = 0 } height = 20 free = { width = fill } }
			window = { name = "filled" height = fill free = { width = fill } }
			""");
		CUiLook look = CUiLook.Resolve(files.Set, new Dictionary<string, string> { ["theme"] = theme }, 1920, files.Problems.Add);
		Assert.Equal(height, look.OwnHeightOf("entry", null)!.Value, 6);
		Assert.Null(look.OwnHeightOf("placed", null));
		Assert.Null(look.OwnHeightOf("filled", null));
		Assert.Null(look.OwnHeightOf("nowhere", null));
		files.NoProblems();
	}

	[Fact]
	public void One_that_is_only_a_nations_is_not_in_the_options_and_one_nobody_declares_is_told()
	{
		Assert.Equal(new[] { "dark", "poster" }, OpenHOI3.Interface.Screens.CInterfaceLookRow.Themes(Nations.Set));
		Assert.Contains(Nations.Problems, problem => problem.Contains("`nowhere`"));
	}

	[Fact]
	public void The_pictures_a_theme_has_read_while_a_game_loads_are_its_childrens_too()
	{
		Assert.Equal(new[] { "gfx/a.png", "gfx/b.png" }, Nations.Look("brick").Prepared);
		Assert.Empty(Nations.Look("dark").Prepared);
	}
}
