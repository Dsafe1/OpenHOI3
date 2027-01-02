using System.Numerics;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A row of segments under a slideshow's loading line that light one for each step of the load shown so far, the last
/// of them the step now under way, <c>segments</c> of a loading line (<c>docs/mechanics/frontendlook.md</c>, section 2):
/// so many, each so wide and tall and so far apart, the row so far in from the line's side and its top so far above the
/// screen's foot; lit in the line's rule colour, the rest in <see cref="Off"/>. A load says nothing of how many steps it
/// will take, so the row counts the steps and is no share of the whole: past the last segment it stays full.
/// </summary>
public sealed record CLoadingSegmentsLook(int Count, float Width, float Height, float Gap, float Left, float Bottom, Vector3 Off)
{
	public static readonly Vector3 DefaultOff = new(0.18f, 0.19f, 0.21f);
}
