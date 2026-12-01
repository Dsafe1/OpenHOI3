using OpenHOI3.Interface.Messages;

namespace OpenHOI3.Tests.Interface;

/// <summary>Where a message's popup stands and what one kept on the screen shows, against <c>docs/mechanics/messages.md</c>, section 4.</summary>
public class PopupPlacementTests
{
	[Fact]
	public void A_popup_stands_ten_right_and_down_for_each_before_it_and_forty_down()
	{
		Assert.Equal((710f, 300f), CPopupPlacement.Place(710, 260, 500, 280, 1920, 1080, count: 0));
		Assert.Equal((740f, 330f), CPopupPlacement.Place(710, 260, 500, 280, 1920, 1080, count: 3));
		Assert.Equal((810f, 400f), CPopupPlacement.Place(710, 260, 500, 280, 1920, 1080, count: 10));
	}

	[Fact]
	public void The_originals_popup_that_would_cross_an_edge_is_set_at_the_screens_size_less_ten()
	{
		// A popup of a technology that does hundreds of things is taller than the screen: its corner goes to ten above
		// the bottom, and the whole of it but that is off the screen.
		Assert.Equal((720f, 1070f), CPopupPlacement.Place(710, 260, 500, 3000, 1920, 1080, count: 1));
		// The same at the right, each coordinate by itself.
		Assert.Equal((1910f, 310f), CPopupPlacement.Place(1500, 260, 500, 280, 1920, 1080, count: 1));
		// One that ends on the edge has not crossed it.
		Assert.Equal((720f, 310f), CPopupPlacement.Place(710, 260, 500, 770, 1920, 1080, count: 1));
	}

	[Fact]
	public void The_fix_moves_such_a_popup_back_by_what_it_crosses_and_never_off_the_left_or_the_top()
	{
		Assert.Equal((720f, 20f), CPopupPlacement.Place(710, 260, 500, 1060, 1920, 1080, count: 1, onScreen: true));
		Assert.Equal((1420f, 310f), CPopupPlacement.Place(1500, 260, 500, 280, 1920, 1080, count: 1, onScreen: true));
		// One that crosses nothing stands where the original's does.
		Assert.Equal((720f, 310f), CPopupPlacement.Place(710, 260, 500, 280, 1920, 1080, count: 1, onScreen: true));
		// One taller than the screen all the same - a window nothing cut - starts at the top.
		Assert.Equal((720f, 0f), CPopupPlacement.Place(710, 260, 500, 3000, 1920, 1080, count: 1, onScreen: true));
		Assert.Equal((0f, 310f), CPopupPlacement.Place(-50, 260, 500, 280, 1920, 1080, count: 1, onScreen: true));
	}

	[Fact]
	public void A_popup_kept_on_the_screen_has_room_for_the_lines_between_its_text_and_its_buttons()
	{
		// A screen 1080 high lets a popup be 1060; 120 are the buttons', the text starts 100 down with a border of 4:
		// 832 for lines of 16, which is 52.
		Assert.Equal(1060f, CPopupPlacement.TallestOnScreen(1080));
		Assert.Equal(52, CPopupPlacement.LinesThatFit(top: 100, lineHeight: 16, border: 4, below: 120, tallest: 1060));
		Assert.Equal(0, CPopupPlacement.LinesThatFit(top: 1000, lineHeight: 16, border: 4, below: 120, tallest: 1060));
		// With no font there is nothing to measure, and nothing is cut.
		Assert.Equal(int.MaxValue, CPopupPlacement.LinesThatFit(100, 0, 4, 120, 1060));
	}

	[Fact]
	public void A_text_with_more_lines_than_there_is_room_for_ends_with_how_many_are_left_out()
	{
		string[] lines = { "one", "two", "three", "four", "five" };
		Assert.Equal("one\ntwo\nthree\nfour\nfive", CPopupPlacement.Cut(lines, 5, "... $COUNT$ more"));
		Assert.Equal("one\ntwo\nthree\nfour\nfive", CPopupPlacement.Cut(lines, 9, "... $COUNT$ more"));
		// Room for three: two of the text, and the line that stands for the other three.
		Assert.Equal("one\ntwo\n... 3 more", CPopupPlacement.Cut(lines, 3, "... $COUNT$ more"));
		Assert.Equal("... 5 more", CPopupPlacement.Cut(lines, 1, "... $COUNT$ more"));
		Assert.Equal("", CPopupPlacement.Cut(lines, 0, "... $COUNT$ more"));
		// A text box keeps 56 lines of a text and drops the rest: the count is of what the text had.
		Assert.Equal("one\ntwo\n... 866 more", CPopupPlacement.Cut(lines, 3, "... $COUNT$ more", linesInAll: 868));
		// The words where the mod has none.
		Assert.Equal("one\n...", CPopupPlacement.Cut(lines, 2, CPopupPlacement.NoWords));
	}
}
