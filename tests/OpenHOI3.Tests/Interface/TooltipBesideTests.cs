using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.Tests.Interface;

/// <summary>The tooltip of a window's choice beside the window (<c>docs/mechanics/tooltips.md</c>, section 8).</summary>
public class TooltipBesideTests
{
	private static readonly CTooltipRect Window = new(660, 120, 600, 700);
	private static readonly CTooltipRect Choices = new(680, 660, 560, 140);
	private static readonly CTooltipRect Pointed = new(680, 710, 560, 40);

	[Fact]
	public void It_stands_on_the_side_with_more_room_level_with_the_choice()
	{
		CTooltipRoom even = CTooltipBeside.Of(Window, Choices, Pointed, 1920, 1080);
		Assert.Equal(new CTooltipRoom(ETooltipSide.Right, 1272, 710, 640, 1064), even);
		Assert.Equal((1272, 710), CTooltipBeside.Place(even, 500, 200, 1920, 1080));

		CTooltipRoom dragged = CTooltipBeside.Of(Window with { X = 900 }, Choices with { X = 920 }, Pointed with { X = 920 }, 1920, 1080);
		Assert.Equal(ETooltipSide.Left, dragged.Side);
		// Its right edge at the window's left, however narrow it is.
		Assert.Equal((388, 710), CTooltipBeside.Place(dragged, 500, 200, 1920, 1080));
	}

	[Fact]
	public void A_long_one_is_moved_up_and_stays_whole_on_the_screen()
	{
		CTooltipRoom room = CTooltipBeside.Of(Window, Choices, Pointed, 1920, 1080);
		Assert.Equal((1272, 172), CTooltipBeside.Place(room, 640, 900, 1920, 1080));
		Assert.Equal((1272, 8), CTooltipBeside.Place(room, 640, 1064, 1920, 1080));
	}

	[Fact]
	public void A_narrow_screen_breaks_it_to_the_room_there_is()
	{
		// 1024 x 768 is a canvas of 1440 x 1080.
		CTooltipRoom room = CTooltipBeside.Of(Window with { X = 430, Width = 580 }, Choices with { X = 450 }, Pointed with { X = 450 }, 1440, 1080);
		Assert.Equal((ETooltipSide.Right, 410), (room.Side, room.Width));
	}

	[Fact]
	public void With_no_room_at_either_side_it_stands_over_the_text_and_off_the_choices()
	{
		var window = new CTooltipRect(190, 20, 580, 680);
		var choices = new CTooltipRect(210, 540, 540, 140);
		CTooltipRoom room = CTooltipBeside.Of(window, choices, new CTooltipRect(210, 590, 540, 40), 960, 720);
		Assert.Equal(ETooltipSide.Above, room.Side);
		Assert.Equal(528, room.LineY);
		Assert.Equal((190, 328), CTooltipBeside.Place(room, 500, 200, 960, 720));
	}

	[Fact]
	public void Where_choices_fill_the_window_the_one_pointed_at_stays_free()
	{
		var window = new CTooltipRect(190, 20, 580, 680);
		var choices = new CTooltipRect(210, 100, 540, 580);
		CTooltipRoom high = CTooltipBeside.Of(window, choices, new CTooltipRect(210, 100, 540, 40), 960, 720);
		Assert.Equal((ETooltipSide.Below, 152), (high.Side, high.LineY));
		CTooltipRoom low = CTooltipBeside.Of(window, choices, new CTooltipRect(210, 640, 540, 40), 960, 720);
		Assert.Equal((ETooltipSide.Above, 628), (low.Side, low.LineY));
	}
}
