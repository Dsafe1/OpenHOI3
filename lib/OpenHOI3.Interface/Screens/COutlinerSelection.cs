using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Ctrl and a click in the outliner, on a fleet or an air unit or on a whole group of them. See
/// <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public static class COutlinerSelection
{
	/// <summary>
	/// The units join the selection, or leave it where every one is in it. A selection of another kind of unit is let go
	/// first, as one holds a single kind.
	/// </summary>
	public static void Toggle(CSelection selection, IReadOnlyList<CUnit> units, CCountryTag player)
	{
		if (units.Count == 0)
		{
			return;
		}
		if (units.All(selection.Contains))
		{
			foreach (CUnit unit in units)
			{
				selection.Remove(unit);
			}
			return;
		}
		if (selection.First is { } first && CSelection.KindOf(first) != CSelection.KindOf(units[0]))
		{
			selection.Clear();
		}
		foreach (CUnit unit in units)
		{
			selection.Add(unit, player);
		}
	}
}
