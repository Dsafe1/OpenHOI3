using System.Collections.Generic;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// One unit of a restructuring's plan that is given brigades: a selected unit, or a unit still to be made. See
/// <see cref="CRestructurePlan"/>.
/// </summary>
public sealed class CRestructurePlanUnit
{
	public CRestructurePlanUnit(CUnit? unit, bool isTemplate)
	{
		Unit = unit;
		IsTemplate = isTemplate;
	}

	/// <summary>The selected unit; null for one the restructuring makes.</summary>
	public CUnit? Unit { get; }

	/// <summary>Whether it ends as one of the template's units; otherwise it takes what the template's units had too many of.</summary>
	public bool IsTemplate { get; }

	/// <summary>The brigades, ships or wings moved into it, in the order they are moved. What it keeps of its own is not here.</summary>
	public List<CSubUnit> Takes { get; } = new();
}
