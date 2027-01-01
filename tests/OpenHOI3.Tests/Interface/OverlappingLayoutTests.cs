using OpenHOI3.Content.Gui;
using OpenHOI3.Interface;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// An overlapping-elements box's row, against <c>reversing/findings/FINDINGS-guicontainers.md</c>, section 5: the step
/// shared by the count, the centre's start, and the right's walk back from the last.
/// </summary>
public class OverlappingLayoutTests
{
	[Fact]
	public void BlackIcesSevenPracticalsCloseUpToFitTheirFrame()
	{
		// on_complete_box: 255 wide, centre, spacing 3, entries 32 wide. The original's screenshot steps 31.86 at full size.
		Assert.Equal(31.857143f, COverlappingLayout.Step(255, 32, 3, 7), 5);
		Assert.Equal(new[] { 15, 47, 79, 111, 142, 174, 206 }, COverlappingLayout.Places(255, 32, 3, 7, EGuiTextFormat.Centre));
	}

	[Fact]
	public void AFewTakeTheirWidthAndTheSpacing()
	{
		Assert.Equal(35f, COverlappingLayout.Step(255, 32, 3, 3));
		Assert.Equal(new[] { 74, 109, 144 }, COverlappingLayout.Places(255, 32, 3, 3, EGuiTextFormat.Centre));
		Assert.Equal(new[] { 0, 35, 70 }, COverlappingLayout.Places(255, 32, 3, 3, EGuiTextFormat.Left));
	}

	[Fact]
	public void TheStepIsSharedByTheCountNotOneFewer()
	{
		// Six of 32 with 3 between would fit 255 as 207, but (255 - 32) / 6 is 37.2 and 7 of them 31.9: seven close up.
		Assert.Equal(35f, COverlappingLayout.Step(255, 32, 3, 6));
		Assert.True(COverlappingLayout.Step(255, 32, 3, 7) < 35f);
	}

	[Fact]
	public void RightRunsBackFromTheLast()
	{
		// From the box's width less an element's and plus the spacing, the last first.
		Assert.Equal(new[] { 156, 191, 226 }, COverlappingLayout.Places(255, 32, 3, 3, EGuiTextFormat.Right));
	}

	[Fact]
	public void NoneHaveNoPlaces()
	{
		Assert.Empty(COverlappingLayout.Places(255, 32, 3, 0, EGuiTextFormat.Centre));
	}

	/// <summary>Ours: a box as wide as what it holds has each whole, and given less closes them up evenly, the last ending at its edge.</summary>
	[Fact]
	public void AFittedBoxHasThemWholeAndClosesUpToItsEnd()
	{
		Assert.Equal(56f, COverlappingLayout.Whole(18, 1, 3));
		Assert.Equal(new[] { 0, 19, 38 }, COverlappingLayout.ClosedUp(56, 18, 1, 3));
		Assert.Equal(new[] { 0, 10, 20 }, COverlappingLayout.ClosedUp(38, 18, 1, 3));
		Assert.Equal(new[] { 0, 0 }, COverlappingLayout.ClosedUp(10, 18, 1, 2));
		Assert.Equal(new[] { 0 }, COverlappingLayout.ClosedUp(18, 18, 1, 1));
		Assert.Equal(0f, COverlappingLayout.Whole(18, 1, 0));
	}
}
