using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// What a look at the seas comes to (<see cref="CConvoyAiSeas"/>): the marks the country is to have, and the way each of its
/// convoys would then take - null where it has none.
/// </summary>
internal sealed class CConvoyAiPlan
{
	/// <summary>A plan that leaves every convoy on the way it has.</summary>
	public CConvoyAiPlan(CCountry country, SortedDictionary<int, ESeaMark> marks)
	{
		Marks = marks;
		Ways = country.Convoys.ToDictionary(convoy => convoy, convoy => convoy.Path.Count < 2 ? null : convoy.Path);
	}

	public SortedDictionary<int, ESeaMark> Marks { get; }

	public Dictionary<CConvoy, List<int>?> Ways { get; }
}
