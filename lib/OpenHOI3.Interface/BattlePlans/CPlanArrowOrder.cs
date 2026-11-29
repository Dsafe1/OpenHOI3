using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Plans;

namespace OpenHOI3.Interface.BattlePlans;

/// <summary>
/// The order a colour's arrows are drawn in within each of the effect's two passes, as the original sorts each colour's
/// list before drawing it: by the arrow type's <c>start</c>, the greater first, a stable sort keeping the list's order
/// among equals. With the stencil letting a pixel be painted once in a colour, the first drawn takes a crossing. See
/// <c>docs/mechanics/battleplans.md</c>, section 11.
/// </summary>
public static class CPlanArrowOrder
{
	/// <summary>Each stroke's place in its colour's order, nought first, the strokes taken in the order given.</summary>
	public static Dictionary<CPlanStroke, int> Ranks(IEnumerable<CPlanStroke> strokes, Func<CPlanStroke, float?> start,
		Func<CPlanStroke, int> colour)
	{
		var ranks = new Dictionary<CPlanStroke, int>();
		var listed = strokes.Select(stroke => (Stroke: stroke, Start: start(stroke))).Where(entry => entry.Start is not null);
		foreach (var group in listed.GroupBy(entry => colour(entry.Stroke)))
		{
			// OrderByDescending is stable: equals keep the order they came in.
			int rank = 0;
			foreach (var entry in group.OrderByDescending(entry => entry.Start!.Value))
			{
				ranks[entry.Stroke] = rank++;
			}
		}
		return ranks;
	}
}
