using System.Collections.Generic;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// What a restructuring will do, worked out before anything is changed: which units end as the template's, what is moved
/// into each, where the brigades those units had too many of go, and what that comes to - for the window to say before
/// the order is given, and for the order to carry out. See <c>docs/mechanics/restructure.md</c>, section 4.
/// </summary>
public sealed class CRestructurePlan
{
	/// <summary>
	/// Every unit that is given something: the template's units first, in the order they were chosen, a unit to be made
	/// among them where the selection had too few; then the units that take what is left over.
	/// </summary>
	public List<CRestructurePlanUnit> Units { get; } = new();

	/// <summary>The template's units that are selected units, in the order they were chosen - also one that is given nothing.</summary>
	public List<CUnit> Kept { get; } = new();

	/// <summary>How many units of the template there will be.</summary>
	public int Formed { get; set; }

	/// <summary>How many units are made: template units the selection had no unit for, and units for what is left over.</summary>
	public int Made { get; set; }

	/// <summary>How many of the units made are the template's.</summary>
	public int MadeOfTemplate { get; set; }

	/// <summary>How many selected units are left with nothing and go.</summary>
	public int Emptied { get; set; }

	/// <summary>How many brigades, ships or wings that could have been moved are in no unit of the template.</summary>
	public int LeftOver { get; set; }

	/// <summary>How many brigades, ships or wings change their unit.</summary>
	public int Moved { get; set; }
}
