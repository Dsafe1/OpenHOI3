using System;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Groups;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>A plate standing up off a leaning plane, pressed where it is drawn (<c>docs/mechanics/uilanguage.md</c>, section 15.3).</summary>
public class UiRaiseTests
{
	private static readonly CUiLean Bar = new(new CUiRect(-140, 955, 2200, 200), 41, "bottom", 6000);
	private static readonly CUiRect Key = new(300, 955, 344, 200);

	[Fact]
	public void Lying_down_it_is_the_planes_own()
	{
		var plate = new CUiRaise(Bar, Key, 0) { By = 18, Turn = 0.55, Near = 0.07 };
		foreach ((double x, double y) in new[] { (301.0, 960.0), (472.0, 1050.0), (640.0, 1150.0) })
		{
			(double X, double Y) expected = Bar.Forward(x, y), got = plate.Forward(x, y);
			Assert.Equal(expected.X, got.X, 9);
			Assert.Equal(expected.Y, got.Y, 9);
		}
	}

	[Theory]
	[InlineData("bottom")]
	[InlineData("top")]
	[InlineData("left")]
	[InlineData("right")]
	public void What_is_drawn_on_it_is_read_back_to_where_it_lies(string about)
	{
		var plate = new CUiRaise(new CUiLean(new CUiRect(0, 0, 900, 700), 41, about, 1600), new CUiRect(300, 200, 344, 200), 0.7) { By = 18, Turn = 0.55, Near = 0.07 };
		(double x, double y) = plate.Forward(410, 333);
		(double backX, double backY) = plate.Back(x, y)!.Value;
		Assert.Equal(410, backX, 6);
		Assert.Equal(333, backY, 6);
	}

	[Fact]
	public void Up_its_far_edge_stands_higher_and_its_foot_off_the_edge_and_nothing_beside_it_is_its()
	{
		var plate = new CUiRaise(Bar, Key, 1) { By = 18, Turn = 0.55, Near = 0.07 };
		Assert.True(plate.Forward(472, 955).Y < Bar.Forward(472, 955).Y - 30);
		Assert.Equal(1155 - 18, plate.Forward(472, 1155).Y, 9);
		(double x, double y) = plate.Forward(700, 1050);
		Assert.Null(plate.Back(x, y));
		CUiRect bounds = plate.Bounds();
		Assert.Equal(1155, bounds.Bottom, 6);               // the front under it, down to where it lay
		Assert.Equal(plate.Forward(472, 955).Y, bounds.Top, 6);
	}
}
