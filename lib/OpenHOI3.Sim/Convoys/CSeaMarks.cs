using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// The seas a country has its convoys keep out of: what a mark may be put on and what it says. Ours, and an enhanced game's
/// with <see cref="EChoice.ConvoySeaMarks"/> alone: in any other game no country has a mark, whatever its table holds. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 3.
/// </summary>
public static class CSeaMarks
{
	/// <summary>A country's marks, or null where the game has none or the country made none.</summary>
	public static SortedDictionary<int, ESeaMark>? Of(CGameState state, CCountryTag country)
	{
		return state.Rules.Chooses(EChoice.ConvoySeaMarks) && state.Country(country) is { SeaMarks.Count: > 0 } owner
			? owner.SeaMarks : null;
	}

	/// <summary>What a country has marked a province as.</summary>
	public static ESeaMark At(CGameState state, CCountryTag country, int province)
	{
		return Of(state, country) is { } marks && marks.TryGetValue(province, out ESeaMark mark) ? mark : ESeaMark.None;
	}

	/// <summary>Whether a province can be marked: sea, and no lake.</summary>
	public static bool CanMark(CProvince province)
	{
		return province.Id != 0 && province.IsSea && province.SeaIndex >= 0;
	}

	/// <summary>
	/// Whether marks close a harbour: the sea it opens onto is never to be entered. A way may come to a harbour from any sea
	/// its province touches, as the original's does, so that without this one marked before its own door would be sailed to
	/// from the next (<c>docs/mechanics/ownconvoys.md</c>, section 3).
	/// </summary>
	public static bool ClosesHarbour(CGameState state, SortedDictionary<int, ESeaMark>? marks, int harbour)
	{
		return marks is not null && harbour > 0 && harbour < state.Provinces.Count
			&& marks.TryGetValue(state.Province(harbour).PortSea, out ESeaMark mark) && mark == ESeaMark.Never;
	}
}
