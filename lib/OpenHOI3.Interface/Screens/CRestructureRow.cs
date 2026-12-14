using System.Collections.Generic;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// One line of the restructuring window's two lists: a type, or a combined arms group taken as one, with how many of it
/// the selected units hold and how many a unit of the template takes. See <c>docs/mechanics/restructure.md</c>, section 6.
/// </summary>
public sealed class CRestructureRow
{
	public CRestructureRow(CRestructureSlot slot, IReadOnlyList<(CSubUnitType Type, int Count)> types, int have, int each,
		long priority, int groupNumber)
	{
		Slot = slot;
		Types = types;
		Have = have;
		Each = each;
		Priority = priority;
		GroupNumber = groupNumber;
	}

	/// <summary>What the line stands for, and what a click on it adds to the template or takes out of it.</summary>
	public CRestructureSlot Slot { get; }

	/// <summary>
	/// The types the selected units hold of it, each with how many: one for a type's line, every type of the group for a
	/// group's - the highest priority first, equals in the order the game holds the types.
	/// </summary>
	public IReadOnlyList<(CSubUnitType Type, int Count)> Types { get; }

	/// <summary>The type whose counter stands for the line: its first.</summary>
	public CSubUnitType? Shown => Types.Count > 0 ? Types[0].Type : Slot.Type;

	/// <summary>How many of it the selected units hold that may be moved.</summary>
	public int Have { get; }

	/// <summary>How many of it one unit of the template takes.</summary>
	public int Each { get; }

	/// <summary>What the lists are sorted by: the type's priority, a group's highest.</summary>
	public long Priority { get; }

	/// <summary>The number of its combined arms group, counted from one, which the line is coloured by; nought for none.</summary>
	public int GroupNumber { get; }
}
