using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Lua.Api;

/// <summary>
/// A country's AI as a script is handed it - <c>CAI</c>, the original's <c>CEU3AI</c>. Every country
/// has one there, the player's included; here it is the country it speaks for.
/// </summary>
public sealed class CLuaAi
{
	public CLuaAi(CCountry country)
	{
		Country = country;
	}

	public CCountry Country { get; }

	/// <summary>
	/// What a tech minister handed over keeps of whether its country may research each technology, while its run lasts
	/// (<c>CTechMinisterClass</c>'s <c>CanResearch</c>); null once the run is over, as for every other handed over.
	/// </summary>
	public Sim.Research.CResearchKept? Kept { get; set; }
}
