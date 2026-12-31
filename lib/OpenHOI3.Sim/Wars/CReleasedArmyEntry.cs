using System.Collections.Generic;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Wars;

/// <summary>
/// One entry of a mod's <c>common/openhoi_released_armies.txt</c>: the army a released country is given while its trigger
/// holds for it, in place of the original's three infantry brigades a province. See <c>docs/mechanics/rebels.md</c>,
/// section 12.1.
/// </summary>
public sealed class CReleasedArmyEntry
{
	public CReleasedArmyEntry(string name)
	{
		Name = name;
	}

	/// <summary>The entry's key, for the reports; nothing else reads it.</summary>
	public string Name { get; }

	/// <summary>Asked in the scope of the released country, FROM the former owner; an empty one always holds.</summary>
	public CTrigger Trigger { get; } = CTrigger.All();

	/// <summary>Whether it is for a country rebels free alone.</summary>
	public bool RebelsOnly { get; set; }

	/// <summary>The divisions it deals out, in the file's order.</summary>
	public List<CReleasedDivision> Divisions { get; } = new();

	/// <summary>The fewest divisions raised, whatever industry the land has.</summary>
	public int MinDivisions { get; set; }

	/// <summary>The most divisions raised, nought for no army at all; null for one a province with industry.</summary>
	public int? MaxDivisions { get; set; }

	/// <summary>The share of its full strength each brigade begins with.</summary>
	public CFixedPoint Strength { get; set; } = CFixedPoint.One;

	/// <summary>
	/// The share of the officers its units call for that the country is brought up to once the army stands; null to give it
	/// none, which leaves the divisions with next to no organisation.
	/// </summary>
	public CFixedPoint? Officers { get; set; }

	/// <summary>Whether the brigades begin at the country's technology, where the original's begin at none.</summary>
	public bool Technology { get; set; }
}
