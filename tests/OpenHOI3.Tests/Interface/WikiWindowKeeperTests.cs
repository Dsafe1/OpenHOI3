using System.Numerics;
using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Wiki;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// When the Wiki's window keeps the place the player left it at (<c>docs/mechanics/wiki.md</c>, section 5): a change of
/// what the drawing library gave, made with the button held, kept once at its release where it differs from the place
/// kept; nothing kept from the code's own placing, the library's holding to a least size, or a screen too small for the
/// least window - the game's window minimised.
/// </summary>
public class WikiWindowKeeperTests
{
	private static readonly Vector2 Screen = new(1920, 1080);

	[Fact]
	public void A_drag_is_kept_once_at_the_buttons_release()
	{
		var keeper = new CWikiWindowKeeper();
		keeper.Placed();
		Assert.Null(keeper.Drawn(new(320, 180), new(1280, 720), Screen, false, false).Keep);
		// Dragged over two frames, the button held: nothing kept yet.
		Assert.Null(keeper.Drawn(new(300, 170), new(1280, 720), Screen, false, true).Keep);
		Assert.Null(keeper.Drawn(new(250, 150), new(1280, 720), Screen, false, true).Keep);
		Assert.True(keeper.Owed);
		// Let go: kept, once.
		Assert.Equal(new CWindowPlace(250, 150, 1280, 720), keeper.Drawn(new(250, 150), new(1280, 720), Screen, false, false).Keep);
		Assert.False(keeper.Owed);
		Assert.Null(keeper.Drawn(new(250, 150), new(1280, 720), Screen, false, false).Keep);
	}

	[Fact]
	public void A_drag_back_to_the_place_kept_writes_nothing()
	{
		var keeper = new CWikiWindowKeeper { Kept = new CWindowPlace(250, 150, 1280, 720) };
		keeper.Placed();
		keeper.Drawn(new(250, 150), new(1280, 720), Screen, false, false);
		keeper.Drawn(new(260, 150), new(1280, 720), Screen, false, true);
		keeper.Drawn(new(250, 150), new(1280, 720), Screen, false, true);
		Assert.Null(keeper.Drawn(new(250, 150), new(1280, 720), Screen, false, false).Keep);
		Assert.False(keeper.Owed);
	}

	[Fact]
	public void What_the_library_does_with_no_button_held_is_not_the_players()
	{
		var keeper = new CWikiWindowKeeper();
		keeper.Placed();
		keeper.Drawn(new(320, 180), new(1280, 720), Screen, false, false);
		// The library held the window to the screen on its own, or to a least size: no button down, nothing owed.
		Assert.Null(keeper.Drawn(new(310, 180), new(1280, 700), Screen, false, false).Keep);
		Assert.False(keeper.Owed);
	}

	[Fact]
	public void A_place_off_the_screen_is_held_to_it_and_the_frame_after_is_not_the_players()
	{
		var keeper = new CWikiWindowKeeper();
		keeper.Placed();
		var small = new Vector2(1280, 720);
		(Vector2? at, Vector2? size, CWindowPlace? keep) = keeper.Drawn(new(320, 180), new(1600, 900), small, false, false);
		Assert.Equal(new Vector2(1280, 720), size);
		Assert.Equal(new Vector2(0, 0), at);
		Assert.Null(keep);
		// The library gave the window a little more than asked - its own least size - with the button held over the map.
		Assert.Null(keeper.Drawn(new(0, 0), new(1280, 720), small, false, true).Keep);
		Assert.False(keeper.Owed);
	}

	[Theory]
	[InlineData(0, 0, false)]
	[InlineData(150, 900, false)]
	[InlineData(1920, 100, false)]
	[InlineData(1920, 1080, true)]
	public void A_degenerate_screen_or_a_minimised_window_neither_holds_nor_keeps(float width, float height, bool minimised)
	{
		var keeper = new CWikiWindowKeeper { Kept = new CWindowPlace(250, 150, 1280, 720) };
		keeper.Placed();
		keeper.Drawn(new(250, 150), new(1280, 720), Screen, false, false);
		var screen = new Vector2(width, height);
		// Frame after frame the library gives the window something else on the degenerate screen, a button held or not.
		for (int frame = 0; frame < 10; frame++)
		{
			(Vector2? at, Vector2? size, CWindowPlace? keep) = keeper.Drawn(new(frame, frame), new(200 + frame, 120 + frame), screen, minimised, frame % 2 == 0);
			Assert.Null(at);
			Assert.Null(size);
			Assert.Null(keep);
		}
		Assert.False(keeper.Owed);
		// The screen back, the library's first frame on it is not the player's either: the place kept stands.
		Assert.Null(keeper.Drawn(new(250, 150), new(1280, 720), Screen, false, false).Keep);
		Assert.Null(keeper.Take());
		Assert.Equal(new CWindowPlace(250, 150, 1280, 720), keeper.Kept);
	}

	[Fact]
	public void A_window_back_from_the_whole_screen_keeps_nothing_though_the_button_is_held()
	{
		// Back by a double click on its bar: the button is down in the frame the code gives it its place.
		var keeper = new CWikiWindowKeeper();
		keeper.Placed();
		keeper.Drawn(new(320, 180), new(1280, 720), Screen, false, false);
		keeper.Placed();
		Assert.Null(keeper.Drawn(new(320, 180), new(1280, 720), Screen, false, true).Keep);
		Assert.Null(keeper.Drawn(new(320, 180), new(1280, 720), Screen, false, false).Keep);
		Assert.False(keeper.Owed);
	}

	[Fact]
	public void A_window_opened_where_its_bar_was_dragged_is_kept_once_the_button_is_up()
	{
		var keeper = new CWikiWindowKeeper { Kept = new CWindowPlace(320, 180, 1280, 720) };
		keeper.Placed();
		keeper.Drawn(new(320, 180), new(1280, 720), Screen, false, false);
		// Its bar stood alone and was dragged; opened by a double click there, the button still down.
		keeper.Placed();
		keeper.Moved();
		Assert.Null(keeper.Drawn(new(100, 300), new(1280, 720), Screen, false, true).Keep);
		Assert.Equal(new CWindowPlace(100, 300, 1280, 720), keeper.Drawn(new(100, 300), new(1280, 720), Screen, false, false).Keep);
		Assert.Null(keeper.Drawn(new(100, 300), new(1280, 720), Screen, false, false).Keep);
	}

	[Fact]
	public void A_change_not_let_go_of_is_taken_as_the_game_ends()
	{
		var keeper = new CWikiWindowKeeper();
		keeper.Placed();
		keeper.Drawn(new(320, 180), new(1280, 720), Screen, false, false);
		keeper.Drawn(new(320, 180), new(1000, 600), Screen, false, true);
		Assert.Equal(new CWindowPlace(320, 180, 1000, 600), keeper.Take());
		Assert.Null(keeper.Take());
	}
}
