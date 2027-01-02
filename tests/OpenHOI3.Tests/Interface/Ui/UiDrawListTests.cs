using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// A small window's display list command by command, patched where one node's commands stand, and its hit table
/// (<c>docs/mechanics/uilanguage.md</c>, sections 9, 16 and 19.1).
/// </summary>
public class UiDrawListTests
{
	private const string Window = """
		theme = { name = "t" tokens = {
			colour = { plate = "#101010" key = "#202020" lit = "#ED291F" }
			size = { cut = 12 }
		} }
		style = { name = "plate" shape = { cut = { lower_right = @size.cut } } pad = 10
			layers = {
				under = { kind = shadow offset = { 0 2 } blur = 4 colour = "#00000080" }
				body  = { kind = fill colour = @colour.plate }
				edge  = { kind = line side = top width = 2 colour = @colour.lit }
			}
		}
		style = { name = "key" shape = { cut = 4 } pad = { 0 5 } text = { size = 20 align = centre }
			layers = { body = { kind = fill colour = @colour.key } mark = { kind = bar side = left width = 3 colour = @colour.lit } }
			hover = { lift = 2 }
		}
		window = { name = "w" column = { style = plate width = 200 gap = 4
			label = { name = "title" text = "ab" size = 20 }
			key = { name = "ok" style = key text = "OK" width = fill height = 30 }
		} }
		""";

	private static CUiRgba Hex(string hex)
	{
		Assert.True(OpenHOI3.Content.Ui.Values.CUiColour.TryParseHex(hex, out var colour));
		return CUiRgba.From(colour);
	}

	private static List<Vector2> Points(params (float X, float Y)[] points) => points.Select(p => new Vector2(p.X, p.Y)).ToList();

	private static (CUiTree, CUiLayoutBuilder, CUiBox, UiFiles) Laid()
	{
		var files = new UiFiles(Window);
		(CUiTree tree, CUiLayoutBuilder builder, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		return (tree, builder, root, files);
	}

	private sealed class Ranks : OpenHOI3.Interface.Ui.Bindings.IUiSources
	{
		public string? Value(string source, string path) => source == "element" && path == "rank.value" ? "0.5" : null;
	}

	[Fact]
	public void An_icon_as_a_meter_is_lit_by_its_frames_share_of_its_frames()
	{
		var files = new UiFiles("""
			window = { name = "w" row = {
				icon = { name = "rank" as = meter form = blocks count = 4 gap = 4 width = 76 height = 8 colours = { "#FFFFFF" "#000000" } }
			} }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		CUiDrawList list = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()) { Sources = new Ranks() }.Build();
		List<CUiDrawPolygon> blocks = list.Before(tree.Find("rank")!.Id).Cast<CUiDrawPolygon>().ToList();
		Assert.Equal(new[] { Hex("#FFFFFF"), Hex("#FFFFFF"), Hex("#000000"), Hex("#000000") }, blocks.Select(block => block.Colour));
		Assert.Equal(Points((20, 0), (36, 0), (36, 8), (20, 8)), blocks[1].Points);
	}

	private sealed class Handed : OpenHOI3.Interface.Ui.Bindings.IUiSources
	{
		public string? Value(string source, string path) => source == "data" && path == "turn" ? "90" : source == "fact" && path == "vc_number" ? "20" : null;
	}

	[Fact]
	public void A_turn_may_be_bound_and_a_bars_tip_stands_as_far_past_it_as_it_says()
	{
		var files = new UiFiles("""
			window = { name = "w" column = {
				spacer = { name = "way" turn = "[data.turn]" width = 10 height = 10 }
				meter = { name = "course" value = 0.5 tip = "#FFFFFF" tip_past = 1 width = 20 height = 4 colours = { "#FFFFFF" "#000000" } }
			} }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		CUiDrawList list = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()) { Sources = new Handed() }.Build();
		Assert.Equal(90, list.Before(tree.Find("way")!.Id).OfType<CUiDrawTransform>().Single().Turn);
		Assert.Equal(Points((9, 9), (11, 9), (11, 15), (9, 15)), list.Before(tree.Find("course")!.Id).Cast<CUiDrawPolygon>().Last().Points);
	}

	[Fact]
	public void A_bar_with_a_style_is_cut_at_its_shape_and_its_tip_with_it()
	{
		static List<CUiDrawPolygon> Bar(string value)
		{
			var files = new UiFiles($$"""
				style = { name = "card" shape = { cut = { lower_right = 8 } } }
				window = { name = "w" column = {
					meter = { name = "course" style = card value = {{value}} tip = "#FF0000" tip_past = 0 width = 100 height = 20 colours = { "#FFFFFF" "#000000" } }
				} }
				""");
			(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
			files.NoProblems();
			return new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()).Build().Before(tree.Find("course")!.Id).Cast<CUiDrawPolygon>().ToList();
		}
		List<CUiDrawPolygon> half = Bar("0.5");
		Assert.Equal(5, half[0].Points.Count);
		Assert.Equal((0f, 50f, 20f), (half[1].Points.Min(p => p.X), half[1].Points.Max(p => p.X), half[1].Points.Max(p => p.Y)));
		Assert.Equal((49f, 51f, 20f), (half[2].Points.Min(p => p.X), half[2].Points.Max(p => p.X), half[2].Points.Max(p => p.Y)));
		// Near its end the cut corner takes its part of both: nothing is drawn past the shape.
		Assert.All(Bar("0.97").SelectMany(part => part.Points), p => Assert.True(p.X + p.Y <= 112.001f, $"{p}"));
	}

	[Fact]
	public void A_sweep_of_a_nodes_own_fills_its_meter_and_runs_its_number_up_in_its_own_form()
	{
		var files = new UiFiles("""
			window = { name = "w" column = {
				label = { name = "points" text = "1,204 won" size = 20 }
				meter = { name = "course" value = 0.5 width = 20 height = 4 colours = { "#FFFFFF" "#000000" } }
			} }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		CUiDrawList list = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look())
		{
			Words = node => node.Name == "points" ? "1,204 won" : null,
			Motion = _ => new OpenHOI3.Interface.Ui.Motion.CUiAnimFrame { Sweep = 0.5 },
		}.Build();
		Assert.Equal("602 won", list.Before(tree.Find("points")!.Id).OfType<CUiDrawText>().Single().Text);
		Assert.Equal(5, list.Before(tree.Find("course")!.Id).Cast<CUiDrawPolygon>().Last().Points[1].X);
	}

	[Fact]
	public void A_plate_with_a_cut_corner_a_key_and_a_text_are_drawn_command_by_command()
	{
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root, UiFiles files) = Laid();
		CUiDrawList list = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()) { Measure = UiLayoutTests.Measure }.Build();
		int column = tree.Root.Children[0].Id, title = tree.Find("title")!.Id, ok = tree.Find("ok")!.Id;
		Assert.Empty(list.Before(tree.Root.Id));
		IReadOnlyList<CUiDrawCommand> plate = list.Before(column);
		Assert.Equal(3, plate.Count);
		var shadow = Assert.IsType<CUiDrawShadow>(plate[0]);
		Assert.Equal(new CUiRect(0, 0, 200, 74), shadow.Rect);
		Assert.Equal((0.0, 2.0), shadow.Offset);
		Assert.Equal(4, shadow.Blur);
		Assert.Equal(12, shadow.Shape.CutLowerRight);
		var body = Assert.IsType<CUiDrawPolygon>(plate[1]);
		Assert.Equal(Points((0, 0), (200, 0), (200, 62), (188, 74), (0, 74)), body.Points);
		Assert.Equal(Hex("#101010"), body.Colour);
		var edge = Assert.IsType<CUiDrawLine>(plate[2]);
		Assert.Equal(Points((0, 1), (200, 1)), edge.Points);
		Assert.Equal(2, edge.Width);
		var words = Assert.IsType<CUiDrawText>(Assert.Single(list.Before(title)));
		Assert.Equal("ab", words.Text);
		Assert.Equal(new CUiRect(10, 10, 20, 20), words.Box);
		IReadOnlyList<CUiDrawCommand> key = list.Before(ok);
		Assert.Equal(3, key.Count);
		Assert.Equal(Points((10, 38), (14, 34), (186, 34), (190, 38), (190, 60), (186, 64), (14, 64), (10, 60)),
			Assert.IsType<CUiDrawPolygon>(key[0]).Points);
		Assert.Equal(Points((10, 34), (13, 34), (13, 64), (10, 64)), Assert.IsType<CUiDrawPolygon>(key[1]).Points);
		var caption = Assert.IsType<CUiDrawText>(key[2]);
		Assert.Equal(new CUiRect(15, 34, 170, 30), caption.Box);
		Assert.Equal(EUiTextAlign.Centre, caption.Style.Align);
		Assert.Equal(7, list.Commands.Count);
	}

	[Fact]
	public void A_hover_patches_the_keys_commands_where_they_stand_and_keeps_the_rest()
	{
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root, UiFiles files) = Laid();
		int ok = tree.Find("ok")!.Id;
		var hover = new HashSet<string> { "hover" };
		CUiComputedStyle hovered = new CUiStyleSheet(files.Look()).Compute("key", hover, null, tree.Find("ok"));
		var builder = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look());
		CUiDrawList list = builder.Build();
		list.Taken();
		List<CUiDrawCommand> plate = list.Before(tree.Root.Children[0].Id).ToList();
		builder.Live = node => node == ok ? hovered : null;
		builder.Repaint(list, ok);
		Assert.True(list.Dirty);
		Assert.Equal(new HashSet<int> { ok }, list.Changed);
		var lift = Assert.IsType<CUiDrawTransform>(list.Before(ok)[0]);
		Assert.Equal(-2, lift.Dy);
		Assert.False(Assert.IsType<CUiDrawTransform>(Assert.Single(list.After(ok))).Push);
		Assert.Equal(plate, list.Before(tree.Root.Children[0].Id));
		Assert.Equal(9, list.Commands.Count);
		Assert.IsType<CUiDrawTransform>(list.Commands[^1]);
	}

	[Fact]
	public void A_gradient_runs_through_the_middle_from_its_start_so_its_colours_fall_on_opposite_corners()
	{
		(Vector2 from, Vector2 to) = CUiDrawListBuilder.GradientLine(new CUiRect(0, 0, 100, 50), 0);
		Assert.Equal(new Vector2(50, 50), from);            // at nought degrees `from` is at the bottom
		Assert.Equal(new Vector2(50, 0), to);
		(from, to) = CUiDrawListBuilder.GradientLine(new CUiRect(0, 0, 100, 100), 45);
		Assert.Equal(0, from.X, 3);                          // a square's diagonal: corner to corner
		Assert.Equal(100, from.Y, 3);
		Assert.Equal(100, to.X, 3);
		Assert.Equal(0, to.Y, 3);
	}

	[Fact]
	public void A_picture_is_fitted_as_object_fit_has_it_and_only_a_mask_is_tinted()
	{
		var files = new UiFiles("masks = { GFX_sign }");
		var tree = CUiTreeBuilder.Build(files.Set, new OpenHOI3.Content.Ui.CUiWindow("w", OpenHOI3.Content.Ui.Values.CUiProps.Empty,
			new List<OpenHOI3.Content.Ui.CUiNode>(), new List<string>(), "x", 1, 0), new OpenHOI3.Interface.Ui.Conditions.CUiConditionSet());
		var root = new CUiBox { Node = 0 };
		var pictures = new UiLayoutBuilderTests.Pictures { ["GFX_photo"] = (200, 100, 1), ["GFX_sign"] = (20, 20, 1) };
		var builder = new CUiDrawListBuilder(tree, root, new Dictionary<int, CUiComputedStyle>(), files.Look()) { Pictures = pictures };
		var rect = new CUiRect(0, 0, 100, 100);
		CUiDrawPicture contain = builder.Picture(0, "GFX_photo", "", 1, "contain", (0.5, 0.5), null, null, rect, OpenHOI3.Interface.Ui.Shapes.CUiShape.Rectangle, 1)!;
		Assert.Equal(new CUiRect(0, 25, 100, 50), contain.Dest);
		CUiDrawPicture cover = builder.Picture(0, "GFX_photo", "", 1, "cover", (0.5, 0.5), null, null, rect, OpenHOI3.Interface.Ui.Shapes.CUiShape.Rectangle, 1)!;
		Assert.Equal(rect, cover.Dest);
		Assert.Equal(new CUiRect(0.25, 0, 0.5, 1), cover.Source);
		CUiDrawPicture small = builder.Picture(0, "GFX_sign", "", 1, "scale_down", (0, 1), CUiRgba.White, null, rect, OpenHOI3.Interface.Ui.Shapes.CUiShape.Rectangle, 1)!;
		Assert.Equal(new CUiRect(0, 80, 20, 20), small.Dest);
		Assert.True(small.Mask);
		Assert.Equal(CUiRgba.White, small.Tint);
		Assert.Null(builder.Picture(0, "GFX_photo", "", 1, "none", (0.5, 0.5), CUiRgba.White, null, rect, OpenHOI3.Interface.Ui.Shapes.CUiShape.Rectangle, 1)!.Tint);
	}

	[Fact]
	public void A_picture_drawn_through_a_material_hands_the_shader_its_tint_and_a_fill_its_colour_as_base()
	{
		var files = new UiFiles("""
			masks = { GFX_sign }
			style = { name = "s" layers = {
				plate = { kind = fill material = brushed colour = "#102030" }
				sign = { kind = picture sprite = GFX_sign material = brushed tint = "#FF0000" }
			} }
			window = { name = "w" row = { style = s width = 20 height = 20 } }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		var materials = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()).Build()
			.Before(tree.Root.Children[0].Id).OfType<CUiDrawMaterial>().ToList();
		Assert.Equal(2, materials.Count);
		Assert.Equal(Hex("#102030"), materials[0].Base);
		Assert.Equal(CUiRgba.White, materials[0].Tint);                // a fill has no tint: the shader reads white
		Assert.Equal("GFX_sign", materials[1].Sprite);
		Assert.Equal(Hex("#FF0000"), materials[1].Tint);
	}

	[Fact]
	public void The_alpha_drawn_is_the_colours_times_the_layers_the_nodes_every_ancestors_and_the_windows_fade()
	{
		var files = new UiFiles("""
			style = { name = "s" opacity = 0.5 layers = { body = { kind = fill colour = "#FFFFFF80" alpha = 0.5 } } }
			window = { name = "w" column = { opacity = 0.5 width = 10 height = 10 row = { style = s width = 10 height = 10 } } }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		var builder = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()) { Fade = 0.5 };
		CUiDrawList list = builder.Build();
		var body = Assert.IsType<CUiDrawPolygon>(Assert.Single(list.Before(tree.Root.Children[0].Children[0].Id)));
		Assert.Equal(128 / 255.0 * 0.5 * 0.5 * 0.5 * 0.5, body.Colour.A, 9);
	}

	[Fact]
	public void A_meter_of_blocks_lights_the_nearest_count_and_with_partial_clips_the_last_in_part()
	{
		static List<CUiDrawCommand> Meter(string value, string partial)
		{
			var files = new UiFiles($$"""
				window = { name = "w" row = { meter = { name = "m" form = blocks count = 10 gap = 2 value = {{value}} partial = {{partial}}
					width = 100 height = 10 colours = { "#FFFFFF" "#000000" } } } }
				""");
			(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
			return new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()).Build().Before(tree.Find("m")!.Id).ToList();
		}
		int Lit(List<CUiDrawCommand> commands) => commands.OfType<CUiDrawPolygon>().Count(p => p.Colour == CUiRgba.White);
		Assert.Equal(3, Lit(Meter("0.34", "no")));
		Assert.Equal(4, Lit(Meter("0.35", "no")));
		List<CUiDrawCommand> partial = Meter("0.35", "yes");
		Assert.Equal(4, Lit(partial));
		var clip = partial.OfType<CUiDrawClip>().First();
		Assert.Equal(3 * 10.2, clip.Rect.X, 6);
		Assert.Equal(8.2 / 2, clip.Rect.W, 6);
	}

	[Fact]
	public void A_meter_has_as_many_blocks_as_the_fact_its_count_is_bound_to()
	{
		var files = new UiFiles("""
			window = { name = "w" row = { meter = { name = "m" form = blocks count = "[fact.vc_number]" gap = 0 value = 1
				width = 100 height = 10 colours = { "#FFFFFF" "#000000" } } } }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		int blocks = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()) { Sources = new Handed() }.Build().Before(tree.Find("m")!.Id).OfType<CUiDrawPolygon>().Count();
		Assert.Equal(20, blocks);
	}

	[Fact]
	public void The_hit_area_is_the_drawn_shape_the_uppermost_takes_the_pointer_and_a_plate_swallows_it()
	{
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root, _) = Laid();
		CUiHits hits = CUiHits.Build(tree, root, layout.Styles, new UiFiles().Look());
		Assert.Equal(new[] { tree.Root.Children[0].Id, tree.Find("ok")!.Id }, hits.Areas.Select(area => area.Node));
		Assert.Equal("ok", hits.At(100, 50)!.Name);
		Assert.Equal(tree.Root.Children[0].Id, hits.At(11, 35)!.Node);      // in the key's cut corner: the plate under it
		Assert.False(hits.At(11, 35)!.Presses);
		Assert.Null(hits.At(195, 70));                                     // in the plate's cut corner: through to the map
		Assert.Equal(tree.Root.Children[0].Id, hits.At(20, 15)!.Node);     // a label takes no pointer
	}

	[Fact]
	public void The_part_a_window_is_dragged_by_takes_the_pointer_without_a_style()
	{
		var files = new UiFiles("""
			style = { name = "plate" layers = { body = { kind = fill colour = "#101010" } } }
			window = { name = "w" grip = head column = { style = plate width = 100 height = 100
				column = { name = "head" width = 100 height = 30 label = { text = "x" hit = none } }
			} }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		Assert.NotEqual("head", CUiHits.Build(tree, root, layout.Styles, files.Look()).At(50, 10)!.Name);
		CUiHits held = CUiHits.Build(tree, root, layout.Styles, files.Look(), grip: "head");
		Assert.Equal("head", held.At(50, 10)!.Name);
		Assert.False(held.At(50, 10)!.Presses);
		Assert.NotEqual("head", held.At(50, 60)!.Name);
	}

	[Fact]
	public void Siblings_whose_areas_overlap_are_reported_unless_the_later_says_over_and_hit_grows_or_takes_the_parents()
	{
		var files = new UiFiles("""
			window = { name = "w" free = { width = 100 height = 100
				key = { name = "d" at = { 0 50 } size = { 10 10 } hit = parent }
				key = { name = "a" at = { 0 0 } size = { 50 20 } }
				key = { name = "b" at = { 40 0 } size = { 50 20 } }
				key = { name = "c" at = { 40 0 } size = { 50 20 } over = yes hit = { grow = 4 } }
				label = { name = "e" text = "x" hit = none }
			} }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		CUiHits hits = CUiHits.Build(tree, root, layout.Styles, files.Look());
		var overlaps = hits.Overlaps().Select(pair => (pair.Earlier.Name, pair.Later.Name)).ToList();
		Assert.Contains(("a", "b"), overlaps);
		Assert.DoesNotContain(overlaps, pair => pair.Item2 == "c");      // the later says over
		Assert.Contains(("d", "a"), overlaps);
		Assert.Equal("c", hits.At(92, 22)!.Name);                         // four past its shape
		Assert.Equal("d", hits.At(99, 99)!.Name);                         // its parent's whole shape, under the rest
		Assert.True(hits.Areas.Single(area => area.Name == "d").Declared);
	}
}
