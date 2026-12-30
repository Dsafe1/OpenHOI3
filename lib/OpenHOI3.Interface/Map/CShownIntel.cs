using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// What is shown of what a country knows: a game somebody plays shows what the country does know, a game watched hides
/// nothing (<c>docs/mechanics/observer.md</c>, section 4). It is asked only where something is drawn or written. What the
/// country knows stays in the game as it is, because the AI flies, sails and marches by it.
/// </summary>
public static class CShownIntel
{
	/// <summary>How well a province is shown to somebody looking through a country, 0 to 9 (<see cref="CProvinceIntel.Level"/>).</summary>
	public static int Level(CGameState state, CProvince province, CCountryTag country) =>
		state.Observed ? CProvinceIntel.Most : CProvinceIntel.Level(state, province, country);

	/// <summary>Whether other countries' figures are shown as they are and the Wiki's pages as of today: a game watched, or the console's <c>debug spy</c>.</summary>
	public static bool Exact(CGameState state) => state.Observed || state.SpyCheat;
}
