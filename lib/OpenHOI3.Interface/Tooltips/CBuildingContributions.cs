using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Modifiers;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// What an enhanced game's fix <c>building_contributions</c> adds to a tooltip that lists what makes up a province's
/// figure (<c>docs/mechanics/provinceview.md</c>, section 7): its buildings. The original adds each building's modifier,
/// times what works of it, to the province's and keeps no source for it, so its tooltips list every other contributor
/// and leave the buildings out - an oil well's +60% unseen in a crude oil figure that its lines do not add up to. Each
/// building is a line by its name - the original's own localisation - with the level that works in brackets, worked out
/// as the province's rebuild works it. And the resource figure's tooltip ends with what its modifiers come to, under a
/// word of the mod's, where the mod gives one.
/// </summary>
public static class CBuildingContributions
{
	/// <summary>The word before what a resource figure's modifiers come to; the line is left out where no table has it.</summary>
	public const string TotalKey = "OPENHOI_MODIFIERS_TOTAL";

	/// <summary>Whether the lines are added: an enhanced game's, with the fix.</summary>
	public static bool Shown(CGameState state) => state.Rules.Has(EFix.BuildingContributions);

	/// <summary>
	/// A line for each building in the province whose modifier is of the kind and gives it something: its name, the
	/// level that works in brackets - whole where it is whole - and what it gives, as a source's line writes it. Nothing
	/// without the fix.
	/// </summary>
	public static string Lines(Func<string, string> localise, CGameState state, CProvince province, string kind)
	{
		if (!Shown(state))
		{
			return "";
		}
		var lines = new List<string>();
		foreach (CBuilding building in state.Buildings)
		{
			if (!string.Equals(building.ModifierKey, kind, StringComparison.Ordinal))
			{
				continue;
			}
			CFixedPoint level = province.BuildingLevel(building);
			CFixedPoint value = level * building.ModifierValue;
			if (level == CFixedPoint.Zero || value.Raw == 0)
			{
				continue;
			}
			string levels = level.Raw % CFixedPoint.Scale == 0
				? (level.Raw / CFixedPoint.Scale).ToString(System.Globalization.CultureInfo.InvariantCulture)
				: CNumberText.Format(level, 2);
			lines.Add(localise(building.Key) + " (" + levels + "): " + CModifierText.Value(CModifierKinds.Of(kind), value));
		}
		return string.Join("\n", lines);
	}

	/// <summary>
	/// The line that says what a figure's modifiers come to - a sum of the kind given's look - under the mod's word;
	/// nothing without the fix or the word.
	/// </summary>
	public static string Total(Func<string, string> localise, CGameState state, string kind, CFixedPoint sum)
	{
		if (!Shown(state) || localise(TotalKey) == TotalKey)
		{
			return "";
		}
		return localise(TotalKey) + ": " + CModifierText.Value(CModifierKinds.Of(kind), sum);
	}
}
