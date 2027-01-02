using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// A province's two colours in the political map mode: in a game the controller's colour with the owner's as the thin
/// stripes, both at half brightness where the player knows it below 2; in the front end's lobby the owner's with the
/// controller's as stripes, undimmed; land nobody owns grey. See <c>docs/mechanics/map.md</c>, section 10, and
/// <c>reversing/findings/FINDINGS-mapmodescountries.md</c>, section 1.
/// </summary>
public static class CPoliticalMapColours
{
	/// <summary>Land nobody owns: 0x99 in every byte [exe].</summary>
	public static readonly CColor Unowned = new(0.6f, 0.6f, 0.6f, 0.6f);

	/// <param name="colourOf">
	/// The colour a country is drawn in, where a mod's map look gives the map colours of its own; its own colour where
	/// null (<c>docs/mechanics/mapdraw.md</c>, section 9).
	/// </param>
	public static (CColor Ground, CColor Stripes) Of(CGameState state, CProvince province, CCountryTag? player, bool lobby,
		System.Func<CCountry, CColor>? colourOf = null)
	{
		colourOf ??= country => country.Color;
		CCountry? owner = province.Owner is { } tag ? state.Country(tag) : null;
		if (owner is null)
		{
			return (Unowned, Unowned);
		}
		CCountry controller = province.Controller is { } held && state.Country(held) is { } holder ? holder : owner;
		if (lobby)
		{
			return (colourOf(owner), colourOf(controller));
		}
		float b = CVictoryPointMapColours.Brightness(state, province, player);
		return (CSimplifiedTerrainColours.Scaled(colourOf(controller), b), CSimplifiedTerrainColours.Scaled(colourOf(owner), b));
	}
}
