using System;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Ui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>A marker's two views (<c>docs/mechanics/uilanguage.md</c>, section 11.7): when it opens and closes, how each of its parts goes, what is pressed.</summary>
public class UiMarkerViewTests
{
	private const string Marker = """
		theme = { name = "t" default = yes tokens = { colour = { plate = "#101010" lit = "#ED291F" } motion = { view = { time = 0.2 ease = linear } } number = { motion_pace = 1.5 } } }
		style = { name = "plate" shape = { cut = 7 } layers = { glow = { kind = glow reach = 12 colour = @colour.lit } body = { kind = fill colour = @colour.plate } edge = { kind = line side = all width = 1 colour = @colour.lit } } }
		marker = {
			name = "openhoi_battle_marker"
			views = { opens = 105 closes = 120 size = { 20 20 } grip = 3 as = @motion.view }
			free = { width = 92 height = 34
				spacer = { style = plate at = { 0 0 } size = { 92 34 } far = { size = { 20 14 } } }
				meter = { value = 0.5 at = { 6 26 } size = { 80 4 } seen_from = near far = { at = { 26 15 } size = { 40 2 } } }
				meter = { value = 0.5 form = ring at = { 36 7 } size = { 20 20 } seen_from = far }
				meter = { value = 0.5 at = { 0 0 } size = { 10 10 } }
			}
		}
		""";

	private static CUiDrawList Drawn(UiFiles files, bool views = true)
	{
		CUiWindow window = files.Set.FindMarker("openhoi_battle_marker")!;
		var conditions = new CUiConditionSet(files.Look(), 1920);
		CUiTree tree = CUiTreeBuilder.Build(files.Set, window, conditions, files.Problems.Add, files.Look());
		var layout = new CUiLayoutBuilder(new CUiStyleSheet(files.Look()), conditions);
		CUiBox root = layout.Build(tree);
		CUiLayout.Run(root, new CUiLayoutOptions(UiLayoutTests.Measure), 1920, 1080);
		return new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()) { Measure = UiLayoutTests.Measure, Views = views }.Build();
	}

	private static CUiFarView[] Fars(CUiDrawList list) => list.Commands.OfType<CUiDrawGroup>().Where(group => group.Push && group.Far is not null).Select(group => group.Far!).ToArray();

	[Fact]
	public void Each_part_with_a_far_view_stands_in_a_group_of_its_own_and_no_other_does()
	{
		var files = new UiFiles(Marker);
		CUiDrawList list = Drawn(files);
		files.NoProblems();
		CUiFarView[] fars = Fars(list);
		Assert.Equal(3, fars.Length);
		Assert.Equal(fars.Length * 2, list.Commands.OfType<CUiDrawGroup>().Count());
		Assert.Empty(Drawn(files, views: false).Commands.OfType<CUiDrawGroup>());
		// The plate is narrowed about its middle, 92 by 34 to 20 by 14, and not scaled; the bar goes to its place and is scaled.
		Assert.Equal(((46.0, 17.0), (0.0, 0.0), (36.0, 10.0), 1.0), (fars[0].Middle, fars[0].Move, fars[0].Narrow, fars[0].Scale));
		Assert.Equal(((0.0, -12.0), (0.0, 0.0), 0.5), (fars[1].Move, fars[1].Narrow, fars[1].Scale));
		Assert.Equal((EUiSeenFrom.Both, EUiSeenFrom.Near, EUiSeenFrom.Far), (fars[0].Seen, fars[1].Seen, fars[2].Seen));
	}

	[Fact]
	public void Open_it_is_as_it_is_laid_out_and_shut_it_is_the_far_view()
	{
		CUiFarView[] fars = Fars(Drawn(new UiFiles(Marker)));
		Assert.Equal(new[] { 1.0, 1.0, 0.0 }, fars.Select(far => far.At(1).Alpha));
		Assert.Equal(new[] { 1.0, 0.0, 1.0 }, fars.Select(far => far.At(0).Alpha));
		Assert.Equal(new CUiFarPose(0, 0, 1, 0, 0, 1), fars[0].At(1));
		Assert.Equal(new CUiFarPose(0, 0, 1, 36, 10, 1), fars[0].At(0));
		Assert.Equal((18.0, -6.0), (fars[0].At(0.5).NarrowX, fars[1].At(0.5).Dy));
		// The one is nearly gone before the other shows: never both half clear, and neither ever comes back on the way.
		(double near, double far) was = (0, 1);
		for (double open = 0; open <= 1; open += 0.01)
		{
			(double near, double far) now = (fars[1].At(open).Alpha, fars[2].At(open).Alpha);
			Assert.True(now.near >= was.near && now.far <= was.far && Math.Min(now.near, now.far) < 0.15, $"{open}: {now}");
			was = now;
		}
	}

	private static CMarkerViews Views(UiFiles files) => CMarkerViews.Of(files.Set.FindMarker("openhoi_battle_marker")!.Props, files.Look())!;

	[Fact]
	public void It_opens_under_the_one_height_and_closes_over_the_other_and_between_them_stays_as_it_is()
	{
		CMarkerViews views = Views(new UiFiles(Marker));
		Assert.False(views.IsNear(110, was: false));
		Assert.True(views.IsNear(104, was: false));
		Assert.True(views.IsNear(110, was: true));
		Assert.True(views.IsNear(120, was: true));
		Assert.False(views.IsNear(121, was: true));
		// By the theme's motion, at its pace.
		Assert.Equal((0.3, 3f), (Math.Round(views.Way.Time, 6), views.Grip));
		Assert.Equal((0.0, 0.5, 1.0), (views.OpenAt(0), Math.Round(views.OpenAt(0.15), 6), views.OpenAt(1)));
	}

	[Fact]
	public void It_is_pressed_on_the_box_it_is_drawn_as()
	{
		CMarkerViews views = Views(new UiFiles(Marker));
		var near = new Vector2(92, 34);
		Assert.True(views.Holds(new Vector2(48, 0), near, 1));
		Assert.False(views.Holds(new Vector2(50, 0), near, 1));
		Assert.True(views.Holds(new Vector2(12, -12), near, 0));
		Assert.False(views.Holds(new Vector2(14, 0), near, 0));
		Assert.True(views.Holds(new Vector2(30, 0), near, 0.5));
	}

	[Fact]
	public void A_pointer_opens_one_after_a_moment_and_shuts_it_as_it_leaves()
	{
		var pointer = new CMarkerPointer<string>();
		pointer.Take("a", 10, 0.08);
		Assert.Null(pointer.Opened);
		pointer.Take("a", 10.05, 0.08);
		Assert.Null(pointer.Opened);
		pointer.Take("a", 10.09, 0.08);
		Assert.Equal("a", pointer.Opened);
		pointer.Take("b", 10.1, 0.08);
		Assert.Null(pointer.Opened);
		pointer.Take("b", 10.2, 0.08);
		Assert.Equal("b", pointer.Opened);
		pointer.Take(null, 10.21, 0.08);
		Assert.Null(pointer.Opened);
	}

	[Fact]
	public void A_marker_of_one_view_is_as_it_was_and_what_is_declared_of_none_is_told()
	{
		var plain = new UiFiles("""marker = { name = "openhoi_battle_marker" free = { width = 10 height = 10 spacer = { at = { 0 0 } size = { 4 4 } } } }""");
		plain.NoProblems();
		Assert.Null(CMarkerViews.Of(plain.Set.FindMarker("openhoi_battle_marker")!.Props, plain.Look()));

		var files = new UiFiles("""
			marker = { name = "openhoi_battle_marker" views = { opens = 120 closes = 100 size = { 4 4 } } free = { width = 10 height = 10 } }
			marker = { name = "openhoi_allied_battle_marker" free = { width = 10 height = 10 spacer = { seen_from = near } } }
			window = { name = "w" free = { width = 10 height = 10 spacer = { far = { size = { 4 4 } } } } }
			""");
		files.Single("closes at a height under the one it opens at");
		files.Single("has a far view and its marker has no `views`");
		files.Single("has a far view and stands in no marker");
		// It closes where it opens.
		CMarkerViews views = Views(files);
		Assert.Equal((120f, 120f), (views.Opens, views.Closes));

		var without = new UiFiles("""marker = { name = "openhoi_battle_marker" views = { closes = 100 } free = { width = 10 height = 10 } }""");
		without.Single("need `opens` and `size`");
	}

	[Fact]
	public void A_theme_may_have_a_marker_whole_for_itself()
	{
		var files = new UiFiles("""
			theme = { name = plain } theme = { name = old } theme = { name = older parent = old }
			marker = { name = "openhoi_battle_marker" views = { opens = 100 closes = 120 size = { 4 4 } } free = { width = 10 height = 10 } }
			marker = { name = "openhoi_battle_marker" theme = old free = { width = 30 height = 30 } }
			""");
		CUiWindow all = files.Set.FindMarker("openhoi_battle_marker")!, own = files.Set.FindMarker("openhoi_battle_marker", new[] { "old" })!;
		Assert.NotSame(all, own);
		Assert.True(all.Props.Has("views"));
		Assert.False(own.Props.Has("views"));
		Assert.Same(own, files.Set.FindMarker("openhoi_battle_marker", new[] { "older", "old" }));
		Assert.Same(all, files.Set.FindMarker("openhoi_battle_marker", new[] { "plain" }));
		Assert.Null(files.Set.FindMarker("openhoi_allied_battle_marker", new[] { "old" }));
	}
}
