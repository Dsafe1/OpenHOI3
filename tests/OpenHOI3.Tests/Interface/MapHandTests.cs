using System.Numerics;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>The right button as a hand on the map (<c>docs/mechanics/map.md</c>, section 8).</summary>
public class MapHandTests
{
	private static CMapHand Down()
	{
		var hand = new CMapHand();
		hand.Press(new Vector2(100, 100));
		return hand;
	}

	[Fact]
	public void Let_go_where_it_went_down_it_is_a_click()
	{
		CMapHand hand = Down();
		Assert.Null(hand.Move(new Vector2(104, 103)));
		Assert.False(hand.Release());
		Assert.False(hand.Glides);
	}

	[Fact]
	public void Moved_further_it_drags_from_a_slacks_length_on_and_stays_a_drag_back_where_it_began()
	{
		CMapHand hand = Down();
		Assert.Equal(new Vector2(100 + CMapHand.Slack, 100), hand.Move(new Vector2(160, 100)));
		Assert.Null(hand.Move(new Vector2(100, 100)));      // held already
		Assert.True(hand.Drags);
		Assert.True(hand.Release());
	}

	[Fact]
	public void A_move_without_the_button_is_nothing()
	{
		var hand = new CMapHand();
		Assert.Null(hand.Move(new Vector2(500, 500)));
		Assert.False(hand.Release());
	}

	/// <summary>The same way at any rate of frames: its speed for the glide's time, and then it stands.</summary>
	[Theory]
	[InlineData(30)]
	[InlineData(60)]
	[InlineData(180)]
	public void Let_go_as_it_moves_the_map_glides_a_little_and_stops(int frames)
	{
		CMapHand hand = Dragged(1000f, frames);
		hand.Release();
		Vector2 way = Vector2.Zero;
		int steps = 0;
		while (hand.Glides)
		{
			way += hand.Glide(1f / frames);
			Assert.True(++steps < frames * 2, "still gliding after two seconds");
		}
		Assert.InRange(way.X, 1000f * CMapHand.GlideSeconds * 0.95f, 1000f * CMapHand.GlideSeconds);
		Assert.Equal(0f, way.Y);
	}

	[Fact]
	public void Let_go_after_a_rest_it_stands_still()
	{
		CMapHand hand = Dragged(1000f, 60);
		for (int i = 0; i < 18; i++)
		{
			hand.Moved(Vector2.Zero, 1f / 60);
		}
		hand.Release();
		Assert.Equal(Vector2.Zero, hand.Glide(1f / 60));
	}

	[Fact]
	public void However_fast_it_is_thrown_it_glides_no_faster_than_the_most()
	{
		CMapHand hand = Dragged(50000f, 60);
		hand.Release();
		Assert.InRange(hand.Glide(1f).X, 0f, CMapHand.Fastest * CMapHand.GlideSeconds);
	}

	[Fact]
	public void Pressed_again_the_gliding_map_is_caught()
	{
		CMapHand hand = Dragged(1000f, 60);
		hand.Release();
		hand.Press(new Vector2(300, 300));
		Assert.False(hand.Glides);
	}

	private static CMapHand Dragged(float speed, int frames)
	{
		CMapHand hand = Down();
		hand.Move(new Vector2(200, 100));
		for (int i = 0; i < frames; i++)
		{
			hand.Moved(new Vector2(speed / frames, 0), 1f / frames);
		}
		return hand;
	}
}
