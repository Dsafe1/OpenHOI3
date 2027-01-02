using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// What the intelligence screen's page needed of the language (<c>docs/mechanics/uilanguage.md</c>, 24): two windows put in one
/// each asking for its own element of a name, a shape that leans, blocks in their style's shape with an edge, a value given
/// to an icon drawn as a meter, colours too dark to be seen lightened, and a grid's columns counted by a token.
/// </summary>
public class UiIntelligencePageTests
{
	/// <summary>Answers by the window that asks, as the client's do.</summary>
	private sealed class Sources : IUiSources
	{
		private readonly Dictionary<string, string> _values;
		private readonly string _window;

		public Sources(Dictionary<string, string> values, string window = "")
		{
			_values = values;
			_window = window;
		}

		public IUiSources Within(string window) => new Sources(_values, window);

		public string? Value(string source, string path) =>
			_values.TryGetValue($"{_window}/{path}", out string? own) ? own : _values.GetValueOrDefault(path);
	}

	private static List<CUiDrawPolygon> Polygons(UiFiles files, string node, Dictionary<string, string>? values = null)
	{
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		return new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()) { Sources = new Sources(values ?? new()) }.Build()
			.Before(tree.Find(node)!.Id).OfType<CUiDrawPolygon>().ToList();
	}

	[Fact]
	public void A_window_put_in_another_reads_its_own_element_of_a_name()
	{
		var files = new UiFiles("""
			window = { name = "w" row = { window = { name = "ours" } window = { name = "theirs" } } }
			window = { name = "ours" row = { meter = { name = "a" width = 100 height = 4 value = "[element:spies.value]" colours = { "#FF0000" "#000000" } } } }
			window = { name = "theirs" row = { meter = { name = "b" width = 100 height = 4 value = "[element:spies.value]" colours = { "#FF0000" "#000000" } } } }
			""");
		var values = new Dictionary<string, string> { ["ours/spies.value"] = "0.25", ["theirs/spies.value"] = "0.75" };
		double Lit(string node) => Polygons(files, node, values).Last().Points.Max(point => point.X) - Polygons(files, node, values).Last().Points.Min(point => point.X);
		Assert.Equal(25, Lit("a"), 3);
		Assert.Equal(75, Lit("b"), 3);
	}

	private sealed class Asked : IUiConditions
	{
		public string Window { get; init; } = "";

		public IUiConditions Within(string window) => new Asked { Window = window };

		public bool Is(string axis, string name) => false;

		public double CanvasWidth => 1920;

		public bool InState(string element, string state) => false;

		public int Frame(string element) => Window == "theirs" ? 2 : 1;

		public int Rows(string element) => 0;

		public bool Shows(string element) => false;

		public string? Fact(string name) => null;

		public bool Data(string path) => false;

		public bool IsOpen(string what, string name) => false;
	}

	[Fact]
	public void A_condition_asks_from_inside_the_window_it_is_written_in()
	{
		var files = new UiFiles("""
			window = { name = "w" row = { window = { name = "ours" } window = { name = "theirs" } } }
			window = { name = "ours" row = { rule = { name = "a" when = { of = "tab" frame = 2 opacity = 0 } } } }
			window = { name = "theirs" row = { rule = { name = "b" when = { of = "tab" frame = 2 opacity = 0 } } } }
			""");
		(CUiTree tree, _, _) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		Assert.False(tree.Find("a")!.EffectiveProps(new Asked()).Has("opacity"));
		Assert.True(tree.Find("b")!.EffectiveProps(new Asked()).Has("opacity"));
	}

	[Fact]
	public void A_flag_is_asked_for_by_the_window_that_shows_it()
	{
		Assert.Equal(("country_flag", "own_country_info"), CUiOwnPicture.FlagOf(CUiOwnPicture.Flag("country_flag", "own_country_info")));
		Assert.Equal(("country_flag", ""), CUiOwnPicture.FlagOf(CUiOwnPicture.Flag("country_flag")));
	}

	[Theory]
	[InlineData(4, 4, 20, 16, 0)]            // upper left, upper right, lower right, lower left
	[InlineData(-4, 0, 16, 20, 4)]
	public void A_slanted_shape_leans_within_its_rectangle(double slant, double a, double b, double c, double d)
	{
		var shape = new CUiShape { Slant = slant };
		Assert.False(shape.IsRectangle);
		Assert.Equal(new[] { a, b, c, d }, shape.Outline(new CUiRect(0, 0, 20, 10)).Select(point => Math.Round(point.X, 3)));
		Assert.False(shape.Contains(new CUiRect(0, 0, 20, 10), slant > 0 ? 1 : 19, 1));
	}

	[Fact]
	public void Blocks_take_their_styles_shape_and_the_unlit_an_edge()
	{
		var files = new UiFiles("""
			style = { name = "pips" shape = { slant = 4 } }
			window = { name = "w" row = { meter = { name = "m" form = blocks count = 3 gap = 0 style = pips width = 48 height = 10
				value = "[element:priority.frame|range:1:4]" colours = { "#FF0000" "#000000" "#FFFFFF" } } } }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		CUiDrawList list = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look())
			{ Sources = new Sources(new() { ["priority.frame"] = "2" }) }.Build();
		List<CUiDrawPolygon> blocks = list.Before(tree.Find("m")!.Id).OfType<CUiDrawPolygon>().ToList();
		Assert.Equal(new[] { 1.0, 0.0, 0.0 }, blocks.Select(block => block.Colour.R));
		Assert.Equal(new[] { 4f, 16f, 12f, 0f }, blocks[0].Points.Select(point => point.X));
		List<CUiDrawLine> edges = list.Before(tree.Find("m")!.Id).OfType<CUiDrawLine>().ToList();
		Assert.Equal(2, edges.Count);
		Assert.All(edges, edge => Assert.True(edge.Closed));
	}

	[Fact]
	public void An_icon_drawn_as_a_meter_shows_the_value_it_is_given()
	{
		var files = new UiFiles("""
			window = { name = "w" row = { icon = { name = "bar" as = meter width = 100 height = 4 value = "[element:bar.frame|range:1:11]" colours = { "#FF0000" "#000000" } } } }
			""");
		CUiDrawPolygon lit = Polygons(files, "bar", new() { ["bar.frame"] = "4", ["bar.value"] = "0.9" }).Last();
		Assert.Equal(30, lit.Points.Max(point => point.X) - lit.Points.Min(point => point.X), 3);
	}

	[Fact]
	public void A_colour_too_dark_to_be_seen_is_lifted_and_may_be_mixed_after()
	{
		var grey = new CUiRgba(0.4, 0.4, 0.4, 1);
		Assert.Equal(grey, CUiRgba.Black.Lifted(grey));
		var red = new CUiRgba(1, 0, 0, 1);
		Assert.Equal(red, red.Lifted(grey));
		Assert.InRange(new CUiRgba(0.08, 0.08, 0.08, 1).Lifted(grey).R, 0.23, 0.25);           // half as light as asked: half the way

		var files = new UiFiles("""
			theme = { name = "t" tokens = { colour = { white = "#FFFFFF" unseen = "#666666" } } }
			window = { name = "w" row = { meter = { name = "m" width = 10 height = 4 value = 1 colours = { "[element:p.colour|lift:unseen:0.16|mix:white:0.5]" "#00000000" } } } }
			""");
		Assert.Equal(0.7, Polygons(files, "m", new() { ["p.colour"] = "#000000" }).Last().Colour.R, 3);
	}

	[Fact]
	public void A_ring_lifts_the_slices_too_dark_to_be_seen()
	{
		var files = new UiFiles("""
			window = { name = "w" row = { icon = { name = "pie" as = ring lift = "#666666" width = 100 height = 100 } } }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		List<CUiDrawPolygon> slices = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look())
		{
			Slices = _ => new[] { (0.5, CUiRgba.Black), (0.5, new CUiRgba(1, 1, 1, 1)) },
		}.Build().Before(tree.Find("pie")!.Id).OfType<CUiDrawPolygon>().ToList();
		Assert.Equal(new[] { 0.4, 1.0 }, slices.Select(slice => Math.Round(slice.Colour.R, 3)));
	}

	private sealed class Screen : IUiAnchors
	{
		public bool TryGet(string rectangle, out CUiRect rect)
		{
			rect = new CUiRect(0, 0, 1000, 500);
			return rectangle == "screen";
		}
	}

	[Fact]
	public void A_gap_may_be_a_share_of_the_screen()
	{
		var files = new UiFiles("""
			window = { name = "w" width = 100 row = { gap = "min(40, screen.right * 0.01)"
				rule = { name = "a" width = 10 height = 10 } rule = { name = "b" width = 10 height = 10 } } }
			""");
		var conditions = new CUiConditionSet(files.Look());
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], conditions, files.Problems.Add, files.Look());
		var layout = new CUiLayoutBuilder(new CUiStyleSheet(files.Look()), conditions) { Anchors = new Screen() };
		CUiLayout.Run(layout.Build(tree), new CUiLayoutOptions(UiLayoutTests.Measure), 1000, 500);
		files.NoProblems();
		Assert.Equal(20, layout.Boxes[tree.Find("b")!.Id].Rect.X, 6);
	}

	[Fact]
	public void A_grids_columns_may_be_a_densitys_own_count()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { number = { across = 2 } } }
			window = { name = "w" width = 100 grid = { columns = @number.across width = 100 gap = 0
				rule = { name = "a" width = fill height = 10 } rule = { name = "b" width = fill height = 10 } rule = { name = "c" width = fill height = 10 } } }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, _) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		CUiRect At(string name) => layout.Boxes[tree.Find(name)!.Id].Rect;
		Assert.Equal((50.0, 0.0), (At("b").X, At("b").Y));
		Assert.Equal((0.0, 10.0), (At("c").X, At("c").Y));
	}
}
