using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// Styles computed through their parents, a theme's own styles, states (disabled before all), whens and a node's own
/// keys (<c>docs/mechanics/uilanguage.md</c>, section 9).
/// </summary>
public class UiStyleTests
{
	private const string Key = """
		theme = {
			name = "t"
			tokens = {
				colour = { key = "#18191BF7" lit = "#ED291F" white = "#F2EDE3" off = "#4D4D54" rest = "#BEC2C9" }
				size = { cut_key = 5 }
				font = { mono = { file = "gfx/fonts/bi_mono.ttf" } }
				text = { label = { font = mono size = 11 spacing = 1 case = upper colour = @colour.rest } }
				motion = { state = { approach = 12 } }
				sound = { press = "click" }
			}
		}
		style = {
			name = "key"
			shape = { cut = { lower_right = @size.cut_key } }
			layers = {
				under = { kind = shadow offset = { 0 2 } colour = "#00000059" }
				body  = { kind = fill colour = @colour.key }
				top   = { kind = line side = top colour = "#FFFFFF0F" }
				foot  = { kind = line side = bottom colour = "alpha(@colour.lit, 0.18)" }
			}
			text = { as = @text.label align = centre fit = shrink least = 7 }
			pad = { 0 6 }
			hover    = { lift = 1.5 body = { colour = "mix(@colour.key, #261A17, 1)" } foot = { colour = "alpha(@colour.lit, 0.88)" }
						 text = { colour = @colour.white } }
			held     = { lift = -1 }
			chosen   = { body = { colour = "#2B1310FA" } foot = { colour = "alpha(@colour.lit, 0.9)" } text = { colour = @colour.white } }
			disabled = { body = { colour = "#0F0F11E6" } foot = { kind = none } text = { colour = @colour.off } }
			transition = @motion.state
			sound = { press = @sound.press }
		}
		""";

	private static HashSet<string> States(params string[] states) => new(states);

	private static CUiRgba Hex(string hex)
	{
		Assert.True(OpenHOI3.Content.Ui.Values.CUiColour.TryParseHex(hex, out var colour));
		return CUiRgba.From(colour);
	}

	[Fact]
	public void A_style_at_rest_has_its_shape_layers_words_pad_transition_and_sounds()
	{
		var files = new UiFiles(Key);
		var sheet = new CUiStyleSheet(files.Look());
		CUiComputedStyle rest = sheet.Compute("key");
		files.NoProblems();
		Assert.Equal(5, rest.Shape.CutLowerRight);
		Assert.Equal(0, rest.Shape.CutUpperLeft);
		Assert.Equal(new[] { "under", "body", "top", "foot" }, rest.Layers.Select(layer => layer.Name));
		Assert.Equal((0.0, 2.0), rest.Layers[0].Offset);
		Assert.Equal(Hex("#18191BF7"), rest.Layers[1].Colour);
		Assert.True(rest.Layers[3].Colour.Near(Hex("#ED291F").TimesAlpha(0.18)));
		Assert.Equal(new CUiEdges(0, 6, 0, 6), rest.Pad);
		Assert.Equal(11, rest.Text.Size);
		Assert.Equal(EUiTextAlign.Centre, rest.Text.Align);
		Assert.Equal(EUiTextFit.Shrink, rest.Text.Fit);
		Assert.Equal(7, rest.Text.Least);
		Assert.True(rest.Text.Upper);
		Assert.Equal("gfx/fonts/bi_mono.ttf", rest.Text.Font.File);
		Assert.Equal(Hex("#BEC2C9"), rest.Text.Colour);
		Assert.Equal(12, rest.Transition.Approach);
		Assert.Equal("click", rest.Sounds["press"]);
	}

	[Fact]
	public void A_later_state_stands_before_an_earlier_and_disabled_before_all()
	{
		var files = new UiFiles(Key);
		var sheet = new CUiStyleSheet(files.Look());
		CUiComputedStyle hover = sheet.Compute("key", States("hover"));
		Assert.Equal(1.5, hover.Lift);
		Assert.True(hover.Layers[1].Colour.Near(Hex("#261A17")));
		CUiComputedStyle both = sheet.Compute("key", States("chosen", "hover"));
		Assert.Equal(Hex("#2B1310FA"), both.Layers[1].Colour);       // chosen is written after hover
		Assert.Equal(1.5, both.Lift);                                  // and keeps what it does not change
		CUiComputedStyle disabled = sheet.Compute("key", States("disabled", "hover", "chosen"));
		Assert.Equal(Hex("#0F0F11E6"), disabled.Layers[1].Colour);
		Assert.DoesNotContain(disabled.Layers, layer => layer.Name == "foot");   // `kind = none` takes it away
		Assert.Equal(Hex("#4D4D54"), disabled.Text.Colour);
		Assert.Equal("style key, disabled", disabled.From["layer.body"]);
	}

	[Fact]
	public void A_child_style_lays_its_keys_over_its_parents_and_its_hover_over_the_parents_hover()
	{
		var files = new UiFiles(Key + """
			style = { name = "key_red" parent = "key" layers = { body = { colour = "#FF0000" } glow = { kind = glow reach = 4 } }
					  hover = { body = { colour = "#00FF00" } } }
			""");
		var sheet = new CUiStyleSheet(files.Look());
		CUiComputedStyle rest = sheet.Compute("key_red");
		Assert.Equal(new[] { "under", "body", "top", "foot", "glow" }, rest.Layers.Select(layer => layer.Name));
		Assert.Equal(Hex("#FF0000"), rest.Layers[1].Colour);
		Assert.Equal("fill", rest.Layers[1].Kind);
		CUiComputedStyle hover = sheet.Compute("key_red", States("hover"));
		Assert.Equal(Hex("#00FF00"), hover.Layers[1].Colour);
		Assert.Equal(1.5, hover.Lift);
		Assert.Equal(new[] { "key", "key_red" }, sheet.Chain("key_red").Select(style => style.Name));
	}

	[Fact]
	public void A_themes_own_style_stands_before_the_top_levels_and_its_parent_of_its_own_name_is_the_next_behind_it()
	{
		var files = new UiFiles("""
			theme = { name = "base" }
			theme = { name = "amber" parent = "base"
				style = { name = "plate" parent = "plate" layers = { body = { colour = "#C07A14" } } } }
			style = { name = "plate" pad = 4 layers = { body = { kind = fill colour = "#101010" } } }
			""");
		CUiComputedStyle amber = new CUiStyleSheet(files.Look("amber")).Compute("plate");
		Assert.Equal(Hex("#C07A14"), amber.Layers.Single().Colour);
		Assert.Equal(CUiEdges.All(4), amber.Pad);
		CUiComputedStyle plain = new CUiStyleSheet(files.Look("base")).Compute("plate");
		Assert.Equal(Hex("#101010"), plain.Layers.Single().Colour);
	}

	[Fact]
	public void A_nodes_own_words_stand_over_its_style_and_its_states_over_both()
	{
		var files = new UiFiles(Key + """
			window = { name = "w" row = { key = { name = "k" style = key colour = "#123456" align = right size = 15 } } }
			""");
		var conditions = new CUiConditionSet(files.Look());
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], conditions, files.Problems.Add);
		CUiTreeNode key = tree.Find("k")!;
		var sheet = new CUiStyleSheet(files.Look());
		CUiComputedStyle rest = sheet.Compute("key", null, conditions, key);
		Assert.Equal(Hex("#123456"), rest.Text.Colour);
		Assert.Equal(EUiTextAlign.Right, rest.Text.Align);       // on a node that writes words, align is the words'
		Assert.Equal(15, rest.Text.Size);
		Assert.Equal(Hex("#F2EDE3"), sheet.Compute("key", States("hover"), conditions, key).Text.Colour);
	}

	[Fact]
	public void A_styles_when_sets_its_keys_while_it_holds()
	{
		var files = new UiFiles("""
			style = { name = "badge" layers = { body = { kind = fill colour = "#000000" } }
					  when = { of = "faction_symbol_button" frame = 2 body = { colour = "#FFFFFF" } } }
			""");
		var sheet = new CUiStyleSheet(files.Look());
		var conditions = new CUiConditionSet(files.Look());
		Assert.Equal(CUiRgba.Black, sheet.Compute("badge", null, conditions).Layers[0].Colour);
		conditions.Frames["faction_symbol_button"] = 2;
		Assert.Equal(CUiRgba.White, sheet.Compute("badge", null, conditions).Layers[0].Colour);
	}

	[Fact]
	public void Figures_are_tabular_where_a_roll_stands_and_a_bound_colour_is_read_through_its_ramp()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { colour = { dim = "#000000" warn = "#FFFFFF" } }
					  ramp = { name = threat at = { 0 @colour.dim } at = { 10 @colour.warn } } }
			style = { name = "figure" text = { size = 12 } change = { kind = roll } }
			style = { name = "threat" layers = { body = { kind = fill colour = "[element:threat.plain|ramp:threat]" } } }
			""");
		var sources = new Sources { ["element:threat.plain"] = "5" };
		var sheet = new CUiStyleSheet(files.Look(), sources);
		Assert.True(sheet.Compute("figure").Text.Tabular);
		CUiRgba half = sheet.Compute("threat").Layers[0].Colour;
		Assert.True(half.Near(new CUiRgba(0.5, 0.5, 0.5, 1)));
		files.NoProblems();
	}

	private sealed class Sources : Dictionary<string, string>, OpenHOI3.Interface.Ui.Bindings.IUiSources
	{
		public string? Value(string source, string path) => TryGetValue($"{source}:{path}", out string? value) ? value : null;
	}
}
