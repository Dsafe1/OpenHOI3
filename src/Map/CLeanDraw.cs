using Godot;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, for a mod's map look that leans the camera (<c>docs/mechanics/mapdraw.md</c>, section 9): where a picture drawn
/// about a point of the map in the 2D view's space is to be drawn so that it stands where that point shows on the leant
/// ground, and how large - the point itself and 1 with no lean.
/// </summary>
public static class CLeanDraw
{
	/// <summary>The point to draw about and the scale; null where the point is behind the eye.</summary>
	public static (Vector2 At, float Scale)? Place(CLeanView? lean, Vector2 here)
	{
		if (lean is null)
		{
			return (here, 1f);
		}
		return lean.Place(new System.Numerics.Vector2(here.X, here.Y)) is ({ } at, float scale)
			? (new Vector2(at.X, at.Y), scale)
			: null;
	}
}
