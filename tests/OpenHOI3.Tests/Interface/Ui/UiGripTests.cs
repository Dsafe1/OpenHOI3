using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>A button held on a <c>view</c> or a veil: a click or a drag (<c>docs/mechanics/uilanguage.md</c>, section 16).</summary>
public class UiGripTests
{
	private const int Left = 1, Right = 2;

	[Fact]
	public void Let_go_where_it_went_down_it_is_a_click_a_hand_that_shook_too()
	{
		var grip = new CUiGrip();
		grip.Press(Right, 100, 100);
		Assert.False(grip.Move(103, 104));                  // five pixels
		Assert.True(grip.Release(Right, 103, 104));
		Assert.False(grip.Held);
		Assert.False(grip.Release(Right, 103, 104));        // once
	}

	[Fact]
	public void Moved_six_pixels_it_is_a_drag_and_stays_one_though_it_comes_back()
	{
		var grip = new CUiGrip();
		grip.Press(Right, 100, 100);
		Assert.True(grip.Move(106, 100));
		Assert.False(grip.Move(120, 100));                  // told once
		grip.Move(100, 100);
		Assert.True(grip.Dragging);
		Assert.False(grip.Release(Right, 100, 100));
	}

	[Fact]
	public void One_that_only_drags_and_one_let_go_elsewhere_are_no_click()
	{
		var grip = new CUiGrip();
		grip.Press(Right, 100, 100, atOnce: true);
		Assert.True(grip.Dragging);
		Assert.False(grip.Release(Right, 100, 100));
		grip.Press(Right, 100, 100);
		Assert.False(grip.Release(Right, 300, 100));
	}

	[Fact]
	public void Another_button_let_go_is_no_click_and_nothing_held_before_is_either()
	{
		var grip = new CUiGrip();
		Assert.False(grip.Release(Right, 100, 100));
		grip.Press(Right, 100, 100);
		Assert.False(grip.Release(Left, 100, 100));
		Assert.False(grip.Release(Right, 100, 100));
	}
}
