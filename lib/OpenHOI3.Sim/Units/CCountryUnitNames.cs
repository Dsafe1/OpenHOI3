using System.Collections.Generic;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// What one country calls one kind of unit, where an enhanced game's mod says so
/// (<c>docs/mechanics/builders.md</c>, section 13).
/// </summary>
public sealed class CCountryUnitNames
{
	/// <summary>The country's pattern; null where the mod gives names for numbers alone, and the general one goes on after them.</summary>
	public string? Pattern { get; set; }

	/// <summary>What the units of these numbers are called in the pattern's place: 1 is <c>First Army</c>.</summary>
	public SortedDictionary<int, string> Numbered { get; } = new();

	/// <summary>
	/// The numbers the count passes over, a name for one of them with it: those of units the mod's events bring, which
	/// would otherwise come upon a unit that has their name already.
	/// </summary>
	public HashSet<int> Reserved { get; } = new();
}
