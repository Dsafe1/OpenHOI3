using System;
using System.Globalization;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// An enhanced game's button that breaks a land unit up into one unit for each brigade with one press
/// (<c>docs/mechanics/unitpanel.md</c>, section 7.2): a window the mod declares and the engine puts into the strip of
/// buttons of a single land unit. Where it is not declared, the strip is the original's.
/// </summary>
public static class CUnitSplitButton
{
	/// <summary>Put into <c>sup_buttons_window</c>, its corner measured from the strip's.</summary>
	public const string WindowName = "openhoi_split_unit";

	/// <summary>The button in it.</summary>
	public const string ButtonName = "split_unit";

	/// <summary>What it does, in the mod's words; <c>$NUM$</c> is the number of brigades.</summary>
	public const string TipKey = "OPENHOI_SPLIT_UNIT";

	/// <summary>The same of a headquarters, which stays with its leader.</summary>
	public const string HeadquartersTipKey = "OPENHOI_SPLIT_HEADQUARTERS";

	/// <summary>When it may be pressed, said while it is greyed.</summary>
	public const string NotPossibleKey = "OPENHOI_SPLIT_UNIT_NOT_POSSIBLE";

	public static CTooltip Tooltip(Func<string, string> localise, CUnit unit, bool enabled)
	{
		return new CTooltip
		{
			Text = CTextTemplate.Fill(localise(unit.Kind < EUnitKind.Division ? HeadquartersTipKey : TipKey), ("NUM", unit.SubUnits.Count.ToString(CultureInfo.InvariantCulture)))
				+ (enabled ? "" : "\n\n" + localise(NotPossibleKey)),
		};
	}
}
