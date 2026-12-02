using System.Collections.Generic;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A war's campaign (<c>docs/mechanics/pedia.md</c>, section 2): its id - the number of its first battle, which no other
/// campaign has - its war, the two leading enemies it is between, its engagements in order, its name ("Polish campaign")
/// and the name it is shown by where two share one ("French campaign (Paris)").
/// </summary>
public sealed class CPediaCampaign
{
	public required int Id { get; init; }
	public required int War { get; init; }
	public required string First { get; init; }
	public required string Second { get; init; }
	public required List<CPediaRecord.CEngagement> Engagements { get; init; }
	public required string Name { get; init; }
	public required string Display { get; init; }

	/// <summary>The battles of it, each by its number, in the order they began.</summary>
	public List<int> Battles { get; init; } = new();
}
