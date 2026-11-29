namespace OpenHOI3.Interface.Tooltips;

/// <summary>What a button's own tooltip box does on a frame the button is over (<see cref="CButtonTooltipTiming"/>).</summary>
public enum EButtonTooltipStep
{
	/// <summary>Leave it as it is.</summary>
	Nothing,

	/// <summary>Show it, with the button's <c>tooltipText</c>.</summary>
	ShowText,

	/// <summary>Give it the button's <c>delayedTooltipText</c>, without showing it afresh.</summary>
	DelayedText,
}
