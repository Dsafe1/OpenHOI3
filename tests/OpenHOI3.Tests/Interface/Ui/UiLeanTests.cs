using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Groups;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>A <c>lean</c> group: a plane leant about an edge, pressed where it is drawn (<c>docs/mechanics/uilanguage.md</c>, section 15.3).</summary>
public class UiLeanTests
{
	private static readonly CUiRect Plane = new(100, 200, 400, 100);

	[Theory]
	[InlineData("bottom", 100, 300)]
	[InlineData("top", 500, 200)]
	[InlineData("left", 100, 200)]
	[InlineData("right", 500, 300)]
	public void The_edge_it_leans_about_does_not_move(string about, double x, double y)
	{
		(double toX, double toY) = new CUiLean(Plane, 50, about, 700).Forward(x, y);
		Assert.Equal((x, y), (System.Math.Round(toX, 9), System.Math.Round(toY, 9)));
	}

	[Fact]
	public void The_far_edge_comes_nearer_and_narrows()
	{
		var lean = new CUiLean(Plane, 60, "bottom", 1000);
		double k = 1000 / (1000 + 100 * System.Math.Sin(System.Math.PI / 3));
		(double x, double y) = lean.Forward(100, 200);
		Assert.Equal(300 - 200 * k, x, 9);
		Assert.Equal(300 - 50 * k, y, 9);
	}

	[Theory]
	[InlineData("bottom")]
	[InlineData("top")]
	[InlineData("left")]
	[InlineData("right")]
	public void What_is_drawn_is_read_back_to_where_it_lies(string about)
	{
		var lean = new CUiLean(Plane, 42, about, 600);
		foreach ((double x, double y) in new[] { (120.0, 210.0), (333.0, 255.0), (490.0, 299.0) })
		{
			(double toX, double toY) = lean.Forward(x, y);
			(double backX, double backY) = lean.Back(toX, toY)!.Value;
			Assert.Equal(x, backX, 6);
			Assert.Equal(y, backY, 6);
		}
	}

	[Fact]
	public void A_point_past_the_horizon_lies_nowhere_on_it()
	{
		Assert.Null(new CUiLean(Plane, 80, "bottom", 100).Back(300, 0));
	}

	[Fact]
	public void A_key_in_it_is_pressed_where_it_is_drawn_and_not_where_it_would_lie_flat()
	{
		var files = new UiFiles("""
			window = { name = "w" group = { effect = lean angle = 60 about = bottom distance = 1000 width = 400 height = 100
				row = { width = fill height = fill
					key = { name = "a" width = fill height = fill }
					key = { name = "b" width = fill height = fill }
				}
			} }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		files.NoProblems();
		CUiHits hits = CUiHits.Build(tree, root, layout.Styles, files.Look());
		Assert.Equal("a", hits.At(195, 70)!.Name);
		Assert.Equal("b", hits.At(205, 70)!.Name);
		Assert.Null(hits.At(195, 20));                      // flat it would be there; leant, the plane ends below
		Assert.Null(hits.At(2, 58));                        // and its far edge is narrower than its near
	}

	[Fact]
	public void The_group_is_drawn_through_its_mapping()
	{
		var files = new UiFiles("""
			window = { name = "w" group = { effect = lean angle = 20 width = 300 height = 80 key = { name = "a" width = fill height = fill } } }
			""");
		(CUiTree tree, CUiLayoutBuilder layout, CUiBox root) = UiLayoutBuilderTests.Lay(files, "w");
		CUiDrawGroup group = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look()).Build().Commands.OfType<CUiDrawGroup>().First();
		Assert.Equal(new CUiLean(new CUiRect(0, 0, 300, 80), 20, "bottom", 1600), group.Lean);
	}

	[Fact]
	public void Another_effect_of_a_group_is_reported_as_not_had_yet()
	{
		var files = new UiFiles("window = { name = \"w\" group = { effect = tilt width = 300 } }");
		Assert.Contains(files.Problems, problem => problem.Contains("tilt"));
	}
}
