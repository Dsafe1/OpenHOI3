using System.Collections.Generic;

namespace OpenHOI3.Sim.Countries;

/// <summary>
/// One of the player's named groups of fleets or of air units in the outliner: what it is called, whether its units are
/// shown under it, and their numbers in the player's order. It commands nothing. See <c>docs/mechanics/outliner.md</c>,
/// section 10.
/// </summary>
public sealed class COutlinerGroup
{
	/// <summary>The most characters a name holds.</summary>
	public const int MostCharacters = 40;

	public COutlinerGroup(int id, string name)
	{
		Id = id;
		Name = name;
	}

	/// <summary>
	/// Its number in its layout, which a command names it by; not kept in a save. One that stands for a headquarters has the
	/// number of that unit, and no name of its own.
	/// </summary>
	public int Id { get; }

	public string Name { get; set; }

	public bool IsOpen { get; set; } = true;

	public List<int> Units { get; } = new();
}
