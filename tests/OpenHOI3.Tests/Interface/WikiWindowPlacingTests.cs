using System.Numerics;
using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Wiki;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Where the Wiki's window first stands (<c>docs/mechanics/wiki.md</c>, section 5): with no place kept, 16:9 and wide
/// enough for the main page's two columns at every text size, centred, smaller on a small screen; a place kept, held to
/// the screen where it no longer fits.
/// </summary>
public class WikiWindowPlacingTests
{
	[Fact]
	public void With_no_place_kept_the_window_is_1280_by_720_centred_on_a_1080p_screen()
	{
		(Vector2 at, Vector2 size) = CWikiWindowPlacing.First(null, new Vector2(1920, 1080));
		Assert.Equal(new Vector2(1280, 720), size);
		Assert.Equal(new Vector2(320, 180), at);
	}

	[Fact]
	public void The_default_is_wide_enough_for_the_main_pages_two_columns_at_every_text_size()
	{
		Assert.Equal(862, CWikiWindowPlacing.TwoColumnsFrom(1f));
		// The large text, 19 against the normal 16.
		Assert.True(CWikiWindowPlacing.DefaultWidth >= CWikiWindowPlacing.TwoColumnsFrom(19f / 16f));
	}

	[Theory]
	[InlineData(1366, 768, 1223, 687)]
	[InlineData(1280, 720, 1137, 639)]
	[InlineData(1024, 768, 944, 531)]
	public void On_a_small_screen_it_keeps_16_9_and_a_margin(int screenWidth, int screenHeight, int width, int height)
	{
		var screen = new Vector2(screenWidth, screenHeight);
		(Vector2 at, Vector2 size) = CWikiWindowPlacing.First(null, screen);
		Assert.Equal(new Vector2(width, height), size);
		Assert.True(at.X >= CWikiWindowPlacing.ScreenMargin - 1 && at.Y >= CWikiWindowPlacing.ScreenMargin - 1);
		Assert.True(at.X + size.X <= screen.X && at.Y + size.Y <= screen.Y);
	}

	[Fact]
	public void A_place_kept_is_used_and_held_to_a_screen_it_no_longer_fits()
	{
		var kept = new CWindowPlace(1600, -20, 900, 600);
		(Vector2 at, Vector2 size) = CWikiWindowPlacing.First(kept, new Vector2(2560, 1440));
		Assert.Equal(new Vector2(1600, 0), at);
		Assert.Equal(new Vector2(900, 600), size);
		// On a smaller screen: no larger than it, and wholly on it.
		(at, size) = CWikiWindowPlacing.First(new CWindowPlace(1700, 900, 2000, 1200), new Vector2(1920, 1080));
		Assert.Equal(new Vector2(1920, 1080), size);
		Assert.Equal(Vector2.Zero, at);
	}
}
