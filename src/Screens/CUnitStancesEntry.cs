using System.Collections.Generic;
using OpenHOI3.Gui;

namespace OpenHOI3.Screens;

/// <summary>
/// Ours, for a mod that declares it: a headquarters' three stance rows (<see cref="CUnitStanceEntry"/>) side by side in one
/// row of the unit panel's list, each still the original's window. See <c>docs/mechanics/unitpanel.md</c>, section 9.
/// </summary>
public sealed class CUnitStancesEntry : CUnitPanelEntry
{
	/// <summary>The mod's window, and the place in it the three are put at.</summary>
	public const string WindowName = "openhoi_unit_stances";
	public const string PlaceName = "openhoi_stances";

	private readonly List<CUnitStanceEntry> _stances;

	private CUnitStancesEntry(CGuiWindow window, List<CUnitStanceEntry> stances) : base(window)
	{
		_stances = stances;
		foreach (CUnitStanceEntry stance in stances)
		{
			window.AddBeside(stance.Window, PlaceName);
		}
	}

	/// <summary>The row, or none where no mod declares it, or not with a place for the three.</summary>
	public static CUnitStancesEntry? Create(CGuiContext context, List<CUnitStanceEntry> stances)
	{
		if (stances.Count == 0 || context.Types.FindWindow(WindowName) is null || CGuiWindow.CreateEntry(context, WindowName) is not { } window)
		{
			return null;
		}
		if (!window.HasPlace(PlaceName))
		{
			window.QueueFree();
			return null;
		}
		return new CUnitStancesEntry(window, stances);
	}

	public override void Update()
	{
		foreach (CUnitStanceEntry stance in _stances)
		{
			stance.Update();
		}
	}
}
