using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// A display list cut into the canvas items that draw it (<c>docs/mechanics/uilanguage.md</c>, section 19.1): runs of plain
/// commands, an item of its own for a material, a shadow and a mask, a run for another way of blending, a group for a
/// clip, a transform and a group node - and only the items a patch touched drawn again.
/// </summary>
public class UiCanvasPlanTests
{
	private const string Window = """
		theme = { name = "t" tokens = { colour = { plate = "#101010" key = "#202020" lit = "#ED291F" } } }
		style = { name = "plate" shape = { cut = { lower_right = 12 } } pad = 10
			layers = {
				under = { kind = shadow offset = { 0 2 } blur = 4 colour = "#00000080" }
				body  = { kind = fill material = brushed colour = @colour.plate }
				edge  = { kind = line side = top width = 2 colour = @colour.lit }
			}
		}
		style = { name = "key" shape = { cut = 4 } text = { size = 20 align = centre }
			layers = { body = { kind = fill colour = @colour.key } glow = { kind = fill colour = "#FFFFFF20" blend = add } }
			hover = { lift = 2 body = { colour = @colour.lit } }
		}
		window = { name = "w" column = { style = plate width = 200 gap = 4 clip = yes
			label = { name = "title" text = "ab" size = 20 }
			key = { name = "ok" style = key text = "OK" width = fill height = 30 }
			key = { name = "no" style = key text = "NO" width = fill height = 30 }
		} }
		""";

	private static (CUiTree Tree, CUiDrawListBuilder Builder, CUiDrawList List, UiFiles Files) Drawn()
	{
		var files = new UiFiles(Window);
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		var builder = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()) { Measure = UiLayoutTests.Measure };
		return (tree, builder, builder.Build(), files);
	}

	[Fact]
	public void A_list_is_cut_into_runs_and_items_of_their_own_in_its_order()
	{
		(_, _, CUiDrawList list, _) = Drawn();
		CUiCanvasItem plan = CUiCanvasPlan.Build(list.Commands);
		// The plate's shadow and its brushed body each by an item of their own, then its line and everything under the clip.
		Assert.Equal(new[] { EUiCanvasItem.Shadow, EUiCanvasItem.Material, EUiCanvasItem.Plain, EUiCanvasItem.Group },
			plan.Children.Select(item => item.Kind));
		CUiCanvasItem clipped = plan.Children[3];
		Assert.NotNull(clipped.Clip);
		// The title and the first key's body in one run; its added glow a run of its own; the caption and the second key's
		// body back in a run, then the second glow, then its caption.
		Assert.Equal(new[] { EUiCanvasItem.Plain, EUiCanvasItem.Blend, EUiCanvasItem.Plain, EUiCanvasItem.Blend, EUiCanvasItem.Plain },
			clipped.Children.Select(item => item.Kind));
		Assert.Equal("add", clipped.Children[1].Blend);
		Assert.Equal(list.Commands.Count - 2, plan.Walk().Sum(item => item.Commands.Count));     // all but the clip's two
	}

	[Fact]
	public void A_hover_draws_again_only_the_runs_that_hold_the_nodes_commands()
	{
		(CUiTree tree, CUiDrawListBuilder builder, CUiDrawList list, UiFiles files) = Drawn();
		CUiCanvasItem before = CUiCanvasPlan.Build(list.Commands);
		int no = tree.Find("no")!.Id;
		CUiComputedStyle plain = new CUiStyleSheet(files.Look()).Compute("key", null, null, tree.Find("no"));
		var lit = new CUiComputedStyle
		{
			Name = plain.Name, Shape = plain.Shape, Text = plain.Text,
			Layers = plain.Layers.Select(l => l.Name == "body" ? l with { Colour = OpenHOI3.Interface.Ui.Tokens.CUiRgba.White } : l).ToList(),
		};
		builder.Live = node => node == no ? lit : null;
		builder.Repaint(list, no);
		CUiCanvasItem after = CUiCanvasPlan.Build(list.Commands);
		List<(CUiCanvasItem Old, CUiCanvasItem New)>? changed = CUiCanvasPlan.Changed(before, after);
		Assert.NotNull(changed);
		// The three items that hold the key's commands - the run with its body, its glow, its caption's run - and nothing else.
		Assert.Equal(3, changed!.Count);
		Assert.All(changed, pair => Assert.Contains(no, pair.New.Nodes()));
		Assert.Equal(new[] { EUiCanvasItem.Plain, EUiCanvasItem.Blend, EUiCanvasItem.Plain }, changed.Select(pair => pair.New.Kind));
	}

	[Fact]
	public void A_lift_coming_in_changes_the_shape_and_a_lift_easing_only_sets_the_group_again()
	{
		(CUiTree tree, CUiDrawListBuilder builder, CUiDrawList list, UiFiles files) = Drawn();
		CUiCanvasItem rest = CUiCanvasPlan.Build(list.Commands);
		int ok = tree.Find("ok")!.Id;
		var hover = new HashSet<string> { "hover" };
		CUiComputedStyle hovered = new CUiStyleSheet(files.Look()).Compute("key", hover, null, tree.Find("ok"));
		builder.Live = node => node == ok ? hovered : null;
		builder.Repaint(list, ok);
		CUiCanvasItem lifted = CUiCanvasPlan.Build(list.Commands);
		Assert.Null(CUiCanvasPlan.Changed(rest, lifted));                // a transform where there was none: made again
		CUiComputedStyle halfway = new()
		{
			Name = hovered.Name, Shape = hovered.Shape, Text = hovered.Text, Layers = hovered.Layers, Lift = 1,
		};
		builder.Live = node => node == ok ? halfway : null;
		builder.Repaint(list, ok);
		CUiCanvasItem easing = CUiCanvasPlan.Build(list.Commands);
		List<(CUiCanvasItem Old, CUiCanvasItem New)>? changed = CUiCanvasPlan.Changed(lifted, easing);
		Assert.NotNull(changed);
		Assert.Contains(changed!, pair => pair.New.Kind == EUiCanvasItem.Group && pair.New.Transform is { Dy: -1 });
	}

	[Fact]
	public void A_close_that_opened_nothing_is_passed_over_and_one_of_an_outer_group_closes_the_inner()
	{
		var rect = new CUiRect(0, 0, 10, 10);
		var commands = new List<CUiDrawCommand>
		{
			new CUiDrawClip(1, false, rect),
			new CUiDrawClip(2, true, rect),
			new CUiDrawTransform(3, true),
			new CUiDrawPolygon(3, new List<System.Numerics.Vector2>(), OpenHOI3.Interface.Ui.Tokens.CUiRgba.White),
			new CUiDrawClip(2, false, rect),
			new CUiDrawPolygon(4, new List<System.Numerics.Vector2>(), OpenHOI3.Interface.Ui.Tokens.CUiRgba.White),
		};
		CUiCanvasItem plan = CUiCanvasPlan.Build(commands);
		Assert.Equal(new[] { EUiCanvasItem.Group, EUiCanvasItem.Plain }, plan.Children.Select(item => item.Kind));
		Assert.Equal(4, plan.Children[1].Commands[0].Node);
	}
}
