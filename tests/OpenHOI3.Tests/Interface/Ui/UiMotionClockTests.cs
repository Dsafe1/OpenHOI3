using OpenHOI3.Interface.Ui.Motion;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>The clock a mod's interface moves by, at the player's speed (<c>docs/mechanics/uilanguage.md</c>, section 14.3).</summary>
public class UiMotionClockTests
{
	[Fact]
	public void It_goes_on_from_where_it_is_at_another_speed()
	{
		var clock = new CUiMotionClock();
		Assert.Equal(10, clock.At(10), 9);
		clock.Take(2, 10);
		Assert.Equal(10, clock.At(10), 9);                  // no jump
		Assert.Equal(12, clock.At(11), 9);
		clock.Take(0.25, 11);
		Assert.Equal(12, clock.At(11), 9);
		Assert.Equal(13, clock.At(15), 9);
	}
}
