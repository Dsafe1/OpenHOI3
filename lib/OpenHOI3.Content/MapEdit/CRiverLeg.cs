using System.Collections.Generic;

namespace OpenHOI3.Content.MapEdit;

/// <summary>A stretch from the last point of a river being drawn to the next (<c>docs/maprivers.md</c>, section 3).</summary>
/// <param name="Places">The pixels it adds, <c>y * width + x</c>, the one it starts from left out; the junction or the source it ends at is the last.</param>
/// <param name="Problem">Why it cannot be drawn, or null.</param>
public sealed record CRiverLeg(IReadOnlyList<int> Places, ERiverGoal Goal, string? Problem = null)
{
	public static CRiverLeg No(string problem) => new(System.Array.Empty<int>(), ERiverGoal.Land, problem);

	public bool Ends => Problem is null && Goal != ERiverGoal.Land;
}
