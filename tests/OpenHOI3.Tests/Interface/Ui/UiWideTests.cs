using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>A panel made as large as the room it stands in (<c>docs/mechanics/uilanguage.md</c>, section 10.4).</summary>
public class UiWideTests
{
	private const string Page = """
		animation = { name = grows kind = grow time = 0.2 }
		style = { name = "card" layers = { body = { kind = fill colour = "#102030" } } }
		style = { name = "ground" layers = { body = { kind = fill colour = "#000000" } } }
		window = {
			name = "w"
			column = { width = fill height = fill
				label = { name = "head" height = 40 width = fill }
				stack = { name = "area" width = fill height = fill wide_area = yes pad = 10
					row = { width = fill height = fill gap = 10
						column = { name = "left" style = card width = 200 height = fill }
						column = { name = "holder" width = fill most_width = 300 height = fill gap = 10 pad = 5
							column = { name = "nations" style = card widens = grows wide_style = ground width = fill height = 100
								row = { name = "rows" width = fill height = 20 when = { fact = { wide = nations } height = 30 } }
							}
							column = { name = "under" style = card width = fill height = fill }
						}
					}
					column = { name = "over" width = 50 height = 50 }
				}
			}
		}
		""";

	private static (CUiTree Tree, CUiLayoutBuilder Builder, CUiBox Root) Lay(UiFiles files, bool wide, bool covers)
	{
		var conditions = new CUiConditionSet(files.Look(), 1000);
		if (wide)
		{
			conditions.Facts["wide"] = "nations";
		}
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], conditions, files.Problems.Add, files.Look());
		CUiTreeNode panel = CUiWide.Find(tree.Nodes.Where(CUiWide.Widens), "nations")!;
		var builder = new CUiLayoutBuilder(new CUiStyleSheet(files.Look()), conditions)
		{
			Wide = wide ? new CUiWide(panel) { Covers = covers, Kept = (290, 100) } : null,
		};
		CUiBox root = builder.Build(tree);
		root.Width = root.Height = CUiLength.Fill;
		var options = new CUiLayoutOptions(UiLayoutTests.Measure);
		CUiLayout.Run(root, options, 1000, 640);
		builder.PlaceWide(root, options);
		return (tree, builder, root);
	}

	private static CUiRect? At(CUiTree tree, CUiLayoutBuilder builder, string name) =>
		builder.Boxes.TryGetValue(tree.Find(name)!.Id, out CUiBox? box) ? box.Rect : null;

	[Fact]
	public void On_its_way_it_has_all_of_the_area_and_the_page_under_it_stands_as_it_did()
	{
		var files = new UiFiles(Page);
		(CUiTree tree, CUiLayoutBuilder rest, _) = Lay(files, wide: false, covers: false);
		(CUiTree again, CUiLayoutBuilder wide, CUiBox root) = Lay(files, wide: true, covers: false);
		files.NoProblems();
		Assert.Equal(new CUiRect(10, 50, 980, 580), At(again, wide, "nations"));             // the area, less its pad
		Assert.Equal(30, At(again, wide, "rows")!.Value.H);                                  // what it holds knows of it by the fact
		foreach (string other in new[] { "head", "left", "holder", "under", "over" })
		{
			Assert.Equal(At(tree, rest, other), At(again, wide, other));
		}
		Assert.Equal(again.Find("nations")!.Id, CUiDrawOrder.Walk(root, again).Last(box => box.Node >= 0 && again.Nodes[box.Node].Name == "nations").Node);
		Assert.Same(wide.Boxes[again.Find("nations")!.Id], root.Children[^1]);              // over all the rest
		Assert.DoesNotContain(CUiDrawOrder.Walk(root, again), box => box.Node < 0);          // nothing is left of what kept its place
	}

	[Fact]
	public void Arrived_it_covers_the_page_and_nothing_else_of_the_area_is_laid_out()
	{
		var files = new UiFiles(Page);
		(CUiTree tree, CUiLayoutBuilder wide, _) = Lay(files, wide: true, covers: true);
		files.NoProblems();
		Assert.Equal(new CUiRect(10, 50, 980, 580), At(tree, wide, "nations"));
		Assert.Equal(new CUiRect(0, 0, 1000, 40), At(tree, wide, "head"));                   // outside the area
		Assert.NotNull(At(tree, wide, "holder"));                                           // what it stands in stays, for what its elements stand in
		Assert.Null(At(tree, wide, "left"));
		Assert.Null(At(tree, wide, "under"));
		Assert.Null(At(tree, wide, "over"));
		CUiWide covers = wide.Wide!;
		Assert.True(covers.Hides(tree.Find("left")!));
		Assert.False(covers.Hides(tree.Find("holder")!));
		Assert.False(covers.Hides(tree.Find("rows")!));
		Assert.False(covers.Hides(tree.Find("head")!));
	}

	[Fact]
	public void It_is_drawn_on_a_plate_of_its_own_and_on_its_way_cut_to_what_it_has_uncovered()
	{
		var files = new UiFiles(Page);
		(CUiTree tree, CUiLayoutBuilder wide, CUiBox root) = Lay(files, wide: true, covers: false);
		int id = tree.Find("nations")!.Id;
		(double, double)? size = (300, 200);
		var drawer = new CUiDrawListBuilder(tree, root, wide.Styles, files.Look())
		{
			Growing = node => node == id ? size : null,
			Under = node => node == id ? new CUiStyleSheet(files.Look()).Compute("ground") : null,
		};
		CUiDrawList list = drawer.Build();
		List<CUiDrawCommand> own = list.Commands.Where(command => command.Node == id).ToList();
		Assert.Equal("wide", Assert.IsType<CUiDrawGroup>(own[0]).Effect);
		var plates = own.OfType<CUiDrawPolygon>().ToList();
		Assert.Equal(2, plates.Count);                                                       // the ground, then its own
		Assert.All(plates, plate => Assert.Equal(310, plate.Points.Max(point => point.X)));
		Assert.Equal(new CUiRect(10, 50, 300, 200), own.OfType<CUiDrawClip>().First(clip => clip.Push).Rect);
		CUiCanvasItem plan = CUiCanvasPlan.Build(list.Commands);
		size = null;
		drawer.Repaint(list, id);                                                            // arrived: nothing made again
		List<(CUiCanvasItem Old, CUiCanvasItem New)>? changed = CUiCanvasPlan.Changed(plan, CUiCanvasPlan.Build(list.Commands));
		Assert.NotNull(changed);
		Assert.Equal(2, changed!.Count);                                                     // its plate and its cut
	}

	[Fact]
	public void Its_way_goes_by_the_clock_and_turned_round_begins_where_it_was()
	{
		var way = new CUiWideWay("w", "nations");
		CUiRect place = new(100, 100, 200, 100), room = new(0, 0, 1000, 500);
		var motion = new CUiMotionSpec(0.2, CUiEaseSpec.Linear);
		static void Near(CUiRect wanted, CUiRect found) => Assert.True(wanted.Holds(found, 1e-6) && found.Holds(wanted, 1e-6), $"{wanted} {found}");
		way.Send(true, place, motion);
		Assert.Equal(place, way.At(4, room));                                                // laid out for it, and not yet on its way
		Assert.False(way.Arrived(4));
		way.Begin(5);
		way.Begin(5.05);                                                                     // it has begun
		Assert.Equal(place, way.At(5, room));
		Near(new CUiRect(50, 50, 600, 300), way.At(5.1, room));
		Assert.False(way.Arrived(5.1));
		way.Send(false, way.At(5.1, room), motion);
		way.Begin(5.1);
		Near(new CUiRect(50, 50, 600, 300), way.At(5.1, place));
		Assert.True(way.Arrived(5.3));
		Assert.Equal(place, way.At(5.3, place));
		way.Send(true, place, CUiMotionSpec.Instant);                                        // no motion: there at once
		Assert.True(way.Arrived(6));
		Assert.Equal(room, way.At(6, room));
	}

	[Fact]
	public void Without_an_area_it_has_the_window_and_the_panel_of_the_window_that_asks_is_meant()
	{
		var files = new UiFiles("""
			window = { name = "w" row = { width = fill height = fill
				column = { name = "a" widens = yes width = 100 height = fill } column = { name = "b" widens = no width = 100 height = fill } } }
			""");
		files.NoProblems();
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], new CUiConditionSet(files.Look()), files.Problems.Add, files.Look());
		Assert.Same(tree.Root, new CUiWide(tree.Find("a")!).Area);
		Assert.True(CUiWide.Widens(tree.Find("a")!));
		Assert.False(CUiWide.Widens(tree.Find("b")!));
		Assert.Null(CUiWide.Find(tree.Nodes.Where(CUiWide.Widens), "b"));
	}

	[Fact]
	public void A_panel_without_a_name_or_with_an_animation_nobody_declares_is_reported()
	{
		var files = new UiFiles("""
			window = { name = "w" column = { widens = grown wide_style = nowhere width = 10 height = 10
				key = { width = 5 height = 5 press = { widen = "x" } } } }
			""");
		files.Single("needs a `name`");
		files.Single("no animation is called `grown`");
		files.Single("no style is called `nowhere`");
	}

	[Fact]
	public void A_scroll_put_somewhere_at_once_goes_as_far_as_there_is_room()
	{
		var place = new CUiScrolling();
		place.Laid(100, 350);
		place.Stand(120);
		Assert.Equal((120d, 120d), (place.At, place.Aim));
		place.Stand(900);
		Assert.Equal(250, place.At);
	}
}
