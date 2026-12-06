using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>The enhanced fix <c>garrisons_by_sea</c> (<c>docs/mechanics/moving.md</c>, section 7.2; <c>docs/enhanced.md</c>, AI).</summary>
public sealed class GarrisonsBySeaTests
{
	private static readonly CCountryTag Eng = new("ENG");

	[Fact]
	public void A_division_is_shipped_to_the_block_of_its_sealift_target_only_where_that_is_another_block()
	{
		// Great Britain's block, one area; Northern Ireland's, two areas - Belfast's (1341) and Armagh's (1385).
		var britain = new CSupplyGroup { Order = 1 };
		var ulster = new CSupplyGroup { Order = 2 };
		var london = new CSupplyArea(Eng) { RegionGroup = britain };
		var belfast = new CSupplyArea(Eng) { RegionGroup = ulster };
		var armagh = new CSupplyArea(Eng) { RegionGroup = ulster };
		var areaOf = new Dictionary<int, CSupplyArea> { [1964] = london, [1521] = london, [1341] = belfast, [1385] = armagh };
		CSupplyArea? AreaOf(int province) => areaOf.GetValueOrDefault(province);
		var division = new CUnit(EUnitKind.Division, Eng) { Id = 1, Location = 1341 };

		// No target: nowhere by sea.
		Assert.Null(CGarrisonsBySea.SeaGroup(AreaOf, division));
		// A target across the water: Great Britain's block.
		division.SealiftTarget = 1964;
		Assert.Same(britain, CGarrisonsBySea.SeaGroup(AreaOf, division));
		// A target on its own ground, another area of its block - one shipped there before and landed: nowhere by sea.
		division.SealiftTarget = 1385;
		Assert.Null(CGarrisonsBySea.SeaGroup(AreaOf, division));
		// Standing at sea, in no area: nowhere by sea either.
		division.SealiftTarget = 1964;
		division.Location = 3000;
		Assert.Null(CGarrisonsBySea.SeaGroup(AreaOf, division));
	}

	[Fact]
	public void The_garrisons_shipped_count_for_their_block_while_out_of_the_commitment_and_go_once_ashore_or_let_go()
	{
		var britain = new CSupplyGroup { Order = 1 };
		var ulster = new CSupplyGroup { Order = 2 };
		var london = new CSupplyArea(Eng) { RegionGroup = britain };
		var belfast = new CSupplyArea(Eng) { RegionGroup = ulster };
		var areaOf = new Dictionary<int, CSupplyArea> { [1964] = london, [1299] = london, [1341] = belfast };
		CSupplyArea? AreaOf(int province) => areaOf.GetValueOrDefault(province);
		var agent = new CAgent(Eng, 8);
		CUnit Shipped(int id, int location, int target)
		{
			var unit = new CUnit(EUnitKind.Division, Eng) { Id = id, Location = location, SealiftTarget = target };
			agent.Land.Add(unit);
			agent.GarrisonsShipped.Add(id);
			return unit;
		}
		_ = Shipped(1, 1341, 1299);               // in Belfast, waiting for a transport: out of the commitment
		_ = Shipped(2, 3000, 1299);               // at sea, aboard
		CUnit committed = Shipped(3, 1341, 1299); // still committed: the split counts it itself
		_ = Shipped(4, 1964, 1299);               // ashore in Great Britain: done
		_ = Shipped(5, 1341, 0);                  // its target gone
		agent.GarrisonsShipped.Add(6);            // no longer the agent's

		Dictionary<CSupplyGroup, int> coming = CGarrisonsBySea.Coming(agent, AreaOf, new HashSet<CUnit> { committed });

		// The one waiting and the one aboard count for Great Britain; the committed one is the split's own count.
		Assert.Equal(2, coming[britain]);
		Assert.False(coming.ContainsKey(ulster));
		// The one ashore, the one let go and the one no longer the agent's are out of the set.
		Assert.Equal(new[] { 1, 2, 3 }, agent.GarrisonsShipped.OrderBy(id => id));
	}
}
