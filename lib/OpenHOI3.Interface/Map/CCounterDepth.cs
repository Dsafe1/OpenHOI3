using System;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, with the counters' motion (<c>docs/mechanics/mapunits.md</c>, section 15): how near the viewer a counter, or a
/// stack's counters together, stands - what is nearer is drawn over what is farther. By the row its foot is on, south
/// nearer; on one row by the province, then by the original's order of a province's stacks, then by the place in the
/// stack: so no two that are not the same are ever level, and nothing changes places without one passing the other.
/// </summary>
/// <param name="Foot">The row its lower edge is on, in map pixels counting down.</param>
/// <param name="Province">The province whose stacks it stands with.</param>
/// <param name="Stack">Which of them.</param>
/// <param name="Part">Its place in the stack from the bottom.</param>
public readonly record struct CCounterDepth(float Foot, int Province, EMapStack Stack, int Part = 0) : IComparable<CCounterDepth>
{
	/// <summary>Below nought where this one is farther than the other, and drawn before it.</summary>
	public int CompareTo(CCounterDepth other)
	{
		int by = Foot.CompareTo(other.Foot);
		if (by == 0)
		{
			by = Province.CompareTo(other.Province);
		}
		if (by == 0)
		{
			by = ((int)Stack).CompareTo((int)other.Stack);
		}
		return by == 0 ? Part.CompareTo(other.Part) : by;
	}
}
