using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>What the player's choice leaves of the camera's two sways (<c>docs/mechanics/mapdraw.md</c>, section 9).</summary>
public class CameraSwayTests
{
	/// <summary>A map look of BlackICE's figures: the turn grows with the slider, the lean's sway only goes out under a tenth.</summary>
	[Theory]
	[InlineData(0f, 0f, 0f)]
	[InlineData(0.05f, 0.01f, 0.06f)]
	[InlineData(0.1f, 0.02f, 0.12f)]
	[InlineData(0.5f, 0.1f, 0.12f)]
	[InlineData(1f, 0.2f, 0.12f)]
	[InlineData(3f, 0.2f, 0.12f)]
	public void The_turn_grows_with_the_choice_and_the_leans_sway_does_not(float chosen, float turn, float tilt)
	{
		Assert.Equal(turn, CCameraSway.Turn(0.2f, chosen), 5);
		Assert.Equal(tilt, CCameraSway.Tilt(0.12f, chosen), 5);
	}

	[Fact]
	public void A_map_look_that_does_not_sway_stays_still_whatever_is_chosen() =>
		Assert.Equal((0f, 0f), (CCameraSway.Turn(0f, 1f), CCameraSway.Tilt(0f, 1f)));
}
