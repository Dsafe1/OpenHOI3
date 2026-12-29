using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Events;

/// <summary>
/// A decision as a country is offered it: whether it may be taken now, and for one that takes a target the country it is
/// offered against - a row of the list for each (<c>docs/mechanics/events.md</c>, section 9.1).
/// </summary>
public readonly record struct CDecisionOffer(CDecision Decision, bool MayTake, CCountryTag? Target = null)
{
	/// <summary>The scope it is asked, worded and taken in: the country's, its target FROM.</summary>
	public CEventScope ScopeFor(CCountryTag country) => CDecisions.ScopeOf(country, Target);
}
