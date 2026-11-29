using System;
using System.Collections.Generic;
using System.Text;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Interface.Modifiers;

/// <summary>
/// What a minister personality does, as the original writes it in the politics screen's <c>ability</c> and the
/// intelligence screen's minister tooltip (<c>reversing/findings/FINDINGS-topbartooltip.md</c>, section 10;
/// <c>docs/mechanics/politics.md</c>, section 11): its modifier's values, then a line for each technology category whose
/// decay it changes, in the categories' order, with a line break between the two where there are values [exe].
/// </summary>
public static class CMinisterTypeText
{
	/// <summary>Every value of the personality, its decay among them.</summary>
	public static string AllValues(Func<string, string> localise, IEnumerable<CTechnologyCategory> categories, CMinisterType type)
	{
		var text = new StringBuilder(CModifierText.AllValues(localise, type.Modifier));
		bool started = false;
		foreach (CTechnologyCategory category in categories)
		{
			long raw = type.Decay.TryGetValue(category.Name, out Sim.CFixedPoint amount) ? amount.Raw : 0;
			if (raw == 0)
			{
				continue;
			}
			// A line break between the values and the first decay, where there are values.
			if (!started && text.Length > 0)
			{
				text.Append('\n');
			}
			started = true;
			text.Append(CDecayText.Line(localise, category.Name, raw));
		}
		return text.ToString();
	}
}
