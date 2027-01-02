using System.Linq;
using System.Numerics;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// A <c>view</c>: how far its content is enlarged and can go, where it is drawn and pressed; and a picture cropped, and drawn
/// through a material where it is fitted (<c>docs/mechanics/uilanguage.md</c>, sections 9.2, 15.2 and 16).
/// </summary>
public class UiViewTests
{
	private static readonly CUiEdges Pad = CUiEdges.All(10);

	private static CUiViewing Of(CUiRect content, double least = 1, double most = 1.6, double width = 420, double height = 220)
	{
		var place = new CUiViewing();
		place.Laid(content, width, height, Pad, least, most);
		return place;
	}

	[Fact]
	public void It_enlarges_what_it_holds_to_its_width_between_its_least_and_its_most()
	{
		Assert.Equal(1.25, Of(new CUiRect(50, 60, 320, 100)).Zoom, 9);
		Assert.Equal(1.6, Of(new CUiRect(50, 60, 100, 100)).Zoom, 9);
		Assert.Equal(1, Of(new CUiRect(50, 60, 800, 100)).Zoom, 9);
		Assert.Equal(1, Of(CUiRect.Empty).Zoom, 9);        // nothing in it yet
	}

	[Fact]
	public void Its_room_is_what_runs_past_it_enlarged_with_its_pad()
	{
		CUiViewing place = Of(new CUiRect(50, 60, 800, 400));
		Assert.Equal((800 + 20 - 420, 400 + 20 - 220), place.Room);
		Assert.True(place.Moves);
		Assert.False(Of(new CUiRect(0, 0, 320, 100)).Moves);
	}

	[Fact]
	public void With_all_it_holds_in_sight_its_pad_alone_is_nothing_to_move_to()
	{
		Assert.False(Of(new CUiRect(0, 0, 400, 208)).Moves);     // 10 + 208 in 220, two units short of the pad under it
		CUiViewing past = Of(new CUiRect(0, 0, 400, 212));
		Assert.True(past.Moves);
		Assert.Equal((0.0, 10 + 212 + 10 - 220), past.Room);
	}

	[Fact]
	public void Its_content_begins_at_its_pad_wherever_its_files_put_it_and_stands_in_the_middle_where_it_is_narrower()
	{
		var view = new CUiRect(100, 200, 420, 220);
		CUiViewing wide = Of(new CUiRect(50, 60, 320, 400));
		Assert.Equal((110, 210), wide.Viewed.Drawn(view, 100 + 50, 200 + 60));
		CUiViewing narrow = Of(new CUiRect(50, 60, 100, 50));
		(double left, double top) = narrow.Viewed.Drawn(view, 150, 260);
		Assert.Equal(100 + (420 - 160) / 2.0, left, 9);
		Assert.Equal(210, top, 9);
	}

	[Fact]
	public void A_drag_moves_it_at_once_and_the_wheel_eases_it_neither_past_its_edges()
	{
		CUiViewing place = Of(new CUiRect(0, 0, 800, 400));
		place.Drag(-30, -40);
		Assert.Equal((30, 40), place.At);
		Assert.True(place.Arrived);
		place.Drag(500, 500);
		Assert.Equal((0, 0), place.At);
		place.By(0, 72);
		Assert.Equal((0, 0), place.At);
		place.Step(0.1);
		Assert.Equal(72 * (1 - System.Math.Exp(-1.4)), place.At.Y, 9);
		place.By(0, 5000);
		place.Step(5);
		Assert.Equal((0, 200), place.At);
		place.Reset();
		Assert.Equal((0, 0), place.At);
	}

	private const string Window = """
		style = { name = "key" layers = { body = { kind = fill colour = "#202020" } } }
		window = { name = "w" column = { width = 200 height = 100
			view = { name = "map" width = fill height = fill
				key = { name = "a" style = key at = { 20 10 } width = 50 height = 20 }
				key = { name = "b" style = key at = { 20 90 } width = 50 height = 20 }
			}
		} }
		""";

	[Fact]
	public void What_stands_in_it_is_drawn_through_one_transform_and_faded_as_one()
	{
		var files = new UiFiles(Window);
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		int view = tree.Nodes.Single(node => node.Name == "map").Id;
		var viewed = new CUiViewed(5, -20, 2);
		CUiDrawList list = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()) { Viewed = _ => viewed }.Build();
		CUiDrawTransform moved = list.Before(view).OfType<CUiDrawTransform>().Single();
		Assert.Equal((5, -20, 2), (moved.Dx, moved.Dy, moved.Scale));
		Assert.Equal((0, 0), moved.About);
		Assert.Single(list.Before(view).OfType<CUiDrawGroup>());
		Assert.Single(list.Before(view).OfType<CUiDrawClip>());
	}

	[Fact]
	public void What_stands_in_it_is_pressed_where_it_is_drawn_and_not_past_the_view()
	{
		var files = new UiFiles(Window);
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		CUiHits hits = CUiHits.Build(tree, root, builder.Styles, files.Look(), viewed: _ => new CUiViewed(5, -20, 2));
		Assert.Equal("a", hits.At(5 + 2 * 20 + 1, -20 + 2 * 10 + 1)!.Name);
		Assert.Equal("a", hits.At(5 + 2 * 70 - 1, -20 + 2 * 30 - 1)!.Name);
		Assert.Equal("map", hits.At(30, 30)!.Name);       // the view takes the pointer beside them, for the wheel and a drag
		Assert.Null(hits.At(60, 165));                     // b is drawn there, below the view's foot
	}

	[Fact]
	public void A_picture_is_cropped_by_its_pixels_or_by_shares_before_it_is_fitted()
	{
		var files = new UiFiles("""
			style = { name = "photo" layers = { photo = { kind = picture sprite = GFX_photo fit = contain crop = { 10% 20 10% 20 } } } }
			window = { name = "w" rule = { style = photo width = 160 height = 160 } }
			""");
		var pictures = new UiLayoutBuilderTests.Pictures { ["GFX_photo"] = (200, 100, 1) };
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w", pictures: pictures);
		files.NoProblems();
		CUiDrawPicture picture = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()) { Pictures = pictures }.Build()
			.Commands.OfType<CUiDrawPicture>().Single();
		Assert.Equal(new CUiRect(0, 40, 160, 80), picture.Dest);           // 160 by 80 kept of it, as large as fits
		Assert.Equal(0.1, picture.Source.X, 9);
		Assert.Equal(0.1, picture.Source.Y, 9);
		Assert.Equal(0.8, picture.Source.W, 9);
		Assert.Equal(0.8, picture.Source.H, 9);
	}

	[Fact]
	public void A_picture_layer_is_fitted_so_far_in_from_the_nodes_edges()
	{
		var files = new UiFiles("""
			style = { name = "sign" layers = { sign = { kind = picture sprite = GFX_sign pad = { 4 8 } } } }
			window = { name = "w" rule = { style = sign width = 50 height = 26 } }
			""");
		var pictures = new UiLayoutBuilderTests.Pictures { ["GFX_sign"] = (64, 32, 1) };
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w", pictures: pictures);
		files.NoProblems();
		CUiDrawPicture picture = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()) { Pictures = pictures }.Build()
			.Commands.OfType<CUiDrawPicture>().Single();
		Assert.Equal(new CUiRect(8, 4, 34, 18), picture.Dest);
	}

	[Fact]
	public void A_bar_is_filled_from_its_foot_and_marked_where_what_is_lit_ends()
	{
		var files = new UiFiles("""
			window = { name = "w" row = {
				meter = { value = 0.25 axis = up width = 5 height = 40 colours = { "#FF0000" "#000000" } }
				meter = { value = 0.25 width = 40 height = 6 colours = { "#FF0000" "#000000" } tip = "#FFFFFF" }
			} }
			""");
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		CUiDrawPolygon[] drawn = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()).Build().Commands.OfType<CUiDrawPolygon>().ToArray();
		Assert.Equal(5, drawn.Length);
		Assert.Equal((30f, 40f), (drawn[1].Points.Min(point => point.Y), drawn[1].Points.Max(point => point.Y)));
		Assert.Equal((14f, 16f), (drawn[4].Points.Min(point => point.X), drawn[4].Points.Max(point => point.X)));     // at 5 + 10
		Assert.Equal((-3f, 9f), (drawn[4].Points.Min(point => point.Y), drawn[4].Points.Max(point => point.Y)));
	}

	[Fact]
	public void An_element_its_screen_hides_keeps_its_room_and_draws_nothing()
	{
		var files = new UiFiles("""
			style = { name = "level" layers = { body = { kind = fill colour = "#FF0000" } } }
			window = { name = "w" row = { rule = { name = "a" style = level width = 10 height = 10 } rule = { name = "b" style = level width = 10 height = 10 } } }
			""");
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		CUiDrawPolygon drawn = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()) { Unseen = node => node.Name == "a" }.Build()
			.Commands.OfType<CUiDrawPolygon>().Single();
		Assert.Equal("b", tree.Nodes[drawn.Node].Name);
	}

	[Fact]
	public void A_material_shades_a_picture_where_it_is_fitted_and_only_what_shows_of_it()
	{
		var files = new UiFiles("""
			style = { name = "photo" layers = { photo = { kind = picture sprite = GFX_photo fit = cover material = print } } }
			window = { name = "w" rule = { style = photo width = 100 height = 100 } }
			""");
		var pictures = new UiLayoutBuilderTests.Pictures { ["GFX_photo"] = (200, 100, 1) };
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w", pictures: pictures);
		files.NoProblems();
		CUiDrawMaterial shaded = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()) { Pictures = pictures }.Build()
			.Commands.OfType<CUiDrawMaterial>().Single();
		Assert.Equal(new CUiRect(0, 0, 100, 100), shaded.Rect);
		Assert.Equal(new CUiRect(0.25, 0, 0.5, 1), shaded.Source);
	}
}
