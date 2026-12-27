using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// A port strike on a depot that has hit ships stored there: whose, where, by whom, and each ship hit. It is kept while the
/// bombing goes on, and after it until the report on the next one, for the event's text. See
/// <c>docs/mechanics/unitstockpile.md</c>, section 7.1.
/// </summary>
public sealed class CDepotRaid
{
	public CDepotRaid(CCountryTag country, int province)
	{
		Country = country;
		Province = province;
	}

	/// <summary>Whose ships they are.</summary>
	public CCountryTag Country { get; }

	public int Province { get; }

	/// <summary>The countries of the bombers, in the order they came.</summary>
	public List<CCountryTag> Attackers { get; } = new();

	/// <summary>The ships hit, in the order they first were.</summary>
	public List<CDepotRaidHit> Hits { get; } = new();

	/// <summary>Whether the bombing is over and its country has been told.</summary>
	public bool IsOver { get; set; }
}
