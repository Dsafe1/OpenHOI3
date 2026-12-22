using System.Collections.Generic;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// One entry of a mod's <c>common/openhoi_quiet_fronts.txt</c>: provinces an AI country sends no land unit into while an
/// enemy holds them and its trigger holds for the country. See <c>docs/mechanics/moving.md</c>, section 11.7.
/// </summary>
public sealed class CQuietFront
{
	public CQuietFront(string name)
	{
		Name = name;
	}

	/// <summary>The entry's key, for the tools and the journal; nothing else reads it.</summary>
	public string Name { get; }

	/// <summary>The provinces, in the order the file's regions list them.</summary>
	public List<int> Provinces { get; } = new();

	/// <summary>Asked in the scope of the country that would attack; an empty one always holds.</summary>
	public CTrigger Trigger { get; } = CTrigger.All();

	/// <summary>
	/// The front is open all the same while fewer enemy divisions than this stand in the entry's enemy-held provinces
	/// together; nought for never.
	/// </summary>
	public int UnlessDefendersBelow { get; set; }

	/// <summary>
	/// The most divisions the country lines up in a province of its side that faces nothing but the quiet front, the rest
	/// going to its reserve; nought for no limit of the mod's.
	/// </summary>
	public int MaxDivisions { get; set; }
}
