using System.Numerics;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>The spot under the pointer held through a zoom, and let go of as the player moves the map (mapdraw.md, section 9).</summary>
public class SpotHoldTests
{
	private const float Frame = 1 / 60f;

	[Fact]
	public void It_makes_the_whole_move_while_nobody_moves_the_map()
	{
		var hold = new CSpotHold();
		hold.Take(zooming: false);
		for (int frame = 0; frame < 30; frame++)
		{
			hold.Step(Frame);
			Assert.Equal(new Vector2(-7.3f, 2.1f), hold.Move(new Vector2(-7.3f, 2.1f)));
		}
		Assert.False(hold.Gone);
	}

	[Fact]
	public void Nothing_of_it_goes_against_the_players_way_from_the_first_frame()
	{
		var hold = new CSpotHold();
		hold.Take(zooming: false);
		hold.Release(new Vector2(0.001f, 0));                   // a pan's first frame: the direction counts, not how far
		hold.Step(Frame);
		Vector2 made = hold.Move(new Vector2(-10f, 4f));
		Assert.Equal(0f, made.X, 5);
		Assert.InRange(made.Y, 0.1f, 4f);
	}

	[Fact]
	public void What_goes_with_him_or_across_is_let_go_of_within_a_tenth_of_a_second()
	{
		var hold = new CSpotHold();
		hold.Take(zooming: false);
		float last = 10f;
		for (int frame = 0; frame < 6; frame++)
		{
			hold.Release(new Vector2(1f, 0));
			hold.Step(Frame);
			float made = hold.Move(new Vector2(10f, 0)).X;
			Assert.True(made < last, "less each frame");
			last = made;
		}
		Assert.InRange(last, 0f, 0.3f);
		hold.Step(0.1f);
		Assert.True(hold.Gone);
		Assert.Equal(Vector2.Zero, hold.Move(new Vector2(10f, 10f)));
	}

	[Fact]
	public void The_wheel_after_a_pan_takes_hold_gently_while_the_zoom_goes_and_at_once_from_rest()
	{
		var hold = new CSpotHold();
		hold.Release(new Vector2(1f, 0));
		hold.Step(1f);
		hold.Take(zooming: true);
		Assert.False(hold.LetGo);
		hold.Step(1 / 180f);
		Assert.InRange(hold.Share, 0.01f, 0.1f);
		for (int frame = 0; frame < 90; frame++)
		{
			hold.Step(1 / 180f);
		}
		Assert.Equal(1f, hold.Share);

		hold.Release(new Vector2(1f, 0));
		hold.Step(1f);
		hold.Take(zooming: false);
		Assert.Equal(1f, hold.Share);
	}
}
