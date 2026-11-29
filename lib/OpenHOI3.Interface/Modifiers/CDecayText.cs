using System;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Modifiers;

/// <summary>
/// A line saying what something adds to a technology category's decay, as the original writes it after a technology's
/// effects and after a minister personality's values (<c>reversing/findings/FINDINGS-topbartooltip.md</c>, section 10):
/// the category's name, a space, <c>DECAY</c>, <c>": "</c>, green for less and red with a plus for more, the figure as a
/// percentage to one place, <c>%§W</c> and a line break [exe].
/// </summary>
public static class CDecayText
{
	/// <summary>The line for a category's decay changed by <paramref name="raw"/> thousandths.</summary>
	public static string Line(Func<string, string> localise, string category, long raw)
	{
		return localise(category) + " " + localise("DECAY") + ": " + (raw < 0 ? "§G" : "§R+")
			+ CNumberText.Format(new CFixedPoint(raw * 100), 1) + "%§W\n";
	}
}
