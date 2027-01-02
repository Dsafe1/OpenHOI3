using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// What the in-game interface's face needed of the language (<c>docs/mechanics/uilanguage.md</c>, 24): a side notched, a shape
/// eased, one of several frames asked, a layer faded or pulsing by itself, a rolling digit lit in its own colour.
/// </summary>
public class UiHudFaceTests
{
	private const string Files = """
		style = {
			name = "pip"
			layers = { body = { kind = fill colour = "#202020" } lamp = { kind = fill colour = "#FF0000" alpha = 0 } }
			when = { of = "clock" frame = { 2 3 } shape = { cut = { upper_right = 5 lower_right = 5 } notch = { left = 4 } } }
			transition = { time = 1 }
		}
		window = { name = "topbar" row = {
			label = { name = "swell" style = pip width = 20 height = 10 animate = { kind = pulse from = 0.4 to = 1 time = 2 } }
			label = { name = "lamp" style = pip width = 20 height = 10 animate = { on = shown kind = fade layer = lamp from = 1 to = 0 time = 2 } }
		} }
		""";

	private static (CUiTree Tree, CUiLayoutBuilder Layout, CUiBox Root, UiFiles Files) Laid(int frame)
	{
		var files = new UiFiles(Files);
		var conditions = new CUiConditionSet(files.Look());
		conditions.Frames["clock"] = frame;
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["topbar"], conditions, files.Problems.Add);
		var layout = new CUiLayoutBuilder(new CUiStyleSheet(files.Look()), conditions);
		CUiBox root = layout.Build(tree);
		CUiLayout.Run(root, new CUiLayoutOptions(UiLayoutTests.Measure), 1920, 1080);
		files.NoProblems();
		return (tree, layout, root, files);
	}

	[Fact]
	public void A_block_is_an_arrow_in_either_of_the_frames_and_eases_into_it()
	{
		CUiStyleSheet Sheet(UiFiles files) => new(files.Look());
		var (tree, one, _, files) = Laid(1);
		int id = tree.Find("lamp")!.Id;
		Assert.True(one.Styles[id].Shape.IsRectangle);
		CUiComputedStyle arrow = Laid(3).Layout.Styles[id];
		Assert.Equal(4, arrow.Shape.NotchLeft);
		Assert.Equal(6, arrow.Shape.Outline(new CUiRect(0, 0, 9, 10)).Count + (arrow.Shape.CutUpperRight == 5 ? -1 : 0));
		var tween = new CUiStyleTween(one.Styles[id]);
		tween.Aim(arrow, new System.Collections.Generic.HashSet<string>(), 0);
		Assert.Equal(2, tween.At(0.5).Shape.NotchLeft, 6);
		Assert.True(tween.Done(1.01));
		Assert.NotNull(Sheet(files));
	}

	[Fact]
	public void A_pulse_is_a_group_of_the_renderers_and_nothing_is_painted_again_for_it()
	{
		var (tree, layout, root, files) = Laid(1);
		int id = tree.Find("swell")!.Id;
		CUiAnimationPlay.Spec spec = CUiAnimationPlay.Read(tree.Find("swell")!.Props.Every("animate").Single(), files.Look())!;
		var pulse = CUiPulse.Of(spec, 10, files.Look());
		Assert.Equal(0.4, pulse.Single().At(10), 9);
		Assert.Equal(1.0, pulse.Single().At(11), 9);
		Assert.Equal(0.4, pulse.Single().At(12), 9);
		var list = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()) { Pulses = node => node == id ? pulse : null }.Build();
		CUiCanvasItem group = CUiCanvasPlan.Build(list.Commands).Walk().Single(item => item.Effect?.Pulse is not null);
		Assert.Single(group.Children.SelectMany(child => child.Commands));
	}

	[Fact]
	public void A_layer_fades_by_itself_and_one_with_no_alpha_is_not_drawn()
	{
		var (tree, layout, root, files) = Laid(1);
		int id = tree.Find("lamp")!.Id;
		CUiAnimationPlay.Spec spec = CUiAnimationPlay.Read(tree.Find("lamp")!.Props.Every("animate").Single(), files.Look())!;
		CUiDrawPolygon? Lamp(double? at) => new CUiDrawListBuilder(tree, root, layout.Styles, files.Look())
		{
			Motion = node => at is { } seconds && node == id ? CUiAnimationPlay.Sample(spec, seconds, new CUiRect(0, 0, 20, 10), files.Look()) : null,
		}.Build().Before(id).OfType<CUiDrawPolygon>().SingleOrDefault(polygon => polygon.Layer == "lamp");
		Assert.Equal(1, Lamp(0)!.Colour.A, 6);
		Assert.Equal(0.5, Lamp(1)!.Colour.A, 6);
		Assert.Null(Lamp(null));
	}

	[Fact]
	public void A_rolling_digit_keeps_the_colour_its_text_gave_it()
	{
		Assert.Equal("\u00a7R5", CUiValueText.Coloured(new CUiTextUnit("5", 'R')));
		var cell = new CUiRollChar(new CUiTextUnit("5", 'R'), new CUiTextUnit("4", 'R'), 0.5, true);
		Assert.Equal(0.5, cell.Lit, 9);
		Assert.Equal(0, (cell with { Turned = 1 }).Lit, 9);
	}

	[Fact]
	public void A_node_gives_its_styles_layers_keys_of_its_own_a_templates_parameter_in_them()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { colour = { olive = "#8F9E57" } } }
			style = { name = "hue" layers = { wash = { kind = fill colour = "#000000" alpha = 0.5 } } hover = { wash = { alpha = 1 } } }
			template = { name = "tab" params = { hue } label = { name = "tab" style = hue width = 10 height = 10
				layers = { wash = { colour = "alpha($hue$, 0.5)" } } } }
			window = { name = "w" row = { use = { template = tab hue = @colour.olive } } }
			""");
		var conditions = new CUiConditionSet(files.Look());
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], conditions, files.Problems.Add);
		var sheet = new CUiStyleSheet(files.Look());
		CUiTreeNode tab = tree.Find("tab")!;
		CUiComputedLayer rest = sheet.Compute("hue", null, conditions, tab).Layers.Single();
		Assert.Equal((0x8F / 255.0, 0.5, 0.5), (rest.Colour.R, rest.Colour.A, rest.Alpha));
		CUiComputedLayer lit = sheet.Compute("hue", new System.Collections.Generic.HashSet<string> { "hover" }, conditions, tab).Layers.Single();
		Assert.Equal((0x8F / 255.0, 1.0), (lit.Colour.R, lit.Alpha));
		files.NoProblems();
	}

	[Fact]
	public void Words_that_show_their_changes_are_drawn_by_an_item_of_their_own()
	{
		var plan = CUiCanvasPlan.Build(new CUiDrawCommand[]
		{
			Words(1), new CUiDrawSeam(2), Words(2), Words(2), new CUiDrawSeam(2), Words(3), Words(4),
		});
		Assert.Equal(new[] { 1, 2, 2 }, plan.Children.Select(item => item.Commands.Count));

		static CUiDrawText Words(int node) => new(node, "1", new CUiRect(0, 0, 9, 9), CUiTextStyle.Default, 12, 1, CUiRgba.White);
	}
}
