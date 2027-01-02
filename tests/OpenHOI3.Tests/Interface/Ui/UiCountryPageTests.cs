using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// What the politics screen's page needed of the language (<c>docs/mechanics/uilanguage.md</c>, 24): whether an element is
/// shown asked by a condition, a colour an element was given mixed with a theme's, a text set in columns, the least of a text
/// that may shrink, a pie's ring drawn out and its chosen slice raised, and the flag an element shows.
/// </summary>
public class UiCountryPageTests
{
	private sealed class Sources : Dictionary<string, string>, IUiSources
	{
		public string? Value(string source, string path) => TryGetValue($"{source}:{path}", out string? value) ? value : null;
	}

	private static CUiBox Words(string text, int columns, int? lines, CUiLength width) => new()
	{
		Text = text, Width = width,
		TextStyle = CUiTextStyle.Default with { Size = 20, Columns = columns, ColumnGap = 10, Lines = lines },
	};

	private static void Run(CUiBox box, double w = 1000, double h = 1000) => CUiLayout.Run(box, new CUiLayoutOptions(UiLayoutTests.Measure), w, h);

	[Theory]
	[InlineData("a\nb", 4, 2, 40)]                         // the first column first, so deep as `lines`
	[InlineData("a\nb\nc\nd\ne", 4, 5, 80)]
	[InlineData("a\nb\nc\nd\ne\nf\ng\nh\ni", 4, 8, 80)]      // and what no column has room for is cut
	[InlineData("a\nb\nc", null, 3, 40)]                   // with no most, all alike
	public void A_text_in_two_columns_is_as_high_as_its_deepest(string text, int? lines, int shown, double height)
	{
		CUiBox box = Words(text, 2, lines, CUiLength.Units(210));
		Run(box);
		Assert.Equal(shown, box.Lines);
		Assert.Equal(height, box.TextHeight, 6);
		Assert.Equal(shown < text.Split('\n').Length, box.TextCut);
	}

	[Fact]
	public void A_columns_lines_wrap_at_the_columns_width()
	{
		CUiBox box = Words("aaaa bbbb cccc dddd", 2, null, CUiLength.Units(110));       // 50 a column, a word 40
		Run(box);
		Assert.Equal(4, box.Lines);
		Assert.Equal(40, box.TextHeight, 6);
		Assert.Equal(2, box.TextStyle.Deep(4));
		Assert.Equal(50, box.TextStyle.ColumnWidth(110), 6);
	}

	[Fact]
	public void A_text_that_may_shrink_needs_no_more_room_than_at_its_smallest()
	{
		CUiBox Row(EUiTextFit fit)
		{
			var words = new CUiBox { Text = "aaaaaaaaaa", TextStyle = CUiTextStyle.Default with { Size = 40, Least = 20, Fit = fit, Lines = 1 } };
			var beside = new CUiBox { Width = CUiLength.Units(80), Height = CUiLength.Units(10) };
			var row = new CUiBox { Kind = EUiBoxKind.Row, Width = CUiLength.Units(200) };
			row.Children.Add(words);
			row.Children.Add(beside);
			Run(row);
			return words;
		}
		CUiBox shrunk = Row(EUiTextFit.Shrink);                      // 200 at its own size, 100 at its least, 120 there
		Assert.Equal(120, shrunk.W, 6);
		Assert.InRange(shrunk.TextSize, 20, 24);
		Assert.Equal(200, Row(EUiTextFit.Wrap).W, 6);
	}

	[Fact]
	public void A_condition_asks_whether_an_element_is_shown()
	{
		var files = new UiFiles("""
			style = { name = "card" layers = { mark = { kind = fill colour = "#202020" } } when = { shows = "current" mark = { colour = "#FF0000" } } }
			window = { name = "w" row = {
				label = { name = "tag" style = card width = 10 height = 10 when = { not = { shows = "current" } opacity = 0 } }
			} }
			""");
		files.NoProblems();
		(double Opacity, CUiRgba Mark) Seen(bool shown)
		{
			var conditions = new CUiConditionSet(files.Look());
			if (!shown)
			{
				conditions.Hidden.Add("current");
			}
			CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], conditions, files.Problems.Add);
			CUiTreeNode tag = tree.Find("tag")!;
			CUiComputedStyle style = new CUiStyleSheet(files.Look()).Compute("card", null, conditions, tag);
			return (style.Opacity, style.Layers.Single().Colour);
		}
		Assert.Equal((1.0, new CUiRgba(1, 0, 0, 1)), Seen(true));
		Assert.Equal(0, Seen(false).Opacity);
		Assert.NotEqual(1, Seen(false).Mark.R);
	}

	[Fact]
	public void A_colour_an_element_was_given_is_mixed_with_the_themes()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { colour = { white = "#FFFFFF" } } }
			template = { name = "bar" params = { of } meter = { name = "m" width = 100 height = 4 value = 1 colours = { "[element:$of$.colour|mix:white:0.5]" "#00000000" } } }
			window = { name = "w" row = { use = { template = bar of = "party" } } }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		CUiDrawList list = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()) { Sources = new Sources { ["element:party.colour"] = "#000000" } }.Build();
		CUiRgba lit = list.Before(tree.Find("m")!.Id).OfType<CUiDrawPolygon>().Last().Colour;
		Assert.Equal(0.5, lit.R, 3);
		Assert.Equal(1, lit.A, 6);
	}

	[Fact]
	public void A_materials_figure_may_be_bound_to_a_fact()
	{
		var files = new UiFiles("""
			style = { name = "sky" layers = { light = { kind = fill material = brushed grain = "[fact.high]" colour = "#FFFFFF" } } }
			""");
		object Grain(IUiSources sources) => new CUiStyleSheet(files.Look(), sources).Compute("sky").Layers.Single().Params["grain"];
		Assert.Equal(1.333, Grain(new Sources { ["fact:high"] = "1.333" }));
		Assert.Equal(0.0, Grain(new Sources()));
	}

	[Fact]
	public void A_ring_is_drawn_out_and_its_chosen_slice_stands_out_of_it()
	{
		var files = new UiFiles("""
			window = { name = "w" row = { icon = { name = "pie" as = ring hole = 0.5 raise = 6 sweep = yes width = 100 height = 100 } } }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		var red = new CUiRgba(1, 0, 0, 1);
		List<CUiDrawPolygon> Drawn(int chosen, double sweep) => new CUiDrawListBuilder(tree, root, layout.Styles, files.Look())
		{
			Slices = _ => new[] { (0.25, red), (0.75, new CUiRgba(0, 0, 1, 1)) }, ChosenSlice = _ => chosen, Sweep = _ => sweep,
		}.Build().Before(tree.Find("pie")!.Id).OfType<CUiDrawPolygon>().ToList();
		double Reach(CUiDrawPolygon slice) => slice.Points.Max(point => Math.Sqrt(Math.Pow(point.X - 50, 2) + Math.Pow(point.Y - 50, 2)));
		double Hole(CUiDrawPolygon slice) => slice.Points.Min(point => Math.Sqrt(Math.Pow(point.X - 50, 2) + Math.Pow(point.Y - 50, 2)));
		List<CUiDrawPolygon> rest = Drawn(-1, 1);
		Assert.Equal(new[] { 50.0, 50.0 }, rest.Select(slice => Math.Round(Reach(slice), 3)));
		Assert.Equal(25, Hole(rest[0]), 3);
		Assert.Equal(red, rest[0].Colour);
		List<CUiDrawPolygon> pointed = Drawn(0, 1);
		Assert.Equal(56, Reach(pointed[0]), 3);
		Assert.Equal(50, Reach(pointed[1]), 3);
		Assert.True(pointed[0].Colour.G > 0.1);
		// From three o'clock against the clock: half drawn out, the first quarter is an eighth, all above and right of the middle.
		Assert.All(Drawn(-1, 0.5)[0].Points, point => Assert.True(point.X - 50 >= -0.01 && point.Y <= 50.01 && point.X - 50 >= 50 - point.Y - 0.01));
		Assert.Empty(Drawn(-1, 0));
	}

	[Fact]
	public void A_picture_of_an_elements_flag_is_known_by_the_elements_name()
	{
		var files = new UiFiles("""
			window = { name = "w" row = { picture = { name = "flag" flag_of = "country_icon" width = 48 height = 32 } } }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		CUiDrawPicture picture = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()).Build().Before(tree.Find("flag")!.Id).OfType<CUiDrawPicture>().Single();
		Assert.Equal(("country_icon", "w"), CUiOwnPicture.FlagOf(picture.Sprite));
		Assert.Null(CUiOwnPicture.NodeOf(picture.Sprite));
		Assert.Null(CUiOwnPicture.FlagOf("GFX_flag"));
	}
}
