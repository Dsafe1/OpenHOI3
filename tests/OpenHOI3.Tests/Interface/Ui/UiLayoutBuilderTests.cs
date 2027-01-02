using System.Collections.Generic;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>A declared window made into boxes and laid out: tokens, styles' pads, a columns set, words and pictures (sections 10 and 11).</summary>
public class UiLayoutBuilderTests
{
	internal sealed class Pictures : Dictionary<string, (double W, double H, int Frames)>, IUiPictures
	{
		public bool TryGet(string sprite, out double width, out double height, out int frames)
		{
			bool found = TryGetValue(sprite, out var size);
			(width, height, frames) = size;
			return found;
		}
	}

	internal static (CUiTree Tree, CUiLayoutBuilder Builder, CUiBox Root) Lay(UiFiles files, string window, double width = 1920,
		double height = 1080, double scale = 1, IUiPictures? pictures = null)
	{
		var conditions = new CUiConditionSet(files.Look(), width);
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows[window], conditions, files.Problems.Add, files.Look());
		var builder = new CUiLayoutBuilder(new CUiStyleSheet(files.Look()), conditions) { Pictures = pictures };
		CUiBox root = builder.Build(tree);
		CUiLayout.Run(root, new CUiLayoutOptions(UiLayoutTests.Measure) { Scale = scale }, width, height);
		return (tree, builder, root);
	}

	[Fact]
	public void A_part_pinned_at_both_ends_is_as_wide_as_its_room_and_pushes_nothing_out()
	{
		// Two columns of a tab in half the room each, whatever stands in them, pinned from side to side.
		var files = new UiFiles("""
			window = { name = "w" row = { width = 200 gap = 10
				column = { name = "one" width = fill
					free = { width = fill height = 20 label = { name = "words" text = "aaaaaaaaaaaaaaaaaaaaaaaa" left = 5 right = 5 top = 0 } } }
				column = { name = "two" width = fill
					free = { width = fill height = 20 rule = { name = "bar" left = 10 right = 10 top = 0 height = 4 } rule = { name = "out" left = -8 right = -8 top = 6 height = 4 } } } } }
			""");
		(CUiTree tree, CUiLayoutBuilder builder, _) = Lay(files, "w");
		files.NoProblems();
		CUiRect Of(string name) => builder.Boxes[tree.Find(name)!.Id].Rect;
		Assert.Equal((0, 95), (Of("one").X, Of("one").W));
		Assert.Equal((105, 95), (Of("two").X, Of("two").W));
		Assert.Equal((5, 85), (Of("words").X, Of("words").W));
		Assert.Equal((115, 75), (Of("bar").X, Of("bar").W));
		Assert.Equal((97, 111), (Of("out").X, Of("out").W));
	}

	[Fact]
	public void A_window_is_laid_out_from_its_tokens_its_styles_pads_and_its_words()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { size = { gap = 4 pad = 10 row = 28 } text = { body = { size = 20 } } } }
			style = { name = "card" pad = @size.pad }
			window = {
				name = "w"
				column = { style = card width = 120 gap = @size.gap
					label = { name = "title" text = "aaaa bbbb cccc" as = @text.body }
					row = { height = @size.row width = fill
						picture = { sprite = "GFX_flag" }
						spacer = { }
						label = { name = "figure" text = "12" as = @text.body }
					}
				}
			}
			""");
		var pictures = new Pictures { ["GFX_flag"] = (54, 18, 2) };
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = Lay(files, "w", pictures: pictures);
		files.NoProblems();
		CUiBox title = builder.Boxes[tree.Find("title")!.Id];
		Assert.Equal(new CUiRect(10, 10, 100, 40), title.Rect);           // narrowed to the inner 100, two lines
		CUiBox figure = builder.Boxes[tree.Find("figure")!.Id];
		Assert.Equal(new CUiRect(90, 54, 20, 20), figure.Rect);           // pushed to the end by the spacer
		CUiBox column = builder.Boxes[tree.Root.Children[0].Id];
		Assert.Equal(new CUiRect(0, 0, 120, 92), column.Rect);            // 10 + 40 + 4 + 28 + 10
		Assert.Equal(27, builder.Boxes[tree.Root.Children[0].Children[1].Children[0].Id].W);    // a frame of two
	}

	[Fact]
	public void What_is_hung_out_past_both_edges_of_a_free_asks_no_more_room_of_it_than_lies_between_them()
	{
		var files = new UiFiles("""
			window = { name = "w" stack = { width = 1920 height = 1080 free = { name = "held" width = fill height = fill
				row = { name = "bar" left = -140 right = -140 bottom = 0 height = 40
					stack = { width = 2150 height = 10 } } } } }
			""");
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox _) = Lay(files, "w");
		files.NoProblems();
		Assert.Equal(new CUiRect(-140, 1040, 2200, 40), builder.Boxes[tree.Find("bar")!.Id].Rect);
		Assert.Equal(1920, builder.Boxes[tree.Find("held")!.Id].W);
	}

	[Fact]
	public void A_child_of_a_free_is_put_by_another_of_it_whatever_height_that_comes_to()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { size = { band = 10 } text = { body = { size = 20 } } } }
			window = { name = "w" column = { width = 300
				free = { name = "all" width = fill
					column = { name = "left" left = 0 top = 0 width = 100 label = { text = "aaaa bbbb cccc" as = @text.body } }
					column = { name = "right" left = 120 top = 0 width = 180 label = { text = "aaaa bbbb cccc" as = @text.body } }
					column = { name = "under" left = 0 top = "max(sibling:left.bottom, sibling:right.bottom) + @size.band" width = 300 height = 30 }
					rule = { name = "arrow" left = "sibling:right.left + sibling:right.width / 2" top = "sibling:right.bottom" width = 2 height = "sibling:under.top - sibling:right.bottom" }
				}
				label = { name = "after" text = "a" as = @text.body }
			} }
			""");
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox _) = Lay(files, "w");
		files.NoProblems();
		double left = builder.Boxes[tree.Find("left")!.Id].H, right = builder.Boxes[tree.Find("right")!.Id].H;
		Assert.True(left > right);                                          // wrapped on more lines in the narrower
		Assert.Equal(new CUiRect(0, left + 10, 300, 30), builder.Boxes[tree.Find("under")!.Id].Rect);
		Assert.Equal(new CUiRect(210, right, 2, left + 10 - right), builder.Boxes[tree.Find("arrow")!.Id].Rect);
		Assert.Equal(left + 40, builder.Boxes[tree.Find("all")!.Id].H);     // as high as what it holds comes to
		Assert.Equal(left + 40, builder.Boxes[tree.Find("after")!.Id].Rect.Y);
	}

	[Fact]
	public void An_elements_files_size_is_its_size_only_where_layout_gives_it_none()
	{
		var files = new UiFiles("""
			window = { name = "w" row = { width = 300
				box = { name = "traits" width = fill height = 30 }
				box = { name = "loose" }
			} }
			""");
		var conditions = new CUiConditionSet(files.Look());
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], conditions, files.Problems.Add, files.Look());
		var builder = new CUiLayoutBuilder(new CUiStyleSheet(files.Look()), conditions)
		{
			Declared = node => node.Name == "traits" ? new CUiRect(0, 0, 570, 32) : new CUiRect(0, 0, 80, 20),
		};
		CUiBox root = builder.Build(tree);
		CUiLayout.Run(root, new CUiLayoutOptions(UiLayoutTests.Measure), 1920, 1080);
		files.NoProblems();
		Assert.Equal(new CUiRect(0, 0, 220, 30), builder.Boxes[tree.Find("traits")!.Id].Rect);   // what is left, not its file's 570
		Assert.Equal(new CUiRect(220, 0, 80, 20), builder.Boxes[tree.Find("loose")!.Id].Rect);
	}

	[Fact]
	public void A_grid_of_a_columns_set_puts_each_child_in_its_named_column()
	{
		var files = new UiFiles("""
			columns = {
				name = "nations"
				col = { name = flag width = 34 }
				col = { name = name width = fill least = 110 }
				col = { name = threat width = 48 align = right }
			}
			window = {
				name = "w"
				grid = { columns = nations width = 300 height = 28
					icon = { name = "country_icon" col = flag width = 30 height = 20 }
					text = { name = "threat" col = threat sample = "12" size = 20 }
				}
			}
			""");
		(CUiTree tree, CUiLayoutBuilder builder, _) = Lay(files, "w");
		CUiBox threat = builder.Boxes[tree.Find("threat")!.Id];
		Assert.Equal(new CUiRect(280, 0, 20, 20), threat.Rect);
	}

	[Fact]
	public void A_node_left_out_by_its_when_or_by_shown_is_not_laid_out()
	{
		var files = new UiFiles(UiFiles.Later, """
			window = { name = "w" row = { spacer = { name = "a" width = 10 } spacer = { name = "b" width = 10 shown = no }
				spacer = { name = "c" width = 10 when = { fact = { tab = goals } } } } }
			""");
		(CUiTree tree, CUiLayoutBuilder builder, _) = Lay(files, "w");
		Assert.True(builder.Boxes.ContainsKey(tree.Find("a")!.Id));
		Assert.False(builder.Boxes.ContainsKey(tree.Find("b")!.Id));
		Assert.False(builder.Boxes.ContainsKey(tree.Find("c")!.Id));
	}
}
