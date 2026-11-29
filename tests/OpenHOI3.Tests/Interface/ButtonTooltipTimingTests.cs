using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.Tests.Interface;

/// <summary>A button's own tooltip box, against <c>docs/mechanics/tooltips.md</c>, section 9.</summary>
public class ButtonTooltipTimingTests
{
	[Theory]
	[InlineData(0.0, EButtonTooltipStep.Nothing)]
	[InlineData(0.5, EButtonTooltipStep.Nothing)]
	[InlineData(0.51, EButtonTooltipStep.ShowText)]
	[InlineData(1.99, EButtonTooltipStep.ShowText)]
	[InlineData(2.0, EButtonTooltipStep.Nothing)]
	[InlineData(2.01, EButtonTooltipStep.DelayedText)]
	[InlineData(30.0, EButtonTooltipStep.DelayedText)]
	public void TheBoxShowsItsTextPastHalfASecondAndItsDelayedTextPastTwo(double seconds, EButtonTooltipStep step)
	{
		Assert.Equal(step, CButtonTooltipTiming.StepAt(seconds));
	}
}
