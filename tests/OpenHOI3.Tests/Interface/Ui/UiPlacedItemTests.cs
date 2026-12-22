using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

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
	public void A_figure_is_its_share_of_a_range_a_name_its_letters_and_a_text_its_part_by_a_sign(string text, string shown, string written)
	{
		var files = new UiFiles("window = { name = \"w\" }");
		Assert.Equal(shown, CUiBindingEval.Text(text, new One(written), files.Look()));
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
