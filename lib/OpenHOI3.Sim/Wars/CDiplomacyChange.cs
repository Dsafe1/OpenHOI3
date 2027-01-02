using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Wars;

/// <summary>
/// A country told its diplomacy has changed, the original's <c>CCountry::OnDiplomacyChanged</c>: its battles are looked
/// at again (<see cref="CBattleRecheck"/>), and then its theatres are marked and a law only a war allowed given up
/// (<see cref="Politics.CLaws.OnDiplomacyChanged"/>). See <c>docs/mechanics/war.md</c>, section 5.
/// </summary>
public static class CDiplomacyChange
{
	public static void Tell(CGameState state, CCountry country)
	{
		CBattleRecheck.Run(state, country);
		Politics.CLaws.OnDiplomacyChanged(state, country);
	}
}
