using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;
using OpenHOI3.Interface.Ui.Tables;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>What a screen puts at a <c>place</c>, and the figures a binding makes of a text (<c>docs/mechanics/uilanguage.md</c>, sections 11.4 and 13.3).</summary>
public class UiPlacedItemTests
{
	private static (CUiTree Tree, CUiLayoutBuilder Builder) Lay(UiFiles files, params CUiPlacedItem[] items)
	{
		var conditions = new CUiConditionSet(files.Look(), 1920);
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], conditions, files.Problems.Add, files.Look(), items);
		var builder = new CUiLayoutBuilder(new CUiStyleSheet(files.Look()), conditions);
		CUiLayout.Run(builder.Build(tree), new CUiLayoutOptions(UiLayoutTests.Measure), 1920, 1080);
		return (tree, builder);
	}

	[Fact]
	public void What_is_put_at_a_place_is_its_child_with_the_items_keys_in_the_order_put()
	{
		var files = new UiFiles("""
			style = { name = chip }
			window = { name = "w" column = { place = { name = "offset" as = grid columns = 2 gap = 10 width = 210
				item = { style = chip draw = both width = fill height = 20 } } } }
			""");
		(CUiTree tree, CUiLayoutBuilder builder) = Lay(files, new CUiPlacedItem("w", "offset", "offset#0", "button"),
			new CUiPlacedItem("w", "offset", "offset#1", "button"), new CUiPlacedItem("w", "offset", "offset#2", "button"),
			new CUiPlacedItem("w", "elsewhere", "elsewhere#0", "button"));
		files.NoProblems();
		CUiTreeNode place = tree.Find("offset")!;
		Assert.Equal(new[] { "offset#0", "offset#1", "offset#2" }, place.Children.Select(child => child.Name));
		Assert.All(place.Children, child => Assert.Equal(("chip", "both", true), (child.Props.Text("style"), child.Props.Text("draw"), child.IsPlaced)));
		Assert.Equal(new CUiRect(110, 0, 100, 20), builder.Boxes[place.Children[1].Id].Rect);
		Assert.Equal(new CUiRect(0, 30, 100, 20), builder.Boxes[place.Children[2].Id].Rect);
	}

	[Fact]
	public void An_items_text_speaks_of_the_element_put_there()
	{
		var files = new UiFiles("""
			window = { name = "w" row = { place = { name = "p" as = row item = { text = "[element:self.country]" width = 16 height = 16 } } } }
			""");
		(CUiTree tree, _) = Lay(files, new CUiPlacedItem("w", "p", "p#7", "button"));
		files.NoProblems();
		var text = tree.Find("p")!.Children[0].Props.Get("text")!;
		Assert.Equal("[element:p#7.country]", text.Text);
		Assert.Equal("p#7.country", Assert.Single(text.Bindings).Path);
	}

	[Fact]
	public void A_free_place_measures_a_screens_offset_from_its_origin_by_its_spread()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { size = { half = 200 } } }
			window = { name = "w" column = { place = { name = "origo" as = free width = 400 height = 300
				origin = { @size.half "@size.half - 50" } spread = 0.5 item = { width = 16 height = 16 } } } }
			""");
		(CUiTree tree, CUiLayoutBuilder builder) = Lay(files, new CUiPlacedItem("w", "origo", "origo#0", "button") { Offset = (-100, 40) });
		files.NoProblems();
		Assert.Equal(new CUiRect(150, 170, 16, 16), builder.Boxes[tree.Find("origo")!.Children[0].Id].Rect);
	}

	[Fact]
	public void An_item_whose_style_no_layer_declares_is_reported()
	{
		var files = new UiFiles("""
			style = { name = chip }
			window = { name = "w" column = { place = { name = "a" as = row item = { style = chop } } } }
			""");
		files.Single("no style is called `chop`");
	}

	[Theory]
	[InlineData("[element:x|range:-200:200]", "0.5", "0")]
	[InlineData("[element:x|range:-200:200]", "1", "350")]
	[InlineData("[element:x|range:0:100]", "0.25", "\u00a7G25%")]
	[InlineData("[element:x|letters]", "A\nx", "\u00a7GAx")]
	[InlineData("[element:x|before:(]", "16730", "16730 (159)")]
	[InlineData("[element:x|from:(]", "(159)", "16730 (159)")]
	[InlineData("[element:x|before:(]", "0.00", "0.00")]
	[InlineData("[element:x|from:(]", "", "0.00")]
	[InlineData("[element:x|word:2]", "JAN", "\u00a7Y1936 JAN  1 8:00")]
	[InlineData("[element:x|word:4]", "8:00", "1936 JAN  1 8:00")]
	[InlineData("[element:x|word:5]", "", "1936 JAN  1 8:00")]
	[InlineData("[element:x|tidy]", "to \u00a7Y25.60 Fuel\u00a7W per day for \u00a7YA\u00a7W, B.", "to \u00a7Y25.60 Fuel\u00a7W  per day for \u00a7YA\u00a7W , B .")]
	[InlineData("[element:x|tidy]", "a .5 inch gun", "a  .5 inch gun")]
	[InlineData("[element:x|sentence]", "Refresh rate", "Refresh Rate")]
	[InlineData("[element:x|sentence]", "UI scale\nNew units: 2", "UI Scale\nnew Units: 2")]
	[InlineData("[element:x|sentence]", "We need \u00a7Ynothing\u00a7W", "We need \u00a7YNothing\u00a7W")]
	[InlineData("[element:x|after::]", "\u00a7YModel 1936\u00a7W", "Radio : \u00a7YModel 1936\u00a7W")]
	[InlineData("[element:x|after::]", "", "Radio")]
	[InlineData("[element:x|trim:,]", "31 \u00a3tank, 2 \u00a3gun", "31 \u00a3tank, 2 \u00a3gun, ")]
	[InlineData("[element:x|word:2|first:3]", "FEB", "1936 FEBRUARY 6")]
	[InlineData("[element:x|word:2|first:3]", "MAY", "1936 MAY 6")]
	[InlineData("[element:x|word:2|first:3]", "", "---")]
	[InlineData("[element:x|places:2]", "135.05", "\u00a7G135.050")]
	[InlineData("[element:x|change]", "-159", "16730 (\u00a7R159\u00a7W)")]
	[InlineData("[element:x|change]", "+1735", "99999 (\u00a7G+1735\u00a7W)")]
	[InlineData("[element:x|change]", "0", "7500 (\u00a7Y0\u00a7W)")]
	[InlineData("[element:x|change]", "", "36.40")]
	public void A_figure_is_its_share_of_a_range_a_name_its_letters_and_a_text_its_part_by_a_sign(string text, string shown, string written)
	{
		var files = new UiFiles("window = { name = \"w\" }");
		Assert.Equal(shown, CUiBindingEval.Text(text, new One(written), files.Look()));
	}

	[Fact]
	public void A_tables_columns_stand_by_what_they_hold_and_never_past_its_edge()
	{
		CUiTableWants Words(double wide) => new(false, wide, wide * 0.9, 40);
		CUiTableWants Figures(double wide) => new(true, wide, wide * 0.8, 30);
		// Room for all: figures as wide as they need, what is spare to the words evenly.
		CUiTableLaid laid = CUiTableColumns.Lay(new[] { Words(200), Words(100), Figures(60) }, new CUiTableRoom(500, 170, 96));
		Assert.False(laid.Dense);
		Assert.Equal(new[] { (0.0, 270.0), (270.0, 440.0), (440.0, 500.0) }, laid.Spans);
		// Crowded: the smaller type, the words about their least - all narrowed in measure by the little that runs over.
		laid = CUiTableColumns.Lay(new[] { Words(400), Words(300), Figures(100), Figures(100) }, new CUiTableRoom(440, 170, 96));
		Assert.True(laid.Dense);
		Assert.True(laid.Spans[0].Right - laid.Spans[0].Left >= 165 && laid.Spans[1].Right - laid.Spans[1].Left >= 96);
		Assert.Equal(440, laid.Width, 6);
		// More than it can hold: every column in measure, none past the edge.
		Assert.Equal(200, CUiTableColumns.Lay(new[] { Words(400), Figures(100), Figures(100), Figures(100) }, new CUiTableRoom(200, 170, 96)).Width, 6);
		Assert.Empty(CUiTableColumns.Lay(System.Array.Empty<CUiTableWants>(), new CUiTableRoom(200, 170, 96)).Spans);
	}

	[Fact]
	public void A_tables_columns_are_widened_no_further_than_their_most_and_figures_keep_off_the_words_after_them()
	{
		CUiTableWants Words(double wide) => new(false, wide, wide * 0.9, 40);
		CUiTableWants Figures(double wide) => new(true, wide, wide * 0.8, 30);
		var room = new CUiTableRoom(2000, 170, 96) { MostNames = 300, MostWords = 200, MostFigures = 120, After = 20 };
		// The words to their most, then the figures to theirs; the rest is nobody's.
		CUiTableLaid laid = CUiTableColumns.Lay(new[] { Words(200), Figures(60), Words(150), Figures(60) }, room);
		Assert.Equal(new[] { (0.0, 300.0), (300.0, 420.0), (420.0, 620.0), (620.0, 740.0) }, laid.Spans);
		// Or it stands between them, the last ending where the table does.
		laid = CUiTableColumns.Lay(new[] { Words(200), Figures(60), Words(150), Figures(60) }, room with { Width = 1040, Between = true });
		Assert.Equal(new[] { (0.0, 300.0), (400.0, 520.0), (620.0, 820.0), (920.0, 1040.0) }, laid.Spans);
		// With no room to spare the figures before words are wider by what is kept after them.
		laid = CUiTableColumns.Lay(new[] { Figures(60), Words(100) }, room with { Width = 180 });
		Assert.Equal(new[] { (0.0, 80.0), (80.0, 180.0) }, laid.Spans);
	}

	[Fact]
	public void A_tables_words_share_what_those_at_their_least_leave_of_the_room()
	{
		CUiTableWants Words(double wide) => new(false, wide, wide, 40);
		CUiTableLaid laid = CUiTableColumns.Lay(new[] { Words(600), Words(100), Words(300) }, new CUiTableRoom(500, 170, 96) { Across = true });
		Assert.Equal(500, laid.Width, 6);
		Assert.Equal(96, laid.Spans[1].Right - laid.Spans[1].Left, 6);
	}

	[Fact]
	public void A_table_moved_across_narrows_no_figure()
	{
		CUiTableWants[] wants = System.Linq.Enumerable.Repeat(new CUiTableWants(true, 50, 40, 24), 20).Prepend(new CUiTableWants(false, 400, 360, 40)).ToArray();
		CUiTableLaid laid = CUiTableColumns.Lay(wants, new CUiTableRoom(600, 170, 96) { Across = true });
		Assert.True(laid.Dense);
		Assert.Equal(170 + 20 * 40, laid.Width, 6);
		Assert.All(laid.Spans.Skip(1), span => Assert.Equal(40, span.Right - span.Left, 6));
	}

	private sealed class One : IUiSources
	{
		private readonly string _text;

		public One(string text)
		{
			_text = text;
		}

		public string? Value(string source, string path) => _text;
	}
}
