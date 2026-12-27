using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// One row of the outliner: a section's title, a unit at its depth in the tree, a battle or bombing, or an allied
/// objective's province and which way it was asked. Two rows are the same where they stand for the same thing, which is
/// what tells the outliner its rows need not be made again. See <c>docs/mechanics/outliner.md</c>, section 4.
///
/// Of an enhanced game's groups (section 10) a row is the group's own, with the units in it, or a unit's in that group; and a
/// title the player can close has the section's units, and whether it is closed. Where a section is shown by headquarters its
/// title says so, and a headquarters stands where a group would.
/// </summary>
public sealed record COutlinerRow(EOutlinerSection Section, bool IsTitle = false, CUnit? Unit = null, int Depth = 0,
	CCombat? Combat = null, int Province = 0, bool AskedOfPlayer = false, COutlinerGroup? Group = null,
	COutlinerUnits? Held = null, bool IsClosed = false, CUnit? Headquarters = null, bool ByHeadquarters = false)
{
	/// <summary>Whether it is a group's own row, or a headquarters'.</summary>
	public bool IsGroup => GroupId > 0 && Unit is null;

	/// <summary>The number of the group or the headquarters it is, or is in: nought for none.</summary>
	public int GroupId => Group?.Id ?? Headquarters?.Id ?? 0;

	/// <summary>What the group or the headquarters is called now.</summary>
	public string GroupName => Group?.Name ?? Headquarters?.Name ?? "";

	/// <summary>Whether a group's or a headquarters' row has its units under it.</summary>
	public bool IsGroupOpen => Group?.IsOpen ?? !IsClosed;
}
