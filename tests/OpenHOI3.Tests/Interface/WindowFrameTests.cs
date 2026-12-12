using System.Numerics;
using OpenHOI3.Interface.Windows;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The three ways a window of the drawing library's stands by its title bar's buttons
/// (<c>docs/mechanics/modwindows.md</c>, section 7, <i>The title bar</i>): what each frame gives the window, and the
/// place it goes back to.
/// </summary>
public class WindowFrameTests
{
	private static readonly Vector2 Screen = new(1920, 1080);
	private const float Bar = 22;

	/// <summary>A frame of the window's: what it is given, and the library putting it there - or leaving it where it stood.</summary>
	private static (EWindowFrameState State, Vector2? At, Vector2? Size) Frame(CWindowFrame frame, ref Vector2 at, ref Vector2 size, Vector2? screen = null)
	{
		(EWindowFrameState state, Vector2? setAt, Vector2? setSize) = frame.Before(screen ?? Screen, Bar);
		at = setAt ?? at;
		size = setSize ?? size;
		frame.Drawn(at, size);
		return (state, setAt, setSize);
	}

	[Fact]
	public void A_window_as_the_player_left_it_is_given_nothing()
	{
		var frame = new CWindowFrame();
		Vector2 at = new(940, 120), size = new(620, 720);
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)null, (Vector2?)null), Frame(frame, ref at, ref size));
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)null, (Vector2?)null), Frame(frame, ref at, ref size));
	}

	[Fact]
	public void Full_is_the_screen_every_frame_and_goes_back_to_the_place_before()
	{
		var frame = new CWindowFrame();
		Vector2 at = new(940, 120), size = new(620, 720);
		Frame(frame, ref at, ref size);
		frame.ToggleFull();
		Assert.Equal((EWindowFrameState.Full, (Vector2?)Vector2.Zero, (Vector2?)Screen), Frame(frame, ref at, ref size));
		// The screen made smaller under it: followed.
		var smaller = new Vector2(1280, 720);
		Assert.Equal((EWindowFrameState.Full, (Vector2?)Vector2.Zero, (Vector2?)smaller), Frame(frame, ref at, ref size, smaller));
		frame.ToggleFull();
		// Back, placed once; then the library's again.
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)new Vector2(940, 120), (Vector2?)new Vector2(620, 720)), Frame(frame, ref at, ref size));
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)null, (Vector2?)null), Frame(frame, ref at, ref size));
	}

	[Fact]
	public void Minimised_is_the_bar_where_the_window_stood_as_wide_as_it_was()
	{
		var frame = new CWindowFrame();
		Vector2 at = new(940, 120), size = new(620, 720);
		Frame(frame, ref at, ref size);
		frame.Minimise();
		Assert.Equal((EWindowFrameState.Minimised, (Vector2?)new Vector2(940, 120), (Vector2?)new Vector2(620, Bar)), Frame(frame, ref at, ref size));
		// Placed once: afterwards its place is the library's, its size still given.
		Assert.Equal((EWindowFrameState.Minimised, (Vector2?)null, (Vector2?)new Vector2(620, Bar)), Frame(frame, ref at, ref size));
		frame.Minimise();
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)new Vector2(940, 120), (Vector2?)new Vector2(620, 720)), Frame(frame, ref at, ref size));
	}

	[Fact]
	public void A_bar_dragged_opens_the_window_where_the_bar_stands()
	{
		var frame = new CWindowFrame();
		Vector2 at = new(940, 120), size = new(620, 720);
		Frame(frame, ref at, ref size);
		frame.Minimise();
		Frame(frame, ref at, ref size);
		at = new Vector2(100, 900);
		Frame(frame, ref at, ref size);
		frame.BarDoubleClicked();
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)new Vector2(100, 900), (Vector2?)new Vector2(620, 720)), Frame(frame, ref at, ref size));
	}

	[Fact]
	public void A_full_window_minimised_goes_back_to_full_and_then_to_its_place()
	{
		var frame = new CWindowFrame();
		Vector2 at = new(940, 120), size = new(620, 720);
		Frame(frame, ref at, ref size);
		frame.ToggleFull();
		Frame(frame, ref at, ref size);
		frame.Minimise();
		// The bar where the window stood before it filled the screen, not at the screen's corner.
		Assert.Equal((EWindowFrameState.Minimised, (Vector2?)new Vector2(940, 120), (Vector2?)new Vector2(620, Bar)), Frame(frame, ref at, ref size));
		frame.Minimise();
		Assert.Equal(EWindowFrameState.Full, Frame(frame, ref at, ref size).State);
		frame.BarDoubleClicked();
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)new Vector2(940, 120), (Vector2?)new Vector2(620, 720)), Frame(frame, ref at, ref size));
	}

	[Fact]
	public void The_button_beside_it_puts_a_minimised_window_over_the_screen()
	{
		var frame = new CWindowFrame();
		Vector2 at = new(940, 120), size = new(620, 720);
		Frame(frame, ref at, ref size);
		frame.Minimise();
		Frame(frame, ref at, ref size);
		frame.ToggleFull();
		Assert.Equal((EWindowFrameState.Full, (Vector2?)Vector2.Zero, (Vector2?)Screen), Frame(frame, ref at, ref size));
	}

	[Fact]
	public void A_double_click_on_the_bar_fills_the_screen_and_gives_it_back()
	{
		var frame = new CWindowFrame();
		Vector2 at = new(940, 120), size = new(620, 720);
		Frame(frame, ref at, ref size);
		frame.BarDoubleClicked();
		Assert.Equal(EWindowFrameState.Full, frame.State);
		frame.BarDoubleClicked();
		Assert.Equal(EWindowFrameState.Normal, frame.State);
	}

	[Fact]
	public void A_bar_dragged_is_told_once_as_a_move_and_one_left_where_it_stood_is_not()
	{
		var frame = new CWindowFrame();
		Vector2 at = new(940, 120), size = new(620, 720);
		Frame(frame, ref at, ref size);
		frame.Minimise();
		Frame(frame, ref at, ref size);
		frame.Minimise();
		Frame(frame, ref at, ref size);
		Assert.False(frame.TakeMoved());
		frame.Minimise();
		Frame(frame, ref at, ref size);
		at = new Vector2(100, 900);
		Frame(frame, ref at, ref size);
		// Over the whole screen from its bar, and only then back: still told, once.
		frame.ToggleFull();
		Frame(frame, ref at, ref size);
		frame.ToggleFull();
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)new Vector2(100, 900), (Vector2?)new Vector2(620, 720)), Frame(frame, ref at, ref size));
		Assert.True(frame.TakeMoved());
		Assert.False(frame.TakeMoved());
	}

	[Fact]
	public void A_layout_put_back_leaves_the_place_to_the_caller()
	{
		var frame = new CWindowFrame();
		Vector2 at = new(940, 120), size = new(620, 720);
		Frame(frame, ref at, ref size);
		frame.ToggleFull();
		Frame(frame, ref at, ref size);
		frame.Reset();
		// Nothing given: the caller places the window, and that is then the place it goes back to.
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)null, (Vector2?)null), frame.Before(Screen, Bar));
		frame.Drawn(new(60, 140), new(860, 620));
		at = new Vector2(60, 140);
		size = new Vector2(860, 620);
		frame.ToggleFull();
		Frame(frame, ref at, ref size);
		frame.ToggleFull();
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)new Vector2(60, 140), (Vector2?)new Vector2(860, 620)), Frame(frame, ref at, ref size));
	}

	[Fact]
	public void A_place_given_while_the_window_is_full_is_the_one_it_goes_back_to()
	{
		var frame = new CWindowFrame();
		Vector2 at = new(940, 120), size = new(620, 720);
		Frame(frame, ref at, ref size);
		frame.ToggleFull();
		Frame(frame, ref at, ref size);
		frame.Remember(new(320, 180), new(1280, 720));
		Assert.Equal(EWindowFrameState.Full, Frame(frame, ref at, ref size).State);
		frame.ToggleFull();
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)new Vector2(320, 180), (Vector2?)new Vector2(1280, 720)), Frame(frame, ref at, ref size));
		Assert.False(frame.TakeMoved());
	}

	[Fact]
	public void A_place_given_before_the_first_frame_lets_a_state_asked_stand_at_once()
	{
		var frame = new CWindowFrame();
		frame.Set(EWindowFrameState.Full);
		frame.Remember(new(320, 180), new(1280, 720));
		Vector2 at = new(320, 180), size = new(1280, 720);
		Assert.Equal((EWindowFrameState.Full, (Vector2?)Vector2.Zero, (Vector2?)Screen), Frame(frame, ref at, ref size));
	}

	[Fact]
	public void A_state_asked_before_the_window_was_ever_drawn_waits_a_frame_for_its_place()
	{
		var frame = new CWindowFrame();
		frame.Set(EWindowFrameState.Minimised);
		Vector2 at = new(940, 120), size = new(620, 720);
		// Drawn once as the library has it: there is no place to go back to before.
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)null, (Vector2?)null), Frame(frame, ref at, ref size));
		Assert.Equal((EWindowFrameState.Minimised, (Vector2?)new Vector2(940, 120), (Vector2?)new Vector2(620, Bar)), Frame(frame, ref at, ref size));
		frame.Set(EWindowFrameState.Minimised);
		Assert.Equal(EWindowFrameState.Minimised, frame.State);
		frame.Set(EWindowFrameState.Normal);
		Assert.Equal((EWindowFrameState.Normal, (Vector2?)new Vector2(940, 120), (Vector2?)new Vector2(620, 720)), Frame(frame, ref at, ref size));
	}
}
