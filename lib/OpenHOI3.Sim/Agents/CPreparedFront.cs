using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// One entry of a mod's <c>common/openhoi_prepared_fronts.txt</c>: provinces across a border an AI country lines up
/// against with at least, or at most, so many divisions while its trigger holds for the country. See
/// <c>docs/mechanics/moving.md</c>, section 11.8.
/// </summary>
public sealed class CPreparedFront
{
	public CPreparedFront(string name)
	{
		Name = name;
	}

	/// <summary>The entry's key, for the tools; nothing else reads it.</summary>
	public string Name { get; }

	/// <summary>The provinces faced, in the order the file's regions list them.</summary>
	public List<int> Provinces { get; } = new();

	/// <summary>The countries faced whole: every province one of them holds across the border.</summary>
	public List<CCountryTag> Holders { get; } = new();

	/// <summary>Asked in the scope of the country that lines up; an empty one always holds.</summary>
	public CTrigger Trigger { get; } = CTrigger.All();

	/// <summary>
	/// Whether the borders of the country's faction members that nobody plays count with its own: it lines up there too,
	/// at war beside it or at peace.
	/// </summary>
	public bool FromAllies { get; set; }

	/// <summary>
	/// Whether the divisions of allies at war beside the country fill its places along a front of <see cref="FromAllies"/>
	/// too, as the original has them do on any other; else only its own do.
	/// </summary>
	public bool CountAllies { get; set; }

	/// <summary>The fewest divisions the country wants along the whole of it; nought for no such figure.</summary>
	public int MinDivisions { get; set; }

	/// <summary>The most divisions the whole of it counts for in what a theatre needs; nought for no such figure.</summary>
	public int MaxDivisions { get; set; }
}
