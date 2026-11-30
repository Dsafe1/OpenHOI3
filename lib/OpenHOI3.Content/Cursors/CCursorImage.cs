using System.Collections.Generic;

namespace OpenHOI3.Content.Cursors;

/// <summary>
/// A cursor as a <c>.cur</c> or an <c>.ani</c> file holds it: its pictures, and the steps it goes through - one step
/// that never ends for a still cursor. See <c>docs/mechanics/cursors.md</c>, section 1.
/// </summary>
public sealed record CCursorImage(IReadOnlyList<CCursorFrame> Frames, IReadOnlyList<CCursorStep> Steps)
{
	/// <summary>Whether it changes picture: more than one step.</summary>
	public bool IsAnimated => Steps.Count > 1;

	/// <summary>One step's length in seconds, a sixtieth for each jiffy - Windows' own measure for an animated cursor.</summary>
	public static double Seconds(CCursorStep step) => step.Jiffies / 60.0;
}
