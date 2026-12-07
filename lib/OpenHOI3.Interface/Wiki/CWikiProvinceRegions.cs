using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Where a province lies, as a province's infobox and its line on a disambiguation page give it
/// (<c>docs/mechanics/wiki.md</c>, section 4, <i>Province</i>): three levels read from the map's own files. The regions of
/// <c>map/region.txt</c> overlap and nest, of any size, with no level of their own; so its <b>state</b> is the smallest
/// region that lists it (the first in the file's order of the smallest), its <b>region</b> the smallest of the larger ones
/// that hold the whole state - else the smallest larger one - and its <b>continent</b> that of <c>map/continent.txt</c>. A
/// province only one region lists has that as its region and no state. Each named as the region map mode's tooltip names
/// it (<see cref="CMapModeText.RegionName"/>, the continent's first letter upper-cased). A region named as the continent - a
/// mod's "Europe" over the continent Europe - is left out, the state under it then its region; a state named as its region
/// is left out. The levels are this Wiki's reading: the original's files name none, and its region map mode lists every
/// region of a province.
/// </summary>
public static class CWikiProvinceRegions
{
	/// <summary>Its state, region and continent, each "" where it has none.</summary>
	public static (string State, string Region, string Continent) Of(CWikiRecord r, int id)
	{
		if (id <= 0 || id >= r.State.Provinces.Count)
		{
			return ("", "", "");
		}
		var state = r.State;
		CProvince province = state.Province(id);
		var listing = province.Regions.Where(i => i >= 0 && i < state.Regions.Count).Distinct().Select(i => state.Regions[i]).ToList();
		CRegion? smallest = null, above = null;
		if (listing.Count > 0)
		{
			// The first of the smallest, in the file's order.
			smallest = listing.OrderBy(g => g.Provinces.Count).First();
			var larger = listing.Where(g => g.Provinces.Count > smallest.Provinces.Count).OrderBy(g => g.Provinces.Count).ToList();
			var within = new HashSet<int>(smallest.Provinces);
			above = larger.FirstOrDefault(g => within.IsSubsetOf(g.Provinces)) ?? larger.FirstOrDefault();
		}
		string Name(CRegion? g) => g is null ? "" : CMapModeText.RegionName(r.Words.Game, state, g);
		string stateName = above is null ? "" : Name(smallest), regionName = above is null ? Name(smallest) : Name(above);
		string continent = ContinentName(r, province.Continent);
		// A region named as its continent - a mod's "Europe" - is left out, and the state under it is the region, as a state
		// with nothing above it is.
		if (regionName.Length > 0 && string.Equals(regionName, continent, System.StringComparison.OrdinalIgnoreCase))
		{
			(regionName, stateName) = (stateName, "");
		}
		if (regionName.Length > 0 && string.Equals(regionName, continent, System.StringComparison.OrdinalIgnoreCase))
		{
			regionName = "";
		}
		if (stateName.Length > 0 && string.Equals(stateName, regionName, System.StringComparison.OrdinalIgnoreCase))
		{
			stateName = "";
		}
		return (stateName, regionName, continent);
	}

	/// <summary>
	/// A continent of <c>map/continent.txt</c> by its key, named as the region map mode's tooltip names it - its first letter
	/// upper-cased, not a Chinese game's name, whose first byte is half of a character; "" for none.
	/// </summary>
	public static string ContinentName(CWikiRecord r, string continent)
	{
		if (continent.Length == 0)
		{
			return "";
		}
		string name = r.Words.Game(continent);
		return name.Length > 0 && !Text.CWideText.BeginsWithPair(name) ? char.ToUpperInvariant(name[0]) + name[1..] : name;
	}

	/// <summary>
	/// What tells a province from its namesakes on a disambiguation page, after "a province of Germany, in": its region where
	/// that is not the province's own name, else its continent; "" for none.
	/// </summary>
	public static string Where(CWikiRecord r, int id)
	{
		(_, string region, string continent) = Of(r, id);
		return region.Length > 0 && !string.Equals(region, r.Province(id), System.StringComparison.OrdinalIgnoreCase) ? region : continent;
	}
}
