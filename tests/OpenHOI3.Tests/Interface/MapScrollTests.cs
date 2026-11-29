using System.Numerics;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The original's scrolling, against <c>reversing/findings/FINDINGS-camerazoom.md</c>, section 7.1: the step that
/// <c>scroll_speed</c> sizes, the arrows' six steps and their shared flag, and the edges' twelve.
/// </summary>
public class MapScrollTests
{
	[Fact]
	public void TheStepIsAShareOfTheHeightSizedByTheSpeedAndTheFrame()
	{
		// At the default speed 0.15 of the height a second: a frame of a tenth of a second at 400, six map units.
		Assert.Equal(6f, CMapScroll.Step(0.1, 50f, 400f), 4);
		// Twice the speed is twice the step, and the step follows the height.
		Assert.Equal(12f, CMapScroll.Step(0.1, 100f, 400f), 4);
		Assert.Equal(3f, CMapScroll.Step(0.1, 50f, 200f), 4);
		Assert.Equal(0f, CMapScroll.Step(0.1, 0f, 400f));
	}

	[Fact]
	public void AFrameLongerThanAFifthOfASecondScrollsAsOneOfAFifth()
	{
		Assert.Equal(CMapScroll.Step(0.2, 50f, 330f), CMapScroll.Step(1.5, 50f, 330f));
		Assert.True(CMapScroll.Step(0.19, 50f, 330f) < CMapScroll.Step(0.2, 50f, 330f));
	}

	[Fact]
	public void AnArrowMovesSixStepsAndAnEdgeTwelve()
	{
		Assert.Equal(new Vector2(0, -6), CMapScroll.Keys(up: true, down: false, left: false, right: false));
		Assert.Equal(new Vector2(6, 6), CMapScroll.Keys(up: false, down: true, left: false, right: true));
		Assert.Equal(new Vector2(-12, 0), CMapScroll.Edges(new Vector2(-1, 0)));
		// At a corner both ways their whole step: no diagonal is shortened.
		Assert.Equal(new Vector2(12, 12), CMapScroll.Edges(new Vector2(1, 1)));
	}

	[Fact]
	public void LeftAndRightShareAFlagSoLeftWinsAndUpAndDownCancel()
	{
		Assert.Equal(new Vector2(-6, 0), CMapScroll.Keys(up: false, down: false, left: true, right: true));
		Assert.Equal(Vector2.Zero, CMapScroll.Keys(up: true, down: true, left: false, right: false));
	}

	[Fact]
	public void TheMoveIsTheStepsTimesTheStep()
	{
		float step = CMapScroll.Step(0.05, 50f, 330f);
		Assert.Equal(new Vector2(-12 * step, 6 * step), CMapScroll.Move(new Vector2(-12, 6), step));
	}
}
