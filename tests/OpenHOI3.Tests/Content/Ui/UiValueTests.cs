using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>Values as section 7 of <c>docs/mechanics/uilanguage.md</c> writes them: colours with alpha, lengths, tokens, expressions, edges, bindings.</summary>
public class UiValueTests
{
	/// <summary>A style whose one fill layer is given these keys, read alone; the layer's keys.</summary>
	private static CUiProps Layer(UiFixture fixture, string keys)
	{
		CUiFile file = fixture.Read($"style = {{ name = s layers = {{ body = {{ kind = fill {keys} }} }} }}");
		return Assert.Single(Assert.Single(file.Styles).Layers).Props;
	}

	[Theory]
	[InlineData("colour = \"#B81712\"", 0xB8, 0x17, 0x12, 255)]
	[InlineData("colour = \"#0505069E\"", 0x05, 0x05, 0x06, 0x9E)]
	[InlineData("colour = \"#b81712\"", 0xB8, 0x17, 0x12, 255)]
	[InlineData("colour = { 184 23 18 }", 184, 23, 18, 255)]
	[InlineData("colour = { 184 23 18 128 }", 184, 23, 18, 128)]
	[InlineData("color = { 1 2 3 4 }", 1, 2, 3, 4)]
	public void A_colour_is_read_in_its_three_notations_with_its_alpha(string written, int r, int g, int b, int a)
	{
		var fixture = new UiFixture();
		CUiValue colour = Layer(fixture, written).Get("colour")!;
		fixture.NoProblems();
		Assert.Equal(EUiValueForm.Colour, colour.Form);
		Assert.Equal(new CUiColour((byte)r, (byte)g, (byte)b, (byte)a), colour.Colour);
	}

	[Fact]
	public void A_colour_component_out_of_range_is_reported_and_held()
	{
		var fixture = new UiFixture();
		CUiValue colour = Layer(fixture, "colour = { 300 0 0 }").Get("colour")!;
		Assert.Equal(255, colour.Colour.R);
		Assert.Equal("test.ui:1: `colour`'s red `300` is not a whole number 0 to 255; held to 255", fixture.Single("red"));
	}

	[Theory]
	[InlineData("colour = \"#12345\"", "`#12345` is not a colour")]
	[InlineData("colour = { 1 2 }", "three or four whole numbers")]
	[InlineData("colour = @size.gap", "`@size.gap` is a size token, where `colour` wants a colour")]
	[InlineData("colour = \"min(1, 2)\"", "comes to a figure, where a colour is wanted")]
	[InlineData("colour = \"mix(@colour.a, 0.5)\"", "mix takes 3 arguments, not 2")]
	public void A_colour_written_wrong_is_reported_and_passed_over(string written, string report)
	{
		var fixture = new UiFixture();
		CUiProps layer = Layer(fixture, written);
		Assert.Null(layer.Get("colour"));
		Assert.Contains("passed over", fixture.Single(report));
	}

	[Fact]
	public void A_token_reference_keeps_its_group_and_name_and_color_is_read_as_colour()
	{
		var fixture = new UiFixture();
		CUiValue colour = Layer(fixture, "colour = @color.accent").Get("colour")!;
		fixture.NoProblems();
		Assert.Equal(EUiValueForm.Token, colour.Form);
		Assert.Equal(new CUiTokenRef("colour", "accent"), colour.Token);
	}

	[Fact]
	public void An_unknown_token_group_is_reported_with_the_nearest()
	{
		var fixture = new UiFixture();
		Layer(fixture, "colour = @colur.accent");
		Assert.Contains("no token group is called `colur`; did you mean `colour`?", fixture.Single("colur"));
	}

	[Fact]
	public void Lengths_are_units_fill_fit_shares_tokens_and_expressions()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read("""
			window = {
				name = w
				column = {
					spacer = { width = 12 height = fill }
					spacer = { width = fit height = 40% }
					spacer = { width = @size.gap height = "minimap.left - @size.gap" }
					spacer = { width = host.top height = "max(10, parent.width / 2)" }
				}
			}
			""");
		fixture.NoProblems();
		CUiNode[] spacers = Assert.Single(Assert.Single(file.Windows).Content).Children.ToArray();
		Assert.Equal(EUiValueForm.Number, spacers[0].Props.Get("width")!.Form);
		Assert.Equal(EUiValueForm.Fill, spacers[0].Props.Get("height")!.Form);
		Assert.Equal(EUiValueForm.Fit, spacers[1].Props.Get("width")!.Form);
		Assert.Equal(40, spacers[1].Props.Get("height")!.Number);
		Assert.Equal(EUiValueForm.Percent, spacers[1].Props.Get("height")!.Form);
		Assert.Equal("size", spacers[2].Props.Get("width")!.Token!.Group);
		CUiExpr minus = spacers[2].Props.Get("height")!.Expression!;
		Assert.Equal(EUiExprKind.Subtract, minus.Kind);
		Assert.Equal("minimap", minus.Operands[0].Name);
		Assert.Equal("left", minus.Operands[0].Edge);
		Assert.Equal(EUiExprKind.Anchor, spacers[3].Props.Get("width")!.Expression!.Kind);
		Assert.Equal("max", spacers[3].Props.Get("height")!.Expression!.Name);
	}

	[Theory]
	[InlineData("width = filll", "`width` wants a length, not `filll`; did you mean `fill`?")]
	[InlineData("width = \"parent.widht\"", "'parent' has no 'widht'")]
	[InlineData("width = \"screen.left - \"", "does not parse: the expression ends early")]
	[InlineData("width = \"lerp(1, 2)\"", "no function is called 'lerp'")]
	[InlineData("width = \"pointr.x\"", "no anchor is called 'pointr'")]
	[InlineData("width = \"#FFFFFF\"", "comes to a colour, where a figure is wanted")]
	public void A_length_that_does_not_read_is_reported_with_why(string written, string report)
	{
		var fixture = new UiFixture();
		fixture.Read($"window = {{ name = w spacer = {{ {written} }} }}");
		Assert.Contains("passed over", fixture.Single(report));
	}

	[Fact]
	public void Edges_are_one_two_or_four_lengths_never_three()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read("""
			window = { name = w
				row = { pad = 10 }
				row = { pad = { @size.margin 12 } }
				row = { pad = { 4 12 8 12 } }
				row = { pad = { 1 2 3 } }
			}
			""");
		CUiNode[] rows = Assert.Single(file.Windows).Content.ToArray();
		Assert.Equal(4, rows[0].Props.Get("pad")!.Edges()!.Length);
		CUiValue[] two = rows[1].Props.Get("pad")!.Edges()!;
		Assert.Equal("margin", two[0].Token!.Name);
		Assert.Equal(12, two[1].Number);
		Assert.Equal("margin", two[2].Token!.Name);
		Assert.Equal(8, rows[2].Props.Get("pad")!.Edges()![2].Number);
		Assert.Null(rows[3].Props.Get("pad"));
		Assert.Equal("test.ui:5: `pad` is one, two or four lengths, not three; passed over", fixture.Single("pad"));
	}

	[Fact]
	public void A_binding_names_a_source_and_formats_of_the_registrys()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read("""
			window = { name = w
				label = { text = "[loc:OPENHOI_FOCUS_[item.key]] [data.focus.days|whole]" }
				label = { text = "[elemnt:x.plain] [element:x.plian] [data.y|sined] [data.z|ramp]" }
			}
			""");
		CUiNode[] labels = Assert.Single(file.Windows).Content.ToArray();
		CUiValue text = labels[0].Props.Get("text")!;
		Assert.Equal(new[] { "loc", "item", "data" }, text.Bindings.Select(binding => binding.Source));
		Assert.Equal("whole", text.Bindings[2].Formats[0].Format);
		Assert.Contains("no source is called 'elemnt'; did you mean `element`?", fixture.Single("elemnt"));
		Assert.Contains("element gives no 'plian'", fixture.Single("plian"));
		Assert.Contains("no format is called 'sined'; did you mean `signed`?", fixture.Single("sined"));
		Assert.Contains("ramp takes a name, as 'ramp:threat'", fixture.Single("[data.z|ramp]"));
	}

	[Fact]
	public void A_binding_stands_only_where_its_key_may_be_bound()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read("""
			window = { name = w
				meter = { value = "[data.share]" }
				spacer = { width = "[data.width]" }
			}
			""");
		CUiNode[] nodes = Assert.Single(file.Windows).Content.ToArray();
		Assert.Equal(EUiValueForm.Binding, nodes[0].Props.Get("value")!.Form);
		Assert.Null(nodes[1].Props.Get("width"));
		Assert.Contains("`width` may not be bound", fixture.Single("width"));
	}

	[Fact]
	public void A_figure_out_of_its_range_is_reported_and_held_to_it()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read("window = { name = w\n meter = { count = 80 opacity = -1 } }");
		CUiNode meter = Assert.Single(Assert.Single(file.Windows).Content);
		Assert.Equal(64, meter.Props.Get("count")!.Number);
		Assert.Equal(0, meter.Props.Get("opacity")!.Number);
		Assert.Equal("test.ui:2: `count = 80` is out of its range, 1 to 64; held to 64", fixture.Single("count"));
		fixture.Single("`opacity = -1` is out of its range, 0 to 1; held to 0");
	}

	[Fact]
	public void A_word_not_of_its_key_is_reported_with_the_words_there_are()
	{
		var fixture = new UiFixture();
		fixture.Read("window = { name = w\n row = { justify = centr } }");
		Assert.Equal("test.ui:2: `centr` is not a word of `justify`; the words are start, centre, end, between; did you mean " +
			"`centre`?; passed over", fixture.Single("centr"));
	}

	private const int Far = 20_000;

	private static string Times(string text, int count) => string.Concat(Enumerable.Repeat(text, count));

	/// <summary>A stack run out ends the process, which nothing catches: an expression far past the limits is a report.</summary>
	[Theory]
	[InlineData("(", "1", ")", "nested more than 200 deep")]
	[InlineData("-", "1", "", "nested more than 200 deep")]
	[InlineData("max(1, ", "1", ")", "nested more than 200 deep")]
	[InlineData("1 + ", "1", "", "more than 300 operators in one expression")]
	[InlineData("1 * ", "1", "", "more than 300 operators in one expression")]
	public void An_expression_too_deep_or_too_long_is_reported_and_ends_nothing(string open, string inner, string close, string said)
	{
		var fixture = new UiFixture();
		string text = "window = { name = w\n spacer = { width = \"" + Times(open, Far) + inner + Times(close, Far) + "\" } }";

		CUiFile file = Small.Stack(() => fixture.Read(text));

		Assert.Contains(said, fixture.Single("width"));
		Assert.Null(Assert.Single(Assert.Single(file.Windows).Content).Props.Get("width"));
	}

	[Fact]
	public void Bindings_nested_too_deep_are_reported_and_end_nothing()
	{
		var fixture = new UiFixture();
		string text = "window = { name = w\n label = { text = \"" + Times("[data.", Far) + "a" + Times("]", Far) + "\" } }";

		Small.Stack(() => fixture.Read(text));

		fixture.Single("bindings nested more than 50 deep");
	}
}
