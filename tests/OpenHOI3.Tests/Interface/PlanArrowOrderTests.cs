using System.Collections.Generic;
using OpenHOI3.Interface.BattlePlans;
using OpenHOI3.Sim.Plans;

namespace OpenHOI3.Tests.Interface;

/// <summary>The order a colour's battle plan arrows are drawn in, against <c>docs/mechanics/battleplans.md</c>, section 11.</summary>
public class PlanArrowOrderTests
{
	[Fact]
	public void A_colours_arrows_go_by_their_types_start_the_greater_first_equals_as_listed()
	{
		var starts = new Dictionary<string, float> { ["long"] = 2f, ["short"] = 0.5f };
		var first = new CPlanStroke { Type = "short", Colour = 0 };
		var second = new CPlanStroke { Type = "long", Colour = 0 };
		var third = new CPlanStroke { Type = "short", Colour = 0 };
		var other = new CPlanStroke { Type = "short", Colour = 1 };
		var unknown = new CPlanStroke { Type = "none", Colour = 0 };

		Dictionary<CPlanStroke, int> ranks = CPlanArrowOrder.Ranks(new[] { first, second, third, other, unknown },
			stroke => starts.TryGetValue(stroke.Type, out float start) ? start : null, stroke => stroke.Colour);

		// The long-starting arrow first; the two short ones as listed; another colour ranked on its own; no type, none.
		Assert.Equal((0, 1, 2), (ranks[second], ranks[first], ranks[third]));
		Assert.Equal(0, ranks[other]);
		Assert.False(ranks.ContainsKey(unknown));
	}
}
