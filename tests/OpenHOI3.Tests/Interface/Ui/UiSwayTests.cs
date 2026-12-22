using System.Numerics;
using OpenHOI3.Interface.Ui.Groups;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>The map's camera as a <c>lean</c> or a <c>sway</c> group feels it (<c>docs/mechanics/uilanguage.md</c>, section 15.3).</summary>
public class UiSwayTests
{
	[Fact]
	public void It_is_felt_as_the_camera_moves_and_is_exactly_nought_once_that_stands()
	{
		var sway = new CUiSway();
		Assert.False(sway.Advance(new Vector3(1000, 500, 2), 0.01, 1));
		float x = 1000;
		for (int i = 0; i < 200; i++)
		{
			sway.Advance(new Vector3(x += 12, 500, 2), 0.01, 1);     // 12 of the map's pixels at a zoom of 2: 2400 of the screen's a second
		}
		Assert.InRange(sway.X, 0.99, 1.0);
		Assert.Equal(0, sway.Y);
		for (int i = 0; i < 400; i++)
		{
			sway.Advance(new Vector3(x, 500, 2), 0.01, 1);
		}
		Assert.Equal(0, sway.X);
		Assert.False(sway.Advance(new Vector3(x, 500, 2), 0.01, 1));
	}

	[Theory]
	[InlineData(0, 0)]
	[InlineData(0.5, 0.5)]
	public void The_player_says_how_much_of_it_is_felt(double let, double felt)
	{
		var sway = new CUiSway();
		float y = 0;
		for (int i = 0; i < 400; i++)
		{
			sway.Advance(new Vector3(0, y += 48, 1), 0.01, let);     // twice the full speed: held to it
		}
		Assert.Equal(felt, sway.Y, 2);
	}

	[Fact]
	public void With_no_map_nothing_is_felt() => Assert.False(new CUiSway().Advance(default, 0.02, 1));
}
