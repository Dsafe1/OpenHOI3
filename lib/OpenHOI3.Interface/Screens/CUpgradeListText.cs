using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Ours, for a mod that declares the lists of types a brigade, or a selection's brigades, may become
/// (<c>docs/mechanics/upgrades.md</c>, sections 5 and 6): the types by their names, and for a selection which of its brigades
/// each is for. The original's lists give them in the files' order and say no more.
/// </summary>
public static class CUpgradeListText
{
	/// <summary>The types by their names as they are read.</summary>
	public static List<CSubUnitType> ByName(Func<string, string> localise, IEnumerable<CSubUnitType> targets)
	{
		return targets.OrderBy(type => localise(type.Key), StringComparer.CurrentCultureIgnoreCase).ToList();
	}

	/// <summary>
	/// Which of the units' brigades may become the type where they stand, counted by what they are now: "4 Infantry, 1 Militia",
	/// the most first.
	/// </summary>
	public static string From(Func<string, string> localise, CGameState state, IEnumerable<CUnit> units, CSubUnitType target)
	{
		IEnumerable<string> kinds = units.SelectMany(unit => unit.SubUnits)
			.Where(brigade => brigade.Type.UpgradeTargets.Contains(target) && CBrigadeUpgrades.MayUpgradeWhereItStands(state, brigade))
			.GroupBy(brigade => localise(brigade.Type.Key))
			.OrderByDescending(kind => kind.Count()).ThenBy(kind => kind.Key, StringComparer.CurrentCultureIgnoreCase)
			.Select(kind => kind.Count().ToString(CultureInfo.InvariantCulture) + " " + kind.Key);
		return string.Join(", ", kinds);
	}
}
