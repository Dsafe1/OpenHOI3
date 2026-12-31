using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// A <c>scroll</c>: its room, its glide, what is drawn moved and faded in it and pressed where it shows; a node's line drawn
/// out by its own animation; a picture its screen gave (<c>docs/mechanics/uilanguage.md</c>, sections 9.2, 14 and 16).
/// </summary>
public class UiScrollTests
{
	private const string Window = """
		style = { name = "key" layers = { body = { kind = fill colour = "#202020" } wait = { kind = line side = bottom width = 2 colour = "#FF0000" } } }
		window = { name = "w" column = { width = 200 height = 100
			scroll = { name = "text" width = fill height = fill pad = { 10 0 } fade = 20 fade_colour = "#000000"
				key = { name = "a" style = key width = 200 height = 60 }
				key = { name = "b" style = key width = 200 height = 80 }
			}
		} }
		""";

	private static (CUiTree Tree, CUiLayoutBuilder Builder, CUiBox Root, UiFiles Files, CUiBox Scroll) Laid()
	{
		var files = new UiFiles(Window);
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		return (tree, builder, root, files, builder.Boxes.Values.Single(box => tree.Nodes[box.Node].Name == "text"));
	}

	/// <summary>A scroll with a rail holding a row so high, in a hundred: how wide the row is laid, and whether the strip is kept.</summary>
	private static (double Width, bool Stripped) Beside(string pad, string rail, int high)
	{
		var files = new UiFiles($$"""
			theme = { name = "t" default = yes tokens = { size = { rail_width = 6 rail_gap = 5 } } }
			style = { name = "key" layers = { body = { kind = fill colour = "#202020" } } }
			window = { name = "w" column = { width = 200 height = 100
				scroll = { name = "text" width = fill height = fill {{pad}} rail = {{rail}}
					key = { name = "a" style = key width = fill height = {{high}} } } } }
			""");
		(CUiTree tree, CUiLayoutBuilder builder, _) = UiLayoutBuilderTests.Lay(files, "w");
		CUiBox Box(string name) => builder.Boxes.Values.Single(box => tree.Nodes[box.Node].Name == name);
		return (Box("a").W, Box("text").Stripped);
	}

	/// <summary>A row brought into view: its head at the top as far as there is room, nothing where all of it shows, and from where it was last sent.</summary>
	[Fact]
	public void A_stretch_is_reached_only_where_it_does_not_show()
	{
		var place = new CUiScrolling();
		place.Laid(shows: 100, holds: 400);
		place.Reach(20, 40, 100);
		Assert.Equal(0, place.Aim);
		place.Reach(90, 40, 100);                           // its foot is cut
		Assert.Equal(90, place.Aim);
		Assert.Equal(0, place.At);                          // it glides there
		place.Reach(150, 40, 100);
		Assert.Equal(90, place.Aim);                        // in view once it has arrived
		place.Reach(50, 40, 100);
		Assert.Equal(50, place.Aim);
		place.Reach(380, 20, 100);
		Assert.Equal(300, place.Aim);
	}

	[Fact]
	public void A_rails_strip_is_kept_only_while_there_is_more_than_shows()
	{
		const string themes = "{ style = key thumb = key }", own = "{ style = key thumb = key width = 8 gap = 2 }";
		Assert.Equal((200.0, false), Beside("", themes, 100));
		Assert.Equal((189.0, true), Beside("", themes, 101));
		Assert.Equal((190.0, true), Beside("", own, 101));
		// A pad with room for the rail holds it, and nothing moves; one without keeps the strip before it.
		Assert.Equal((185.0, false), Beside("pad = { 0 15 0 0 }", themes, 101));
		Assert.Equal((185.0, true), Beside("pad = { 0 4 0 0 }", themes, 101));
	}

	[Fact]
	public void Its_room_is_what_it_holds_with_its_pad_less_what_shows()
	{
		CUiBox scroll = Laid().Scroll;
		Assert.Equal(60, CUiScrolling.Most(scroll), 9);     // 10 + 60 + 80 + 10 in 100
		var place = new CUiScrolling();
		place.Laid(scroll);
		Assert.True(place.Moves);
		Assert.Equal(100 / 160.0, place.Share, 9);
	}

	[Fact]
	public void With_all_it_holds_in_sight_the_pad_at_its_foot_alone_is_nothing_to_scroll_to()
	{
		const string rail = "{ style = key thumb = key }";
		Assert.Equal((200.0, false), Beside("pad = { 10 0 }", rail, 85));     // 10 + 85 in 100, five units short of the pad under it
		Assert.Equal((189.0, true), Beside("pad = { 10 0 }", rail, 91));
	}

	[Fact]
	public void It_glides_where_it_was_sent_no_further_than_its_room_the_same_at_any_frame_rate()
	{
		CUiBox scroll = Laid().Scroll;
		CUiScrolling Run(int frames)
		{
			var place = new CUiScrolling();
			place.Laid(scroll);
			place.By(40);
			for (int i = 0; i < frames; i++)
			{
				place.Step(0.1 / frames);
			}
			return place;
		}
		Assert.Equal(40 * (1 - System.Math.Exp(-1.4)), Run(1).At, 9);
		Assert.Equal(Run(1).At, Run(12).At, 9);
		var far = new CUiScrolling();
		far.Laid(scroll);
		far.By(500);
		Assert.Equal(60, far.Aim);
		far.Step(5);
		Assert.True(far.Arrived);
		far.To(0.5, eased: false);
		Assert.Equal(30, far.At);
	}

	[Fact]
	public void Its_content_is_moved_as_one_in_its_clip_and_faded_where_there_is_more()
	{
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root, UiFiles files, CUiBox scroll) = Laid();
		double down = 0;
		var drawer = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()) { Scrolled = _ => down };
		CUiDrawList list = drawer.Build();
		Assert.Equal(new[] { typeof(CUiDrawClip), typeof(CUiDrawTransform) }, list.Before(scroll.Node).Select(command => command.GetType()));
		List<CUiDrawPolygon> fades = list.After(scroll.Node).OfType<CUiDrawPolygon>().ToList();
		Assert.Equal((0.0, 1.0), (fades[0].Colour.A, fades[1].Colour.A));   // at its top: nothing above it, more below
		CUiCanvasItem before = CUiCanvasPlan.Build(list.Commands);
		down = 60;
		drawer.Repaint(list, scroll.Node);
		Assert.Equal(-60, list.Before(scroll.Node).OfType<CUiDrawTransform>().Single().Dy);
		fades = list.After(scroll.Node).OfType<CUiDrawPolygon>().ToList();
		Assert.Equal((1.0, 0.0), (fades[0].Colour.A, fades[1].Colour.A));
		// Only its group and its fades are set again: nothing it holds.
		List<(CUiCanvasItem Old, CUiCanvasItem New)> changed = CUiCanvasPlan.Changed(before, CUiCanvasPlan.Build(list.Commands))!;
		Assert.DoesNotContain(changed, pair => pair.New.Commands.Any(command => command.Node != scroll.Node));
	}

	[Fact]
	public void What_stands_in_it_is_pressed_where_it_shows_and_nowhere_outside()
	{
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root, UiFiles files, CUiBox scroll) = Laid();
		CUiHits at0 = CUiHits.Build(tree, root, builder.Styles, files.Look(), _ => 0);
		Assert.Equal("a", at0.At(50, 65)!.Name);
		Assert.Equal("b", at0.At(50, 95)!.Name);
		Assert.Null(at0.At(50, 120));                      // b runs to 150, the scroll to 100
		CUiHits at60 = CUiHits.Build(tree, root, builder.Styles, files.Look(), _ => 60);
		Assert.Equal("a", at60.At(50, 5)!.Name);
		Assert.Equal("b", at60.At(50, 15)!.Name);
		// A scroll takes the pointer with no style of its own, for the wheel.
		Assert.Equal("text", at60.At(50, 97)!.Name);
	}

	[Fact]
	public void A_nodes_own_sweep_draws_its_line_out()
	{
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root, UiFiles files, _) = Laid();
		int key = tree.Nodes.Single(node => node.Name == "a").Id;
		var play = new CUiAnimFrame { Sweep = 0.25, SweepOf = "wait" };
		CUiDrawList list = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()) { Motion = id => id == key ? play : null }.Build();
		CUiDrawLine line = list.Before(key).OfType<CUiDrawLine>().Single();
		Assert.Equal(50, line.Points[1].X - line.Points[0].X, 3);
	}

	private sealed class Photograph : IUiPictures
	{
		public bool TryGet(string sprite, out double width, out double height, out int frames)
		{
			(width, height, frames) = (400, 100, Frames);
			return CUiOwnPicture.NodeOf(sprite) is not null;
		}

		public int Frames { get; init; } = 1;

		public int FrameOf(string sprite) => Frames;

		public bool IsMask(string sprite) => false;
	}

	[Fact]
	public void A_layer_draws_the_picture_its_screen_gave_the_element_covering_its_box()
	{
		var files = new UiFiles("""
			style = { name = "photo" layers = { photo = { kind = picture source = own fit = cover } } }
			window = { name = "w" icon = { name = "event_images" style = photo width = 100 height = 100 } }
			""");
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		int icon = tree.Nodes.Single(node => node.Name == "event_images").Id;
		CUiDrawList list = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()) { Pictures = new Photograph() }.Build();
		CUiDrawPicture picture = list.Before(icon).OfType<CUiDrawPicture>().Single();
		Assert.Equal(icon, CUiOwnPicture.NodeOf(picture.Sprite));
		Assert.Equal(new CUiRect(0.375, 0, 0.25, 1), picture.Source);
		Assert.Null(CUiOwnPicture.NodeOf("GFX_flag"));
	}

	[Fact]
	public void An_elements_own_picture_stands_at_the_elements_own_frame()
	{
		var files = new UiFiles("""
			style = { name = "option" layers = { sign = { kind = picture source = own crop = { 10% 10% 10% 10% } } } }
			window = { name = "w" button = { name = "key" style = option width = 100 height = 100 } }
			""");
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		int key = tree.Nodes.Single(node => node.Name == "key").Id;
		CUiDrawList list = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()) { Pictures = new Photograph { Frames = 4 } }.Build();
		CUiDrawPicture picture = list.Before(key).OfType<CUiDrawPicture>().Single();
		Assert.Equal((4, 4), (picture.Frame, picture.Frames));
		Assert.Equal(0.1, picture.Source.X, 6);                     // cut of the frame, not of the strip
	}

	[Fact]
	public void A_pies_slices_are_a_ring_from_three_oclock_against_the_clock()
	{
		var files = new UiFiles("window = { name = \"w\" icon = { name = \"chart\" as = ring width = 100 height = 100 } }");
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		int icon = tree.Nodes.Single(node => node.Name == "chart").Id;
		CUiDrawList list = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look())
		{
			Slices = _ => new List<(double, CUiRgba)> { (0.25, CUiRgba.White), (0.5, CUiRgba.Black), (0.5, CUiRgba.White) },
		}.Build();
		List<CUiDrawPolygon> slices = list.Before(icon).OfType<CUiDrawPolygon>().ToList();
		Assert.Equal(3, slices.Count);
		// The first quarter is the upper right, the half after it the left, and the last what is left of the whole.
		Assert.True(slices[0].Points.All(point => point.X >= 50 - 1e-3 && point.Y <= 50 + 1e-3));
		Assert.True(CUiPolygon.Contains(slices[1].Points, 10, 50));
		Assert.True(slices[2].Points.All(point => point.X >= 50 - 1e-3 && point.Y >= 50 - 1e-3));
	}

	[Fact]
	public void An_outline_is_cut_to_a_rectangle()
	{
		var square = new List<Vector2> { new(0, 0), new(10, 0), new(10, 10), new(0, 10) };
		List<Vector2> cut = CUiPolygon.Within(square, new CUiRect(5, -5, 20, 10));
		Assert.Equal((5f, 10f, 0f, 5f), (cut.Min(p => p.X), cut.Max(p => p.X), cut.Min(p => p.Y), cut.Max(p => p.Y)));
		Assert.Empty(CUiPolygon.Within(square, new CUiRect(20, 20, 5, 5)));
	}

	[Fact]
	public void A_title_shrinks_only_until_it_is_on_its_two_lines()
	{
		var files = new UiFiles("window = { name = \"w\" column = { width = 100 label = { text = \"aaaa aaaa aaaa\" size = 20 fit = shrink lines = 2 least = 8 step = 2 width = fill } } }");
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		CUiLayout.Run(root, new CUiLayoutOptions(new CUiAdvanceMeasure((_, _) => 1, 1)) { LeastText = 1 }, 100, 100);
		CUiBox label = builder.Boxes.Values.Single(box => box.Text is not null);
		Assert.Equal((10.0, 2), (label.TextSize, label.Lines));   // nine letters at 10 are 90: at 12, 108
		Assert.False(label.TextCut);
	}
}
