using System;
using System.Numerics;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, with the counters' motion (<c>docs/mechanics/mapunits.md</c>, section 15): what a counter's
/// <see cref="CCounterDepth"/> is. Rows are the map's and never the screen's, so that a camera moved or leaning changes
/// nothing of who stands before whom.
/// </summary>
public static class CCounterOrder
{
	/// <summary>
	/// Whether a stack stands by its own place and not with the others of its province: a sea battle's two sides, on either
	/// side of the zone's point. The others stand on the province's point, the moving one a step beside it, and go together
	/// in the original's order - standing, moving, attacking, defending, air.
	/// </summary>
	public static bool StandsApart(EMapStack stack, bool sea) => sea && stack is EMapStack.Attacking or EMapStack.Defending;

	/// <summary>How many rows of the ground a counter standing up hides for each row of its own height, under a camera leaning so far.</summary>
	public static float Stretch(float tilt) => 1f / MathF.Cos(tilt);

	/// <summary>Whether a counter type's counters are of more than one size.</summary>
	public static bool Grows(CCounterType type, float counterScale) => type.LevelScale * counterScale != 0f;

	/// <summary>
	/// How far south of the stack's place the lowest edge of its drawn counters is: the bottom one's, or that of a larger
	/// one over it.
	/// </summary>
	/// <param name="cursor">The list place of the province's selected unit, or 0 (<see cref="CMapCounters.TopDown"/>).</param>
	public static float LowestEdge(CMapStack stack, int cursor, CCounterType type, float counterScale, float stretch = 1f)
	{
		if (!Grows(type, counterScale))
		{
			return CCounterLayout.HalfHeight(type, 1, counterScale) * stretch;
		}
		// The list runs from the province's last to its first; from the top down it begins at the cursor's and goes round.
		int count = stack.Counters.Count, start = 0;
		for (int index = 0; index < count; index++)
		{
			if (stack.Counters[count - 1 - index].ListIndex >= cursor)
			{
				start = index;
				break;
			}
		}
		int drawn = stack.Fanned ? CCounterLayout.Drawn(count) : 1;
		float lowest = float.MinValue;
		for (int down = 0; down < drawn; down++)
		{
			CMapCounter counter = stack.Counters[count - 1 - (start + down) % count];
			float edge = CCounterLayout.HalfHeight(type, counter.Size, counterScale) - CCounterLayout.FanStep * (drawn - 1 - down);
			lowest = MathF.Max(lowest, edge);
		}
		return lowest * stretch;
	}

	/// <summary>
	/// Whether a counter's pointer is drawn over every counter: the top one's of a stack, where it stands beside its own
	/// counter - it says where the unit is going, which a nearer stack on that side would hide. Another's stays with its own.
	/// </summary>
	/// <param name="offset">How far from its counter's middle it stands, and <paramref name="half"/> half that counter's height.</param>
	public static bool PointerOver(bool top, float offset, float half) => top && offset > half;

	/// <summary>
	/// The depth of a counter on its way: over the stack it goes to it is one of that stack's, over the one it left it is
	/// still one of those, and between the two it stands by its own foot - so it changes places with a stack of its own
	/// only where they no longer touch.
	/// </summary>
	/// <param name="stands">Its depth once it is there.</param>
	/// <param name="half">Half its height in rows, and <paramref name="reach"/> how far apart two counters no longer touch.</param>
	public static CCounterDepth OnTheWay(CCounterGlide glide, CCounterDepth stands, float half, float reach)
	{
		Vector2 at = glide.Goal + glide.Offset;
		if (!glide.Travels || (!glide.Going && Touches(glide.Offset, reach)))
		{
			return stands;
		}
		if (glide.Left is { } left && Touches(at - left.Place, reach))
		{
			return left.Depth;
		}
		return stands with { Foot = at.Y + half };
	}

	private static bool Touches(Vector2 apart, float reach) => MathF.Abs(apart.X) < reach && MathF.Abs(apart.Y) < reach;
}
