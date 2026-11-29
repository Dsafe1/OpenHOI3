namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// When a button's own tooltip box - the text box its <c>tooltip</c> key names - shows what: counted from the moment
/// the button went over, as the original's does it each time it draws the button over. See
/// <c>docs/mechanics/tooltips.md</c>, section 9.
/// </summary>
public static class CButtonTooltipTiming
{
	/// <summary>Seconds over the button before the box shows its <c>tooltipText</c>.</summary>
	public const double Shown = 0.5;

	/// <summary>Seconds over the button after which it shows its <c>delayedTooltipText</c> instead.</summary>
	public const double Delayed = 2.0;

	/// <summary>
	/// What the box is to show after so long over the button. Past half a second and short of two, the tooltip text,
	/// the box shown; past two, the delayed text, the box left as it was - shown, once the first half has been drawn; at
	/// half a second or less, and at two exactly, nothing is changed.
	/// </summary>
	public static EButtonTooltipStep StepAt(double seconds)
	{
		if (seconds > Shown && seconds < Delayed)
		{
			return EButtonTooltipStep.ShowText;
		}
		return seconds > Delayed ? EButtonTooltipStep.DelayedText : EButtonTooltipStep.Nothing;
	}
}
