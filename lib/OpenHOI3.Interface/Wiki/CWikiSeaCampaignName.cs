using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A war's campaigns at sea named (<c>docs/mechanics/wiki.md</c>, section 2, <i>Campaigns at sea</i>), after the fact, the
/// first that holds: after the sea region of the map holding three in five of its battles - localised, of sea zones alone,
/// three at least, no more than <see cref="SeaExtentKm"/> across - the smallest, "Mediterranean Sea campaign"; else after
/// the coast its battles were fought off, by the country whose land it was as the war began - one bordering three in five
/// of its battles' zones, or two holding three in five together and a fifth each - "Naval campaign off Norway", the land
/// on another continent than the country's capital by its smallest region holding three in five of those coasts, else
/// by the country's adjective and the continent, "off British Asia"; else
/// after the zone fought over most, "Naval campaign in the Devils Hole". Never "Battle of the X": that is a whole war's
/// at sea. Two of one name are told apart by their years, then by the zone fought over most, then by the day each opened.
/// </summary>
public static class CWikiSeaCampaignName
{
	/// <summary>The widest a sea region a campaign at sea is named after may be, in the game's kilometres: an ocean's trade region is wider.</summary>
	public const long SeaExtentKm = 5_000;

	/// <summary>The fewest sea zones of a region a campaign at sea is named after.</summary>
	public const int SeaZones = 3;

	/// <summary>A zone with no coast of its own is off the land within this many kilometres of it.</summary>
	public const long CoastReachKm = 300;

	/// <summary>Each campaign at sea's name, the name it is shown by, and the sea region it is named after ("" for none), in the order given.</summary>
	public static List<(string Name, string Display, string Sea)> Of(CWikiRecord r, int war, IReadOnlyList<CWikiSeaCampaignGrouping.CSeaGroup> campaigns)
	{
		CWikiWords w = r.Words;
		CGameState state = r.State;
		int width = state.MapWidth > 0 ? state.MapWidth : r.Map?.Width ?? 0;
		var named = new List<(string Name, string Sea)>();
		var regions = new Dictionary<int, bool>();
		Func<int, string>? landOf = null;
		var coasts = new Dictionary<int, List<int>>();
		// The land provinces by their middles' rows, for the land near a zone with no coast.
		int[]? landByY = null;
		List<int> ShoreOf(int zone)
		{
			if (!coasts.TryGetValue(zone, out var shore))
			{
				landByY ??= Enumerable.Range(1, Math.Max(0, state.Provinces.Count - 1)).Where(p => !state.Province(p).IsSea)
					.OrderBy(p => state.Province(p).CentreY).ThenBy(p => p).ToArray();
				coasts[zone] = shore = Shore(state, zone, width, landByY);
			}
			return shore;
		}
		foreach (CWikiSeaCampaignGrouping.CSeaGroup c in campaigns)
		{
			if (Region(r, c, regions, width) is { Length: > 0 } sea)
			{
				named.Add((w.Text("WIKI_CAMPAIGN_SEA", "$SEA$ campaign", ("SEA", sea)), sea));
				continue;
			}
			landOf ??= CWikiCampaignGrouping.Lands(r, war, CWikiCampaignGrouping.WarBegan(r, war, campaigns.Min(g => g.Opened)));
			if (Coast(r, c, landOf, ShoreOf) is { Length: > 0 } coast)
			{
				named.Add((w.Text("WIKI_CAMPAIGN_SEA_OFF", "Naval campaign off $COAST$", ("COAST", coast)), ""));
				continue;
			}
			named.Add((w.Text("WIKI_CAMPAIGN_SEA_IN", "Naval campaign in $ZONE$", ("ZONE", Zone(r, CWikiCampaignName.MostFought(r, Group(c))))), ""));
		}

		// Two of one name told apart by their years, then by the zone fought over most, then by the day each opened.
		string Apart(string name, string what) => w.Text("WIKI_CAMPAIGN_APART", "$NAME$ ($WHAT$)", ("NAME", name), ("WHAT", what));
		var told = named.Select(n => n.Name).ToList();
		var years = new List<string>();
		foreach (CWikiSeaCampaignGrouping.CSeaGroup c in campaigns)
		{
			int from = CWikiRecord.DateOf(c.Opened).Year, to = CWikiRecord.DateOf(c.Engagements.Max(e => e.End)).Year;
			years.Add(from == to ? from.ToString(CultureInfo.InvariantCulture) : from.ToString(CultureInfo.InvariantCulture) + "–" + to.ToString(CultureInfo.InvariantCulture));
		}
		bool[] Shared() => told.Select(t => told.Count(x => x == t) > 1).ToArray();
		bool[] shared = Shared();
		for (int i = 0; i < told.Count; i++)
		{
			told[i] = shared[i] ? Apart(named[i].Name, years[i]) : told[i];
		}
		shared = Shared();
		var zones = new string[told.Count];
		for (int i = 0; i < told.Count; i++)
		{
			if (shared[i])
			{
				zones[i] = r.Province(CWikiCampaignName.MostFought(r, Group(campaigns[i])));
				told[i] = Apart(named[i].Name, years[i] + ", " + zones[i]);
			}
		}
		shared = Shared();
		for (int i = 0; i < told.Count; i++)
		{
			if (shared[i])
			{
				told[i] = Apart(named[i].Name, years[i] + ", " + zones[i] + ", " + w.ShortDate(campaigns[i].Opened));
			}
		}
		return named.Select((n, i) => (n.Name, told[i], n.Sea)).ToList();
	}

	/// <summary>A campaign at sea as the land's naming reads a campaign: its battles.</summary>
	private static CWikiCampaignGrouping.CGroup Group(CWikiSeaCampaignGrouping.CSeaGroup c)
	{
		var g = new CWikiCampaignGrouping.CGroup { Id = c.Id, Land = "", Continent = "", Opened = c.Opened, Closed = long.MaxValue };
		g.Battles.AddRange(c.Battles);
		return g;
	}

	/// <summary>A sea zone as running English names it: "the Devils Hole", but "The Narrows" and "Cape Finisterre" as they are.</summary>
	public static string Zone(CWikiRecord r, int province)
	{
		string place = r.Province(province);
		return place.StartsWith("The ", StringComparison.Ordinal) || place.StartsWith("Cape ", StringComparison.Ordinal)
			? place : r.Words.Text("WIKI_THE_SEA", "the $PLACE$", ("PLACE", place));
	}

	/// <summary>
	/// The smallest sea region holding three in five of a campaign's battles (see the class), the first in the file's order
	/// of two as small, named as the region map mode names it; "" for none. Whether each region may name a campaign is
	/// worked out once, in <paramref name="known"/>.
	/// </summary>
	public static string Region(CWikiRecord r, CWikiSeaCampaignGrouping.CSeaGroup c, Dictionary<int, bool> known, int width)
	{
		CGameState state = r.State;
		var counts = new Dictionary<int, int>();
		foreach (int battle in c.Battles)
		{
			int zone = r.Eng(battle).Province;
			if (zone <= 0 || zone >= state.Provinces.Count)
			{
				continue;
			}
			foreach (int region in state.Province(zone).Regions.Where(i => i >= 0 && i < state.Regions.Count).Distinct())
			{
				counts[region] = counts.GetValueOrDefault(region) + 1;
			}
		}
		foreach ((int region, _) in counts.Where(p => p.Value * 5 >= c.Battles.Count * CWikiCampaignName.RegionFifths)
			.OrderBy(p => state.Regions[p.Key].Provinces.Count).ThenBy(p => p.Key))
		{
			if (!known.TryGetValue(region, out bool names))
			{
				known[region] = names = Names(r, state.Regions[region], width);
			}
			if (names)
			{
				return CMapModeText.RegionName(r.Words.Game, state, state.Regions[region]);
			}
		}
		return "";
	}

	/// <summary>
	/// Whether a region may name a campaign at sea: its name localised, not the map mode's "<i>province</i> Region"; its
	/// provinces sea zones alone, <see cref="SeaZones"/> at least; and none two of them more than <see cref="SeaExtentKm"/>
	/// apart - an ocean's trade region, or a mod's region of every coastal zone, is too wide to be a sea.
	/// </summary>
	private static bool Names(CWikiRecord r, CRegion region, int width)
	{
		CGameState state = r.State;
		if (!r.Words.Has(region.Name) || region.Provinces.Count < SeaZones
			|| region.Provinces.Any(p => p <= 0 || p >= state.Provinces.Count || !state.Province(p).IsSea))
		{
			return false;
		}
		long most = (SeaExtentKm + 1) * (SeaExtentKm + 1);
		var zones = region.Provinces.Distinct().Select(state.Province).ToList();
		for (int i = 0; i < zones.Count; i++)
		{
			for (int j = i + 1; j < zones.Count; j++)
			{
				if (CMapDistance.Squared(zones[i], zones[j], width) >= most)
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// The coast a campaign at sea was fought off (see the class), its country's name - "the United Kingdom" - or two joined,
	/// in the order of their names; "" for none. Each battle votes once for each country whose land - as the war began -
	/// borders its zone, or lies within <see cref="CoastReachKm"/> of a zone with no coast.
	/// </summary>
	public static string Coast(CWikiRecord r, CWikiSeaCampaignGrouping.CSeaGroup c, Func<int, string> landOf, Func<int, List<int>> shoreOf)
	{
		CWikiWords w = r.Words;
		CGameState state = r.State;
		var votes = new Dictionary<string, int>();
		var shores = new Dictionary<string, List<int>>();
		foreach (int battle in c.Battles)
		{
			int zone = r.Eng(battle).Province;
			if (zone <= 0 || zone >= state.Provinces.Count)
			{
				continue;
			}
			foreach (var owned in shoreOf(zone).GroupBy(p => Owner(landOf(p))).Where(g => g.Key.Length > 0))
			{
				votes[owned.Key] = votes.GetValueOrDefault(owned.Key) + 1;
				(shores.TryGetValue(owned.Key, out var list) ? list : shores[owned.Key] = new List<int>()).AddRange(owned);
			}
		}
		var ranked = votes.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal).ToList();
		int n = c.Battles.Count;
		string Off(string tag)
		{
			// Land on another continent than its country's capital by its region, as a campaign on land is named.
			var coast = shores[tag].Distinct().ToList();
			string continent = coast.GroupBy(p => state.Province(p).Continent).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).First().Key;
			bool home = continent.Length == 0 || (state.Country(new CCountryTag(tag)) is { Capital: > 0 } owner && owner.Capital < state.Provinces.Count
				&& state.Province(owner.Capital).Continent == continent);
			if (!home)
			{
				return LandRegion(r, coast, continent) is { Length: > 0 } region ? region
					: w.Text("WIKI_CAMPAIGN_SEA_COAST_IN", "$ADJ$ $CONTINENT$", ("ADJ", r.Adjective(tag)), ("CONTINENT", CWikiProvinceRegions.ContinentName(r, continent)));
			}
			return r.TakesThe(tag) ? w.Text("WIKI_THE_COUNTRY", "the $C$", ("C", r.Country(tag))) : r.Country(tag);
		}
		if (ranked.Count > 0 && ranked[0].Value * 5 >= n * CWikiCampaignName.RegionFifths)
		{
			return Off(ranked[0].Key);
		}
		if (ranked.Count > 1 && (ranked[0].Value + ranked[1].Value) * 5 >= n * CWikiCampaignName.RegionFifths && ranked[1].Value * 5 >= n)
		{
			var two = new[] { Off(ranked[0].Key), Off(ranked[1].Key) }.OrderBy(s => s, StringComparer.Ordinal).ToList();
			return w.Text("WIKI_CAMPAIGN_SEA_TWO_COASTS", "$A$ and $B$", ("A", two[0]), ("B", two[1]));
		}
		return "";
	}

	/// <summary>The owner of a land key, "owner/continent"; a civil war's leaders' shared land by the first of them.</summary>
	private static string Owner(string land)
	{
		string owner = land[..Math.Max(0, land.LastIndexOf('/'))];
		return owner.Split('+')[0];
	}

	/// <summary>The land a sea zone borders, else the land within <see cref="CoastReachKm"/> of it, by its provinces in order.</summary>
	private static List<int> Shore(CGameState state, int zone, int width, int[] landByY)
	{
		CProvince sea = state.Province(zone);
		var shore = sea.Neighbours.Where(p => p > 0 && p < state.Provinces.Count && !state.Province(p).IsSea).Distinct().OrderBy(p => p).ToList();
		if (shore.Count > 0)
		{
			return shore;
		}
		// The land whose middle's row is within reach, then within reach of the zone's middle, by id.
		long reach = (CoastReachKm + 1) * (CoastReachKm + 1);
		int lo = 0, hi = landByY.Length;
		while (lo < hi)
		{
			int mid = (lo + hi) / 2;
			if ((sea.CentreY - state.Province(landByY[mid]).CentreY) * 4L > CoastReachKm)
			{
				lo = mid + 1;
			}
			else
			{
				hi = mid;
			}
		}
		for (int i = lo; i < landByY.Length && (state.Province(landByY[i]).CentreY - sea.CentreY) * 4L <= CoastReachKm; i++)
		{
			if (CMapDistance.Squared(state.Province(landByY[i]), sea, width) < reach)
			{
				shore.Add(landByY[i]);
			}
		}
		shore.Sort();
		return shore;
	}

	/// <summary>
	/// The smallest region of the map holding three in five of some land provinces, of <see cref="CWikiCampaignName.RegionProvinces"/>
	/// at least - the first in the file's order of two as small - named as the region map mode names it; "" for none, and
	/// none named as their continent.
	/// </summary>
	private static string LandRegion(CWikiRecord r, List<int> provinces, string continent)
	{
		CGameState state = r.State;
		var counts = new Dictionary<int, int>();
		foreach (int province in provinces)
		{
			foreach (int region in state.Province(province).Regions.Where(i => i >= 0 && i < state.Regions.Count).Distinct())
			{
				counts[region] = counts.GetValueOrDefault(region) + 1;
			}
		}
		string continentName = CWikiProvinceRegions.ContinentName(r, continent);
		foreach ((int region, _) in counts.Where(p => p.Value * 5 >= provinces.Count * CWikiCampaignName.RegionFifths
				&& state.Regions[p.Key].Provinces.Count >= CWikiCampaignName.RegionProvinces)
			.OrderBy(p => state.Regions[p.Key].Provinces.Count).ThenBy(p => p.Key))
		{
			string name = CMapModeText.RegionName(r.Words.Game, state, state.Regions[region]);
			if (name.Length > 0 && !string.Equals(name, continentName, StringComparison.OrdinalIgnoreCase))
			{
				return name;
			}
		}
		return "";
	}
}
