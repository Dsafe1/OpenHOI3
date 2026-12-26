namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// A way of moving (<c>docs/mechanics/uilanguage.md</c>, sections 8.1, 9.3 and 14): a time run through an ease after a
/// delay, or - outside time - an <see cref="Approach"/> rate, each frame <c>1 - exp(-rate x dt)</c> of the distance still
/// to go. <see cref="Spring"/> marks a real spring, which is specified and not built: it moves as an approach of rate 12
/// until it is.
/// </summary>
public sealed record CUiMotionSpec(double Time, CUiEaseSpec Ease)
{
	/// <summary>No motion: the value is where it is going at once.</summary>
	public static readonly CUiMotionSpec Instant = new(0, CUiEaseSpec.Linear);

	public double Delay { get; init; }

	/// <summary>The approach's rate, where the motion is one; null for a timed one.</summary>
	public double? Approach { get; init; }

	public bool Spring { get; init; }

	/// <summary>Whether it moves at all.</summary>
	public bool Moves => Approach is > 0 || Time > 0;
}
