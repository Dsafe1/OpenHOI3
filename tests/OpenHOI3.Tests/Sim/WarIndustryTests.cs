using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The enemy's war industry the AI hands its agents, against <c>docs/mechanics/moving.md</c>, section 12, step 4a, and
/// the enhanced fix <c>ai_industry_capital_cut_off</c>, on a map of one American air base and Japan's provinces beside it:
///
///     USA 1 (air base)        3 - 4
///                              \
///                    USA 9 --- 2 (Japan's capital)         8 (Japan's, an island)
///                              /
///                             5 - 6 - 7
///
/// Every Japanese province has a level of industry, and so does the American 9. With the capital's infrastructure at one
/// level it is in no area, and cuts Japan's land beside it in two: 3 and 4, and 5, 6 and 7.
/// </summary>
public class WarIndustryTests
{
	private static readonly CCountryTag Usa = new("USA");
	private static readonly CCountryTag Jap = new("JAP");

	private const int Base = 1;
	private const int Capital = 2;

	private static readonly CBuilding AirBase = new(1, "air_base", 10, "", CFixedPoint.Zero);
	private static readonly CBuilding Industry = new(2, "industry", 10, "ic", CFixedPoint.One);

	private static CProvince Land(int id, CCountryTag owner, int x, params int[] neighbours)
	{
		return new CProvince(id, "p" + id, isSea: false)
		{
			Owner = owner, Controller = owner, CentreX = x, CentreY = 100, Neighbours = neighbours,
		};
	}

	/// <summary>
	/// The map, Japan's capital cut off where asked and its edges in the order given, and the American agent whose theatre
	/// holds the air base.
	/// </summary>
	private static (CGameState State, CAgent Agent) World(bool cutOff, CRules rules, int[]? capitalEdges = null,
		params int[] withoutIndustry)
	{
		var usa = new CCountry { Tag = Usa, Name = "USA", DefinitionFile = "", Capital = Base };
		var japan = new CCountry { Tag = Jap, Name = "Japan", DefinitionFile = "", Capital = Capital };
		var war = new CWar("war");
		war.Attackers.Add(Usa);
		war.Defenders.Add(Jap);
		var provinces = new List<CProvince>
		{
			new(0, "", isSea: false),
			Land(Base, Usa, 100),
			Land(Capital, Jap, 200, capitalEdges ?? new[] { 3, 9, 5 }),
			Land(3, Jap, 210, 2, 4),
			Land(4, Jap, 220, 3),
			Land(5, Jap, 230, 2, 6),
			Land(6, Jap, 240, 5, 7),
			Land(7, Jap, 250, 6),
			Land(8, Jap, 260),
			Land(9, Usa, 190, 2),
		};
		if (cutOff)
		{
			// One level of infrastructure is not more than one: the province is in no area.
			provinces[Capital].SetBuildingLevel(TestRoads.Infra, CFixedPoint.One);
		}
		TestRoads.Pave(provinces);
		provinces[Base].SetBuildingLevel(AirBase, CFixedPoint.FromInt(4));
		foreach (CProvince province in provinces.Where(p => (p.Owner == Jap || p.Id == 9) && !withoutIndustry.Contains(p.Id)))
		{
			province.SetBuildingLevel(Industry, CFixedPoint.One);
		}
		var state = new CGameState(new CDate(1945, 8, 1), provinces, new[] { usa, japan },
			buildings: new[] { AirBase, Industry, TestRoads.Infra }, wars: new[] { war })
		{
			MapWidth = 100000,
			MapHeight = 1000,
		};
		state.Rules.CopyFrom(rules);
		var theatre = new CTheatre(1, Usa);
		theatre.Areas.Add(CSupplyNetworks.Refresh(state).AreaOf(Base)!);
		state.Theatres[theatre.Id] = theatre;
		var agent = new CAgent(Usa, theatre.Id);
		usa.UnitAi.Agents.Add(agent);
		return (state, agent);
	}

	private static List<int> Handed(bool cutOff, CRules rules, int[]? capitalEdges = null, params int[] withoutIndustry)
	{
		(CGameState state, CAgent agent) = World(cutOff, rules, capitalEdges, withoutIndustry);
		CSeaTargets.Assign(state, state.Country(Usa)!);
		return agent.StrategicTargets.ToList();
	}

	private static List<int> AreaOf(int province)
	{
		(CGameState state, _) = World(cutOff: true, Faithful);
		return CSupplyNetworks.Refresh(state).AreaOf(province)!.Provinces.ToList();
	}

	private static CRules Faithful => new();

	private static CRules Enhanced => new(Array.Empty<EFix>());

	private static CRules EnhancedWithoutFix => new(new[] { EFix.AiIndustryCapitalCutOff });

	[Fact]
	public void A_capital_in_an_area_hands_out_that_areas_industry_in_its_order_with_the_fix_or_without()
	{
		(CGameState state, _) = World(cutOff: false, Faithful);
		List<int> area = CSupplyNetworks.Refresh(state).AreaOf(Capital)!.Provinces.ToList();
		Assert.Equal(new[] { 2, 3, 4, 5, 6, 7 }, area.OrderBy(id => id));

		// The island 8 is an area of its own, and the American 9 is America's.
		Assert.Equal(area, Handed(cutOff: false, Faithful));
		Assert.Equal(area, Handed(cutOff: false, Enhanced));
		Assert.Equal(area, Handed(cutOff: false, EnhancedWithoutFix));
	}

	[Fact]
	public void A_capital_in_no_area_hands_out_nothing_as_the_original_does()
	{
		(CGameState state, _) = World(cutOff: true, Faithful);
		Assert.Null(CSupplyNetworks.Refresh(state).AreaOf(Capital));

		Assert.Empty(Handed(cutOff: true, Faithful));
		Assert.Empty(Handed(cutOff: true, EnhancedWithoutFix));
	}

	[Fact]
	public void Under_the_fix_a_capital_in_no_area_hands_out_its_holders_areas_beside_it_in_the_order_its_edges_meet_them()
	{
		List<int> north = AreaOf(3);
		List<int> south = AreaOf(5);
		Assert.Equal(new[] { 3, 4 }, north.OrderBy(id => id));
		Assert.Equal(new[] { 5, 6, 7 }, south.OrderBy(id => id));

		// The two areas the capital joins, each whole and in its own order, the first its first edge meets first; not the
		// island, which is not beside it, and not the American province beside it, which is no area of the capital's holder.
		Assert.Equal(north.Concat(south), Handed(cutOff: true, Enhanced));
		Assert.Equal(south.Concat(north), Handed(cutOff: true, Enhanced, new[] { 5, 9, 3 }));

		// Only what is war industry is handed.
		Assert.Equal(north.Concat(south.Where(id => id != 6)), Handed(cutOff: true, Enhanced, null, 6));
	}

	[Fact]
	public void Under_the_fix_a_capital_with_no_area_of_its_holder_beside_it_hands_out_nothing()
	{
		// The capital beside the American province alone.
		Assert.Empty(Handed(cutOff: true, Enhanced, new[] { 9 }));
	}
}
